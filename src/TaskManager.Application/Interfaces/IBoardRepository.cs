using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface IBoardRepository
{
    Task<Board?> GetByIdAsync(Guid id, bool includeColumns, bool includeMembers, CancellationToken ct = default);
    Task<IReadOnlyList<Board>> GetBoardsForUserAsync(string userId, bool excludeArchived, CancellationToken ct = default);
    void Add(Board board);
    void Update(Board board);
}
