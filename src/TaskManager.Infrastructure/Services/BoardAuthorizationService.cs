using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Enums;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Services;

public class BoardAuthorizationService : IBoardAuthorizationService
{
    private readonly ApplicationDbContext _db;

    public BoardAuthorizationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<BoardMemberRole?> GetUserRoleAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        var board = await _db.Boards.AsNoTracking().FirstOrDefaultAsync(b => b.Id == boardId, ct);
        if (board == null) return null;
        if (board.OwnerId == userId) return BoardMemberRole.Owner;

        var member = await _db.BoardMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        return member?.Role;
    }

    public async Task<bool> CanViewAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        var role = await GetUserRoleAsync(boardId, userId, ct);
        return role != null;
    }

    public async Task<bool> CanEditBoardAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        var role = await GetUserRoleAsync(boardId, userId, ct);
        return role is BoardMemberRole.Owner or BoardMemberRole.Admin;
    }

    public async Task<bool> CanManageMembersAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        var role = await GetUserRoleAsync(boardId, userId, ct);
        return role == BoardMemberRole.Owner;
    }

    public async Task<bool> CanEditTasksAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        var role = await GetUserRoleAsync(boardId, userId, ct);
        return role is BoardMemberRole.Owner or BoardMemberRole.Admin or BoardMemberRole.Member;
    }
}
