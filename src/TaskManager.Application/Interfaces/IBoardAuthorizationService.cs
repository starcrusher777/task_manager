namespace TaskManager.Application.Interfaces;

public interface IBoardAuthorizationService
{
    Task<Domain.Enums.BoardMemberRole?> GetUserRoleAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<bool> CanViewAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<bool> CanEditBoardAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<bool> CanManageMembersAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<bool> CanEditTasksAsync(Guid boardId, string userId, CancellationToken ct = default);
}
