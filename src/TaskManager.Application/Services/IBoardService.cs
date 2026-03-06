namespace TaskManager.Application.Services;

public interface IBoardService
{
    Task<IReadOnlyList<DTOs.BoardListDto>> GetAllForUserAsync(string userId, CancellationToken ct = default);
    Task<DTOs.BoardDto?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default);
    Task<DTOs.BoardDto> CreateAsync(DTOs.CreateBoardRequest request, string userId, CancellationToken ct = default);
    Task<DTOs.BoardDto?> UpdateAsync(Guid id, DTOs.UpdateBoardRequest request, string userId, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
    Task<DTOs.BoardMemberDto?> AddMemberAsync(Guid boardId, DTOs.AddBoardMemberRequest request, string userId, CancellationToken ct = default);
    Task<bool> RemoveMemberAsync(Guid boardId, string memberUserId, string userId, CancellationToken ct = default);
    Task<DTOs.BoardMemberDto?> UpdateMemberRoleAsync(Guid boardId, string memberUserId, DTOs.UpdateMemberRoleRequest request, string userId, CancellationToken ct = default);
}
