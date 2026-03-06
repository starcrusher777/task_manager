using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly ApplicationDbContext _db;

    public TaskRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Tasks.Include(t => t.Column).FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<TaskItem?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Tasks
            .Include(t => t.Column)
            .Include(t => t.Tags)
            .Include(t => t.Attachments)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByColumnIdAsync(Guid columnId, CancellationToken ct = default)
    {
        return await _db.Tasks
            .AsNoTracking()
            .Where(t => t.ColumnId == columnId)
            .OrderBy(t => t.Position)
            .Include(t => t.Tags)
            .Include(t => t.Attachments)
            .Include(t => t.Comments)
            .ToListAsync(ct);
    }

    public async Task<int> GetMaxPositionAsync(Guid columnId, CancellationToken ct = default)
    {
        var max = await _db.Tasks.Where(t => t.ColumnId == columnId).MaxAsync(t => (int?)t.Position, ct);
        return max ?? -1;
    }

    public void Add(TaskItem task) => _db.Tasks.Add(task);
    public void Update(TaskItem task) => _db.Tasks.Update(task);
    public void Remove(TaskItem task) => _db.Tasks.Remove(task);

    public async Task<IReadOnlyList<TaskItem>> GetByColumnIdOrderedAsync(Guid columnId, CancellationToken ct = default)
    {
        return await _db.Tasks
            .Where(t => t.ColumnId == columnId)
            .OrderBy(t => t.Position)
            .ToListAsync(ct);
    }
}
