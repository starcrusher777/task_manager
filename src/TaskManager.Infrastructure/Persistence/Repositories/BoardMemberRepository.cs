using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class BoardMemberRepository : IBoardMemberRepository
{
    private readonly ApplicationDbContext _db;

    public BoardMemberRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<BoardMember?> GetAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        return await _db.BoardMembers.FirstOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
    }

    public async Task<IReadOnlyList<BoardMember>> GetByBoardIdAsync(Guid boardId, CancellationToken ct = default)
    {
        return await _db.BoardMembers.Where(m => m.BoardId == boardId).ToListAsync(ct);
    }

    public void Add(BoardMember member) => _db.BoardMembers.Add(member);
    public void Remove(BoardMember member) => _db.BoardMembers.Remove(member);
}
