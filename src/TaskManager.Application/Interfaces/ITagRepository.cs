using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetByIdsAndBoardAsync(IEnumerable<Guid> ids, Guid boardId, CancellationToken ct = default);
}
