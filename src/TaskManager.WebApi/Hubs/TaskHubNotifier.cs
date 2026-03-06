using Microsoft.AspNetCore.SignalR;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;

namespace TaskManager.WebApi.Hubs;

public class TaskHubNotifier : ITaskHubNotifier
{
    private readonly IHubContext<TaskHub> _hubContext;

    public TaskHubNotifier(IHubContext<TaskHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task TaskCreatedAsync(TaskDto task, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("TaskCreated", task, ct);

    public Task TaskUpdatedAsync(TaskDto task, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("TaskUpdated", task, ct);

    public Task TaskDeletedAsync(Guid taskId, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("TaskDeleted", taskId, ct);

    public Task TaskMovedAsync(MoveTaskDto moveInfo, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("TaskMoved", moveInfo, ct);

    public Task ColumnUpdatedAsync(ColumnDto column, CancellationToken ct = default) =>
        _hubContext.Clients.Group(column.BoardId.ToString()).SendAsync("ColumnUpdated", column, ct);

    public Task ColumnDeletedAsync(Guid columnId, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("ColumnDeleted", columnId, ct);

    public Task CommentAddedAsync(Guid taskId, CommentDto comment, Guid boardId, CancellationToken ct = default) =>
        _hubContext.Clients.Group(boardId.ToString()).SendAsync("CommentAdded", taskId, comment, ct);
}
