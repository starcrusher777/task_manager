using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface IBoardMemberRepository
{
    Task<BoardMember?> GetAsync(Guid boardId, string userId, CancellationToken ct = default);
    Task<IReadOnlyList<BoardMember>> GetByBoardIdAsync(Guid boardId, CancellationToken ct = default);
    void Add(BoardMember member);
    void Remove(BoardMember member);
}
