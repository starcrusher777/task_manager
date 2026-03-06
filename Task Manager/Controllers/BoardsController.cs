using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task_Manager.Data;
using Task_Manager.DTOs;
using Task_Manager.Models;
using Task_Manager.Models.Enums;
using Task_Manager.Services;

namespace Task_Manager.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BoardsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly BoardAuthorizationService _auth;

    public BoardsController(ApplicationDbContext db, BoardAuthorizationService auth)
    {
        _db = db;
        _auth = auth;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet]
    public async Task<ActionResult<List<BoardListDto>>> GetAll(CancellationToken ct)
    {
        var boardIds = await _db.BoardMembers
            .Where(m => m.UserId == UserId)
            .Select(m => m.BoardId)
            .ToListAsync(ct);
        var owned = await _db.Boards.Where(b => b.OwnerId == UserId).Select(b => b.Id).ToListAsync(ct);
        var allIds = boardIds.Union(owned).Distinct().ToList();

        var boards = await _db.Boards
            .AsNoTracking()
            .Where(b => allIds.Contains(b.Id) && !b.IsArchived)
            .OrderByDescending(b => b.UpdatedAt)
            .Select(b => new BoardListDto
            {
                Id = b.Id,
                Name = b.Name,
                Description = b.Description,
                UpdatedAt = b.UpdatedAt,
                IsArchived = b.IsArchived
            })
            .ToListAsync(ct);
        return Ok(boards);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BoardDto>> GetById(Guid id, CancellationToken ct)
    {
        if (!await _auth.CanViewAsync(id, UserId, ct))
            return Forbid();

        var board = await _db.Boards
            .AsNoTracking()
            .Include(b => b.Columns.OrderBy(c => c.Position))
            .ThenInclude(c => c.Tasks.OrderBy(t => t.Position))
            .ThenInclude(t => t.Tags)
            .Include(b => b.Members)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (board == null) return NotFound();

        var memberUserIds = board.Members.Select(m => m.UserId).Append(board.OwnerId).Distinct().ToList();
        var users = await _db.Users
            .AsNoTracking()
            .Where(u => memberUserIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new UserInfo { Email = u.Email, DisplayName = u.DisplayName }, ct);

        var dto = MapBoardToDto(board, users);
        return Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<BoardDto>> Create([FromBody] CreateBoardRequest request, CancellationToken ct)
    {
        var board = new Board
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            OwnerId = UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsArchived = false
        };
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember
        {
            Id = Guid.NewGuid(),
            BoardId = board.Id,
            UserId = UserId,
            Role = BoardMemberRole.Owner,
            JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        var user = await _db.Users.FindAsync(new object[] { UserId }, ct);
        var users = new Dictionary<string, UserInfo> { [UserId] = new UserInfo { Email = user?.Email, DisplayName = user?.DisplayName } };
        return CreatedAtAction(nameof(GetById), new { id = board.Id }, MapBoardToDto(board, users));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BoardDto>> Update(Guid id, [FromBody] UpdateBoardRequest request, CancellationToken ct)
    {
        if (!await _auth.CanEditBoardAsync(id, UserId, ct))
            return Forbid();

        var board = await _db.Boards.Include(b => b.Columns).ThenInclude(c => c.Tasks).Include(b => b.Members)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (board == null) return NotFound();

        if (request.Name != null) board.Name = request.Name;
        if (request.Description != null) board.Description = request.Description;
        if (request.IsArchived.HasValue) board.IsArchived = request.IsArchived.Value;
        board.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var memberUserIds = board.Members.Select(m => m.UserId).Append(board.OwnerId).Distinct().ToList();
        var users = await _db.Users.AsNoTracking()
            .Where(u => memberUserIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new UserInfo { Email = u.Email, DisplayName = u.DisplayName }, ct);

        return Ok(MapBoardToDto(board, users));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!await _auth.CanEditBoardAsync(id, UserId, ct))
            return Forbid();

        var board = await _db.Boards.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (board == null) return NotFound();

        board.IsArchived = true;
        board.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    public async Task<ActionResult<BoardMemberDto>> AddMember(Guid id, [FromBody] AddBoardMemberRequest request, CancellationToken ct)
    {
        if (!await _auth.CanManageMembersAsync(id, UserId, ct))
            return Forbid();

        var board = await _db.Boards.FindAsync(new object[] { id }, ct);
        if (board == null) return NotFound();

        var role = Enum.TryParse<BoardMemberRole>(request.Role, true, out var r) ? r : BoardMemberRole.Member;
        var member = new BoardMember
        {
            Id = Guid.NewGuid(),
            BoardId = id,
            UserId = request.UserId,
            Role = role,
            JoinedAt = DateTime.UtcNow
        };
        _db.BoardMembers.Add(member);
        await _db.SaveChangesAsync(ct);

        var user = await _db.Users.FindAsync(new object[] { request.UserId }, ct);
        return Ok(new BoardMemberDto
        {
            Id = member.Id,
            UserId = member.UserId,
            UserEmail = user?.Email,
            DisplayName = user?.DisplayName,
            Role = member.Role.ToString(),
            JoinedAt = member.JoinedAt
        });
    }

    [HttpDelete("{id:guid}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, string userId, CancellationToken ct)
    {
        if (!await _auth.CanManageMembersAsync(id, UserId, ct))
            return Forbid();

        var member = await _db.BoardMembers.FirstOrDefaultAsync(m => m.BoardId == id && m.UserId == userId, ct);
        if (member == null) return NotFound();
        if (member.Role == BoardMemberRole.Owner) return BadRequest("Cannot remove owner.");
        _db.BoardMembers.Remove(member);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/members/{userId}/role")]
    public async Task<ActionResult<BoardMemberDto>> UpdateMemberRole(Guid id, string userId, [FromBody] UpdateMemberRoleRequest request, CancellationToken ct)
    {
        if (!await _auth.CanManageMembersAsync(id, UserId, ct))
            return Forbid();

        var member = await _db.BoardMembers.FirstOrDefaultAsync(m => m.BoardId == id && m.UserId == userId, ct);
        if (member == null) return NotFound();
        if (member.Role == BoardMemberRole.Owner) return BadRequest("Cannot change owner role.");
        if (!Enum.TryParse<BoardMemberRole>(request.Role, true, out var role))
            return BadRequest("Invalid role.");
        member.Role = role;
        await _db.SaveChangesAsync(ct);

        var user = await _db.Users.FindAsync(new object[] { userId }, ct);
        return Ok(new BoardMemberDto
        {
            Id = member.Id,
            UserId = member.UserId,
            UserEmail = user?.Email,
            DisplayName = user?.DisplayName,
            Role = member.Role.ToString(),
            JoinedAt = member.JoinedAt
        });
    }

    private static BoardDto MapBoardToDto(Board board, Dictionary<string, UserInfo> users)
    {
        return new BoardDto
        {
            Id = board.Id,
            Name = board.Name,
            Description = board.Description,
            OwnerId = board.OwnerId,
            CreatedAt = board.CreatedAt,
            UpdatedAt = board.UpdatedAt,
            IsArchived = board.IsArchived,
            Columns = board.Columns.Select(c => new ColumnDto
            {
                Id = c.Id,
                BoardId = c.BoardId,
                Name = c.Name,
                Position = c.Position,
                TaskLimit = c.TaskLimit,
                CreatedAt = c.CreatedAt,
                Tasks = c.Tasks.Select(t => TaskMappingHelper.ToDto(t)).ToList()
            }).ToList(),
            Members = board.Members.Select(m =>
            {
                var u = users.GetValueOrDefault(m.UserId);
                return new BoardMemberDto
                {
                    Id = m.Id,
                    UserId = m.UserId,
                    UserEmail = u?.Email ?? null,
                    DisplayName = u?.DisplayName ?? null,
                    Role = m.Role.ToString(),
                    JoinedAt = m.JoinedAt
                };
            }).Concat(board.OwnerId != null && !board.Members.Any(m => m.UserId == board.OwnerId)
                ? new[] { new BoardMemberDto
                {
                    Id = Guid.Empty,
                    UserId = board.OwnerId,
                    UserEmail = users.GetValueOrDefault(board.OwnerId)?.Email ?? null,
                    DisplayName = users.GetValueOrDefault(board.OwnerId)?.DisplayName ?? null,
                    Role = "Owner",
                    JoinedAt = board.CreatedAt
                } }
                : Array.Empty<BoardMemberDto>()).ToList()
        };
    }

}
