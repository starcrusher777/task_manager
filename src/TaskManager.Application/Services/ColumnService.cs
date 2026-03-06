using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Services;

public class ColumnService : IColumnService
{
    private readonly IColumnRepository _columnRepo;
    private readonly IUnitOfWork _uow;
    private readonly IBoardAuthorizationService _auth;
    private readonly ITaskHubNotifier _notifier;

    public ColumnService(
        IColumnRepository columnRepo,
        IUnitOfWork uow,
        IBoardAuthorizationService auth,
        ITaskHubNotifier notifier)
    {
        _columnRepo = columnRepo;
        _uow = uow;
        _auth = auth;
        _notifier = notifier;
    }

    public async Task<IReadOnlyList<ColumnDto>> GetByBoardIdAsync(Guid boardId, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanViewAsync(boardId, userId, ct))
            return Array.Empty<ColumnDto>();

        var columns = await _columnRepo.GetByBoardIdAsync(boardId, ct);
        return columns.Select(c => new ColumnDto
        {
            Id = c.Id,
            BoardId = c.BoardId,
            Name = c.Name,
            Position = c.Position,
            TaskLimit = c.TaskLimit,
            CreatedAt = c.CreatedAt,
            Tasks = c.Tasks?.OrderBy(t => t.Position).Select(TaskMapping.MapToDto).ToList()
        }).ToList();
    }

    public async Task<ColumnDto?> CreateAsync(Guid boardId, CreateColumnRequest request, string userId, CancellationToken ct = default)
    {
        if (!await _auth.CanEditBoardAsync(boardId, userId, ct))
            return null;

        var maxPos = await _columnRepo.GetMaxPositionAsync(boardId, ct);
        var position = request.Position ?? maxPos + 1;

        var column = new Column
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            Name = request.Name,
            Position = position,
            TaskLimit = request.TaskLimit,
            CreatedAt = DateTime.UtcNow
        };
        _columnRepo.Add(column);
        await _uow.SaveChangesAsync(ct);

        var dto = new ColumnDto
        {
            Id = column.Id,
            BoardId = column.BoardId,
            Name = column.Name,
            Position = column.Position,
            TaskLimit = column.TaskLimit,
            CreatedAt = column.CreatedAt,
            Tasks = new List<TaskDto>()
        };
        await _notifier.ColumnUpdatedAsync(dto, ct);
        return dto;
    }

    public async Task<ColumnDto?> UpdateAsync(Guid id, UpdateColumnRequest request, string userId, CancellationToken ct = default)
    {
        var column = await _columnRepo.GetByIdAsync(id, includeTasks: true, ct);
        if (column == null) return null;
        if (!await _auth.CanEditBoardAsync(column.BoardId, userId, ct))
            return null;

        if (request.Name != null) column.Name = request.Name;
        if (request.Position.HasValue) column.Position = request.Position.Value;
        if (request.TaskLimit.HasValue) column.TaskLimit = request.TaskLimit;
        _columnRepo.Update(column);
        await _uow.SaveChangesAsync(ct);

        var columns = await _columnRepo.GetByBoardIdAsync(column.BoardId, ct);
        var updated = columns.First(c => c.Id == id);
        var dto = new ColumnDto
        {
            Id = updated.Id,
            BoardId = updated.BoardId,
            Name = updated.Name,
            Position = updated.Position,
            TaskLimit = updated.TaskLimit,
            CreatedAt = updated.CreatedAt,
            Tasks = updated.Tasks?.OrderBy(t => t.Position).Select(TaskMapping.MapToDto).ToList()
        };
        await _notifier.ColumnUpdatedAsync(dto, ct);
        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var column = await _columnRepo.GetByIdAsync(id, includeTasks: false, ct);
        if (column == null) return false;
        if (!await _auth.CanEditBoardAsync(column.BoardId, userId, ct))
            return false;

        var boardId = column.BoardId;
        _columnRepo.Remove(column);
        await _uow.SaveChangesAsync(ct);
        await _notifier.ColumnDeletedAsync(id, boardId, ct);
        return true;
    }

    public async Task ReorderAsync(ReorderColumnsRequest request, string userId, CancellationToken ct = default)
    {
        if (request.ColumnOrders.Count == 0) return;

        var ids = request.ColumnOrders.Select(x => x.ColumnId).ToList();
        var columns = await _columnRepo.GetByIdsAsync(ids, ct);
        if (columns.Count == 0) return;

        var boardId = columns[0].BoardId;
        if (!columns.All(c => c.BoardId == boardId))
            return;
        if (!await _auth.CanEditBoardAsync(boardId, userId, ct))
            return;

        var posMap = request.ColumnOrders.ToDictionary(x => x.ColumnId, x => x.Position);
        foreach (var c in columns)
        {
            if (posMap.TryGetValue(c.Id, out var pos))
                c.Position = pos;
            _columnRepo.Update(c);
        }
        await _uow.SaveChangesAsync(ct);
    }
}
