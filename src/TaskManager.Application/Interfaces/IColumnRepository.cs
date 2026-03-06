using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface IColumnRepository
{
    Task<Column?> GetByIdAsync(Guid id, bool includeTasks = false, CancellationToken ct = default);
    Task<IReadOnlyList<Column>> GetByBoardIdAsync(Guid boardId, CancellationToken ct = default);
    Task<int> GetMaxPositionAsync(Guid boardId, CancellationToken ct = default);
    void Add(Column column);
    void Update(Column column);
    void Remove(Column column);
    Task<IReadOnlyList<Column>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}
