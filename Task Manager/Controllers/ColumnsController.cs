using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Task_Manager.Data;
using Task_Manager.DTOs;
using Task_Manager.Hubs;
using Task_Manager.Models;
using Task_Manager.Services;

namespace Task_Manager.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class ColumnsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly BoardAuthorizationService _auth;
    private readonly IHubContext<TaskHub> _hubContext;

    public ColumnsController(ApplicationDbContext db, BoardAuthorizationService auth, IHubContext<TaskHub> hubContext)
    {
        _db = db;
        _auth = auth;
        _hubContext = hubContext;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet("boards/{boardId:guid}/columns")]
    public async Task<ActionResult<List<ColumnDto>>> GetByBoard(Guid boardId, CancellationToken ct)
    {
        if (!await _auth.CanViewAsync(boardId, UserId, ct))
            return Forbid();

        var columns = await _db.Columns
            .AsNoTracking()
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.Position)
            .Include(c => c.Tasks.OrderBy(t => t.Position))
            .ThenInclude(t => t.Tags)
            .ToListAsync(ct);

        var dtos = columns.Select(c => new ColumnDto
        {
            Id = c.Id,
            BoardId = c.BoardId,
            Name = c.Name,
            Position = c.Position,
            TaskLimit = c.TaskLimit,
            CreatedAt = c.CreatedAt,
            Tasks = c.Tasks.Select(t => TaskMappingHelper.ToDto(t)).ToList()
        }).ToList();
        return Ok(dtos);
    }

    [HttpPost("boards/{boardId:guid}/columns")]
    public async Task<ActionResult<ColumnDto>> Create(Guid boardId, [FromBody] CreateColumnRequest request, CancellationToken ct)
    {
        if (!await _auth.CanEditBoardAsync(boardId, UserId, ct))
            return Forbid();

        var maxPos = await _db.Columns.Where(c => c.BoardId == boardId).MaxAsync(c => (int?)c.Position, ct) ?? -1;
        var position = request.Position ?? maxPos + 1;

        var column = new Column
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            Name = request.Name,
            Position = position,
            TaskLimit = request.TaskLimit,
            CreatedAt = DateTime.UtcNow
        };
        _db.Columns.Add(column);
        await _db.SaveChangesAsync(ct);

        var columnDto = new ColumnDto
        {
            Id = column.Id,
            BoardId = column.BoardId,
            Name = column.Name,
            Position = column.Position,
            TaskLimit = column.TaskLimit,
            CreatedAt = column.CreatedAt,
            Tasks = new List<TaskDto>()
        };
        await _hubContext.Clients.Group(boardId.ToString()).SendAsync("ColumnUpdated", columnDto, ct);

        return CreatedAtAction(nameof(GetByBoard), new { boardId }, columnDto);
    }

    [HttpPut("columns/{id:guid}")]
    public async Task<ActionResult<ColumnDto>> Update(Guid id, [FromBody] UpdateColumnRequest request, CancellationToken ct)
    {
        var column = await _db.Columns.Include(c => c.Tasks).ThenInclude(t => t.Tags).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (column == null) return NotFound();
        if (!await _auth.CanEditBoardAsync(column.BoardId, UserId, ct))
            return Forbid();

        if (request.Name != null) column.Name = request.Name;
        if (request.Position.HasValue) column.Position = request.Position.Value;
        if (request.TaskLimit.HasValue) column.TaskLimit = request.TaskLimit;
        await _db.SaveChangesAsync(ct);

        var columnDto = new ColumnDto
        {
            Id = column.Id,
            BoardId = column.BoardId,
            Name = column.Name,
            Position = column.Position,
            TaskLimit = column.TaskLimit,
            CreatedAt = column.CreatedAt,
            Tasks = column.Tasks.OrderBy(t => t.Position).Select(t => TaskMappingHelper.ToDto(t)).ToList()
        };
        await _hubContext.Clients.Group(column.BoardId.ToString()).SendAsync("ColumnUpdated", columnDto, ct);
        return Ok(columnDto);
    }

    [HttpDelete("columns/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var column = await _db.Columns.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (column == null) return NotFound();
        if (!await _auth.CanEditBoardAsync(column.BoardId, UserId, ct))
            return Forbid();

        var boardId = column.BoardId;
        _db.Columns.Remove(column);
        await _db.SaveChangesAsync(ct);
        await _hubContext.Clients.Group(boardId.ToString()).SendAsync("ColumnDeleted", id, ct);
        return NoContent();
    }

    [HttpPatch("columns/reorder")]
    public async Task<IActionResult> Reorder([FromBody] ReorderColumnsRequest request, CancellationToken ct)
    {
        if (request.ColumnOrders.Count == 0) return Ok();
        var ids = request.ColumnOrders.Select(x => x.ColumnId).ToList();
        var columns = await _db.Columns.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        if (columns.Count == 0) return Ok();
        var boardId = columns.First().BoardId;
        if (!columns.All(c => c.BoardId == boardId))
            return BadRequest("All columns must belong to the same board.");
        if (!await _auth.CanEditBoardAsync(boardId, UserId, ct))
            return Forbid();

        var posMap = request.ColumnOrders.ToDictionary(x => x.ColumnId, x => x.Position);
        foreach (var c in columns)
            if (posMap.TryGetValue(c.Id, out var pos))
                c.Position = pos;
        await _db.SaveChangesAsync(ct);
        return Ok();
    }
}
