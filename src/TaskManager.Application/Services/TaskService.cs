using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Application.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepo;
    private readonly IColumnRepository _columnRepo;
    private readonly ICommentRepository _commentRepo;
    private readonly IAttachmentRepository _attachmentRepo;
    private readonly ITagRepository _tagRepo;
    private readonly IUnitOfWork _uow;
    private readonly IBoardAuthorizationService _auth;
    private readonly IUserStore _userStore;
    private readonly ITaskHubNotifier _notifier;

    public TaskService(
        ITaskRepository taskRepo,
        IColumnRepository columnRepo,
        ICommentRepository commentRepo,
        IAttachmentRepository attachmentRepo,
        ITagRepository tagRepo,
        IUnitOfWork uow,
        IBoardAuthorizationService auth,
        IUserStore userStore,
        ITaskHubNotifier notifier)
    {
        _taskRepo = taskRepo;
        _columnRepo = columnRepo;
        _commentRepo = commentRepo;
        _attachmentRepo = attachmentRepo;
        _tagRepo = tagRepo;
        _uow = uow;
        _auth = auth;
        _userStore = userStore;
        _notifier = notifier;
    }

    public async Task<IReadOnlyList<TaskDto>> GetByColumnIdAsync(Guid columnId, string userId, CancellationToken ct = default)
    {
        var column = await _columnRepo.GetByIdAsync(columnId, includeTasks: false, ct);
        if (column == null) return Array.Empty<TaskDto>();
        if (!await _auth.CanViewAsync(column.BoardId, userId, ct))
            return Array.Empty<TaskDto>();

        var tasks = await _taskRepo.GetByColumnIdAsync(columnId, ct);
        return tasks.Select(TaskMapping.MapToDto).ToList();
    }

    public async Task<TaskDto?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdWithDetailsAsync(id, ct);
        if (task == null) return null;
        if (!await _auth.CanViewAsync(task.Column.BoardId, userId, ct))
            return null;
        return TaskMapping.MapToDto(task);
    }

    public async Task<TaskDto?> CreateAsync(Guid columnId, CreateTaskRequest request, string userId, CancellationToken ct = default)
    {
        var column = await _columnRepo.GetByIdAsync(columnId, includeTasks: false, ct);
        if (column == null) return null;
        if (!await _auth.CanEditTasksAsync(column.BoardId, userId, ct))
            return null;

        var maxPos = await _taskRepo.GetMaxPositionAsync(columnId, ct);
        var priority = Enum.TryParse<TaskPriority>(request.Priority, true, out var p) ? p : TaskPriority.Medium;

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ColumnId = columnId,
            Title = request.Title,
            Description = request.Description,
            Position = maxPos + 1,
            Priority = priority,
            DueDate = request.DueDate,
            CreatedById = userId,
            AssignedToId = request.AssignedToId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        if (request.TagIds?.Count > 0)
        {
            var tags = await _tagRepo.GetByIdsAndBoardAsync(request.TagIds, column.BoardId, ct);
            foreach (var tag in tags)
                task.Tags.Add(tag);
        }
        _taskRepo.Add(task);
        await _uow.SaveChangesAsync(ct);

        var created = await _taskRepo.GetByIdWithDetailsAsync(task.Id, ct);
        var dto = created != null ? TaskMapping.MapToDto(created) : TaskMapping.MapToDto(task);
        await _notifier.TaskCreatedAsync(dto, column.BoardId, ct);
        return dto;
    }

    public async Task<TaskDto?> UpdateAsync(Guid id, UpdateTaskRequest request, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdWithDetailsAsync(id, ct);
        if (task == null) return null;
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, userId, ct))
            return null;

        if (request.Title != null) task.Title = request.Title;
        if (request.Description != null) task.Description = request.Description;
        if (request.Priority != null && Enum.TryParse<TaskPriority>(request.Priority, true, out var p)) task.Priority = p;
        if (request.DueDate.HasValue) task.DueDate = request.DueDate;
        if (request.AssignedToId != null) task.AssignedToId = request.AssignedToId;
        if (request.TagIds != null)
        {
            task.Tags.Clear();
            var tags = await _tagRepo.GetByIdsAndBoardAsync(request.TagIds, task.Column.BoardId, ct);
            foreach (var tag in tags)
                task.Tags.Add(tag);
        }
        task.UpdatedAt = DateTime.UtcNow;
        _taskRepo.Update(task);
        await _uow.SaveChangesAsync(ct);

        var updated = await _taskRepo.GetByIdWithDetailsAsync(id, ct);
        var dto = updated != null ? TaskMapping.MapToDto(updated) : TaskMapping.MapToDto(task);
        await _notifier.TaskUpdatedAsync(dto, task.Column.BoardId, ct);
        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdAsync(id, ct);
        if (task == null) return false;
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, userId, ct))
            return false;

        var boardId = task.Column.BoardId;
        _taskRepo.Remove(task);
        await _uow.SaveChangesAsync(ct);
        await _notifier.TaskDeletedAsync(id, boardId, ct);
        return true;
    }

    public async Task<TaskDto?> MoveAsync(Guid id, MoveTaskRequest request, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdWithDetailsAsync(id, ct);
        if (task == null) return null;

        var targetColumn = await _columnRepo.GetByIdAsync(request.TargetColumnId, includeTasks: false, ct);
        if (targetColumn == null) return null;
        if (task.Column.BoardId != targetColumn.BoardId)
            return null;
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, userId, ct))
            return null;

        var fromColumnId = task.ColumnId;
        task.ColumnId = request.TargetColumnId;
        task.Position = request.Position;
        task.UpdatedAt = DateTime.UtcNow;

        var others = await _taskRepo.GetByColumnIdOrderedAsync(request.TargetColumnId, ct);
        var idx = 0;
        foreach (var t in others.Where(t => t.Id != id))
        {
            if (idx == request.Position) idx++;
            t.Position = idx++;
            _taskRepo.Update(t);
        }
        _taskRepo.Update(task);
        await _uow.SaveChangesAsync(ct);

        var dto = TaskMapping.MapToDto(task);
        await _notifier.TaskMovedAsync(new MoveTaskDto
        {
            TaskId = task.Id,
            FromColumnId = fromColumnId,
            ToColumnId = request.TargetColumnId,
            Position = request.Position
        }, task.Column.BoardId, ct);
        return dto;
    }

    public async Task<CommentDto?> AddCommentAsync(Guid taskId, AddCommentRequest request, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdAsync(taskId, ct);
        if (task == null) return null;
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, userId, ct))
            return null;

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            UserId = userId,
            Content = request.Content,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _commentRepo.Add(comment);
        await _uow.SaveChangesAsync(ct);

        var user = await _userStore.FindByIdAsync(userId, ct);
        var dto = new CommentDto
        {
            Id = comment.Id,
            TaskId = comment.TaskId,
            UserId = comment.UserId,
            UserDisplayName = user?.DisplayName ?? user?.Email,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
        await _notifier.CommentAddedAsync(taskId, dto, task.Column.BoardId, ct);
        return dto;
    }

    public async Task<AttachmentDto?> AddAttachmentAsync(Guid taskId, string fileName, string fileUrl, long fileSize, string userId, CancellationToken ct = default)
    {
        var task = await _taskRepo.GetByIdAsync(taskId, ct);
        if (task == null) return null;
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, userId, ct))
            return null;

        var attachment = new Attachment
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            FileName = fileName,
            FileUrl = fileUrl,
            FileSize = fileSize,
            UploadedById = userId,
            UploadedAt = DateTime.UtcNow
        };
        _attachmentRepo.Add(attachment);
        await _uow.SaveChangesAsync(ct);

        return new AttachmentDto
        {
            Id = attachment.Id,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            FileUrl = attachment.FileUrl,
            FileSize = attachment.FileSize,
            UploadedById = attachment.UploadedById,
            UploadedAt = attachment.UploadedAt
        };
    }
}
