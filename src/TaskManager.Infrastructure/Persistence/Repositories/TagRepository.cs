using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class TagRepository : ITagRepository
{
    private readonly ApplicationDbContext _db;

    public TagRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Tag>> GetByIdsAndBoardAsync(IEnumerable<Guid> ids, Guid boardId, CancellationToken ct = default)
    {
        var list = ids.ToList();
        if (list.Count == 0) return Array.Empty<Tag>();
        return await _db.Tags.Where(t => list.Contains(t.Id) && t.BoardId == boardId).ToListAsync(ct);
    }
}
