namespace TaskManager.Application.Services;

public interface IColumnService
{
    Task<IReadOnlyList<DTOs.ColumnDto>> GetByBoardIdAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<DTOs.ColumnDto?> CreateAsync(Guid boardId, DTOs.CreateColumnRequest request, string userId, CancellationToken ct = default);
    Task<DTOs.ColumnDto?> UpdateAsync(Guid id, DTOs.UpdateColumnRequest request, string userId, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
    Task ReorderAsync(DTOs.ReorderColumnsRequest request, string userId, CancellationToken ct = default);
}
