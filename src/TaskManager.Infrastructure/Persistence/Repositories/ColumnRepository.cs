using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class ColumnRepository : IColumnRepository
{
    private readonly ApplicationDbContext _db;

    public ColumnRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Column?> GetByIdAsync(Guid id, bool includeTasks = false, CancellationToken ct = default)
    {
        var query = _db.Columns.AsQueryable();
        if (includeTasks)
            query = query.Include(c => c.Tasks.OrderBy(t => t.Position)).ThenInclude(t => t.Tags);
        return await query.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyList<Column>> GetByBoardIdAsync(Guid boardId, CancellationToken ct = default)
    {
        return await _db.Columns
            .Include(c => c.Tasks.OrderBy(t => t.Position))
            .ThenInclude(t => t.Tags)
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.Position)
            .ToListAsync(ct);
    }

    public async Task<int> GetMaxPositionAsync(Guid boardId, CancellationToken ct = default)
    {
        var max = await _db.Columns.Where(c => c.BoardId == boardId).MaxAsync(c => (int?)c.Position, ct);
        return max ?? -1;
    }

    public void Add(Column column) => _db.Columns.Add(column);
    public void Update(Column column) => _db.Columns.Update(column);
    public void Remove(Column column) => _db.Columns.Remove(column);

    public async Task<IReadOnlyList<Column>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var list = ids.ToList();
        if (list.Count == 0) return Array.Empty<Column>();
        return await _db.Columns.Where(c => list.Contains(c.Id)).ToListAsync(ct);
    }
}
