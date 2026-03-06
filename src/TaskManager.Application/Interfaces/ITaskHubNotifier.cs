namespace TaskManager.Application.Interfaces;

public interface ITaskHubNotifier
{
    Task TaskCreatedAsync(DTOs.TaskDto task, Guid boardId, CancellationToken ct = default);
    Task TaskUpdatedAsync(DTOs.TaskDto task, Guid boardId, CancellationToken ct = default);
    Task TaskDeletedAsync(Guid taskId, Guid boardId, CancellationToken ct = default);
    Task TaskMovedAsync(DTOs.MoveTaskDto moveInfo, Guid boardId, CancellationToken ct = default);
    Task ColumnUpdatedAsync(DTOs.ColumnDto column, CancellationToken ct = default);
    Task ColumnDeletedAsync(Guid columnId, Guid boardId, CancellationToken ct = default);
    Task CommentAddedAsync(Guid taskId, DTOs.CommentDto comment, Guid boardId, CancellationToken ct = default);
}
