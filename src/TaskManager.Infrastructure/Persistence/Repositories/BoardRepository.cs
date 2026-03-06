using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class BoardRepository : IBoardRepository
{
    private readonly ApplicationDbContext _db;

    public BoardRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Board?> GetByIdAsync(Guid id, bool includeColumns, bool includeMembers, CancellationToken ct = default)
    {
        var query = _db.Boards.AsQueryable();
        if (includeColumns)
            query = query.Include(b => b.Columns.OrderBy(c => c.Position))
                .ThenInclude(c => c.Tasks.OrderBy(t => t.Position))
                .ThenInclude(t => t.Tags);
        if (includeMembers)
            query = query.Include(b => b.Members);
        return await query.FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<IReadOnlyList<Board>> GetBoardsForUserAsync(string userId, bool excludeArchived, CancellationToken ct = default)
    {
        var boardIds = await _db.BoardMembers
            .Where(m => m.UserId == userId)
            .Select(m => m.BoardId)
            .ToListAsync(ct);
        var owned = await _db.Boards.Where(b => b.OwnerId == userId).Select(b => b.Id).ToListAsync(ct);
        var allIds = boardIds.Union(owned).Distinct().ToList();

        var query = _db.Boards.AsNoTracking().Where(b => allIds.Contains(b.Id));
        if (excludeArchived)
            query = query.Where(b => !b.IsArchived);
        return await query.OrderByDescending(b => b.UpdatedAt).ToListAsync(ct);
    }

    public void Add(Board board) => _db.Boards.Add(board);
    public void Update(Board board) => _db.Boards.Update(board);
}
