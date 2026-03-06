using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TaskItem?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<TaskItem>> GetByColumnIdAsync(Guid columnId, CancellationToken ct = default);
    Task<int> GetMaxPositionAsync(Guid columnId, CancellationToken ct = default);
    void Add(TaskItem task);
    void Update(TaskItem task);
    void Remove(TaskItem task);
    Task<IReadOnlyList<TaskItem>> GetByColumnIdOrderedAsync(Guid columnId, CancellationToken ct = default);
}
