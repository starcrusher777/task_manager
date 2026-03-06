using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Application.Services;

public class BoardService : IBoardService
{
    private readonly IBoardRepository _boardRepo;
    private readonly IBoardMemberRepository _memberRepo;
    private readonly IUnitOfWork _uow;
    private readonly IBoardAuthorizationService _auth;
    private readonly IUserStore _userStore;

    public BoardService(
        IBoardRepository boardRepo,
        IBoardMemberRepository memberRepo,
        IUnitOfWork uow,
        IBoardAuthorizationService auth,
        IUserStore userStore)
    {
        _boardRepo = boardRepo;
        _memberRepo = memberRepo;
        _uow = uow;
        _auth = auth;
        _userStore = userStore;
    }

    public async Task<IReadOnlyList<BoardListDto>> GetAllForUserAsync(string userId, CancellationToken ct = default)
    {
        var boards = await _boardRepo.GetBoardsForUserAsync(userId, excludeArchived: true, ct);
        return boards.Select(b => new BoardListDto
        {
            Id = b.Id,
            Name = b.Name,
            Description = b.Description,
            UpdatedAt = b.UpdatedAt,
            IsArchived = b.IsArchived
        }).ToList();
    }

    public async Task<BoardDto?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanViewAsync(id, userId, ct))
            return null;

        var board = await _boardRepo.GetByIdAsync(id, includeColumns: true, includeMembers: true, ct);
        if (board == null) return null;

        var memberUserIds = board.Members.Select(m => m.UserId).Append(board.OwnerId).Distinct().ToList();
        var userInfos = await GetUserInfosAsync(memberUserIds, ct);
        return MapToDto(board, userInfos);
    }

    public async Task<BoardDto> CreateAsync(CreateBoardRequest request, string userId, CancellationToken ct = default)
    {
        var board = new Board
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            OwnerId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsArchived = false
        };
        _boardRepo.Add(board);
        _memberRepo.Add(new BoardMember
        {
            Id = Guid.NewGuid(),
            BoardId = board.Id,
            UserId = userId,
            Role = BoardMemberRole.Owner,
            JoinedAt = DateTime.UtcNow
        });
        await _uow.SaveChangesAsync(ct);

        var userInfo = await _userStore.FindByIdAsync(userId, ct);
        var userInfos = new Dictionary<string, UserInfo> { [userId] = new UserInfo { Email = userInfo?.Email, DisplayName = userInfo?.DisplayName } };
        return MapToDto(board, userInfos);
    }

    public async Task<BoardDto?> UpdateAsync(Guid id, UpdateBoardRequest request, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanEditBoardAsync(id, userId, ct))
            return null;

        var board = await _boardRepo.GetByIdAsync(id, includeColumns: true, includeMembers: true, ct);
        if (board == null) return null;

        if (request.Name != null) board.Name = request.Name;
        if (request.Description != null) board.Description = request.Description;
        if (request.IsArchived.HasValue) board.IsArchived = request.IsArchived.Value;
        board.UpdatedAt = DateTime.UtcNow;
        _boardRepo.Update(board);
        await _uow.SaveChangesAsync(ct);

        var memberUserIds = board.Members.Select(m => m.UserId).Append(board.OwnerId).Distinct().ToList();
        var userInfos = await GetUserInfosAsync(memberUserIds, ct);
        return MapToDto(board, userInfos);
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanEditBoardAsync(id, userId, ct))
            return false;

        var board = await _boardRepo.GetByIdAsync(id, includeColumns: false, includeMembers: false, ct);
        if (board == null) return false;

        board.IsArchived = true;
        board.UpdatedAt = DateTime.UtcNow;
        _boardRepo.Update(board);
        await _uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<BoardMemberDto?> AddMemberAsync(Guid boardId, AddBoardMemberRequest request, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanManageMembersAsync(boardId, userId, ct))
            return null;

        var board = await _boardRepo.GetByIdAsync(boardId, includeColumns: false, includeMembers: false, ct);
        if (board == null) return null;

        var role = Enum.TryParse<BoardMemberRole>(request.Role, true, out var r) ? r : BoardMemberRole.Member;
        var member = new BoardMember
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            UserId = request.UserId,
            Role = role,
            JoinedAt = DateTime.UtcNow
        };
        _memberRepo.Add(member);
        await _uow.SaveChangesAsync(ct);

        var userInfo = await _userStore.FindByIdAsync(request.UserId, ct);
        return new BoardMemberDto
        {
            Id = member.Id,
            UserId = member.UserId,
            UserEmail = userInfo?.Email,
            DisplayName = userInfo?.DisplayName,
            Role = member.Role.ToString(),
            JoinedAt = member.JoinedAt
        };
    }

    public async Task<bool> RemoveMemberAsync(Guid boardId, string memberUserId, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanManageMembersAsync(boardId, userId, ct))
            return false;

        var member = await _memberRepo.GetAsync(boardId, memberUserId, ct);
        if (member == null) return false;
        if (member.Role == BoardMemberRole.Owner) return false;

        _memberRepo.Remove(member);
        await _uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<BoardMemberDto?> UpdateMemberRoleAsync(Guid boardId, string memberUserId, UpdateMemberRoleRequest request, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanManageMembersAsync(boardId, userId, ct))
            return null;

        var member = await _memberRepo.GetAsync(boardId, memberUserId, ct);
        if (member == null) return null;
        if (member.Role == BoardMemberRole.Owner) return null;

        if (!Enum.TryParse<BoardMemberRole>(request.Role, true, out var role))
            return null;
        member.Role = role;
        await _uow.SaveChangesAsync(ct);

        var userInfo = await _userStore.FindByIdAsync(memberUserId, ct);
        return new BoardMemberDto
        {
            Id = member.Id,
            UserId = member.UserId,
            UserEmail = userInfo?.Email,
            DisplayName = userInfo?.DisplayName,
            Role = member.Role.ToString(),
            JoinedAt = member.JoinedAt
        };
    }

    private async Task<Dictionary<string, UserInfo>> GetUserInfosAsync(IEnumerable<string> userIds, CancellationToken ct)
    {
        var result = new Dictionary<string, UserInfo>();
        foreach (var id in userIds.Distinct())
        {
            var u = await _userStore.FindByIdAsync(id, ct);
            result[id] = new UserInfo { Email = u?.Email, DisplayName = u?.DisplayName };
        }
        return result;
    }

    private static BoardDto MapToDto(Board board, Dictionary<string, UserInfo> users)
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
            Columns = board.Columns?.OrderBy(c => c.Position).Select(c => new ColumnDto
            {
                Id = c.Id,
                BoardId = c.BoardId,
                Name = c.Name,
                Position = c.Position,
                TaskLimit = c.TaskLimit,
                CreatedAt = c.CreatedAt,
                Tasks = c.Tasks?.OrderBy(t => t.Position).Select(t => TaskMapping.MapToDto(t)).ToList()
            }).ToList(),
            Members = board.Members?.Select(m =>
            {
                var u = users.GetValueOrDefault(m.UserId);
                return new BoardMemberDto
                {
                    Id = m.Id,
                    UserId = m.UserId,
                    UserEmail = u?.Email,
                    DisplayName = u?.DisplayName,
                    Role = m.Role.ToString(),
                    JoinedAt = m.JoinedAt
                };
            }).Concat(board.OwnerId != null && (board.Members?.Any(m => m.UserId == board.OwnerId) != true)
                ? new[] { new BoardMemberDto
                {
                    Id = Guid.Empty,
                    UserId = board.OwnerId,
                    UserEmail = users.GetValueOrDefault(board.OwnerId)?.Email,
                    DisplayName = users.GetValueOrDefault(board.OwnerId)?.DisplayName,
                    Role = "Owner",
                    JoinedAt = board.CreatedAt
                } }
                : Array.Empty<BoardMemberDto>()).ToList()
        };
    }
}
