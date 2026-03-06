using Task_Manager.Models.Enums;

namespace Task_Manager.DTOs;

public class TaskDto
{
    public Guid Id { get; set; }
    public Guid ColumnId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Position { get; set; }
    public string Priority { get; set; } = nameof(TaskPriority.Medium);
    public DateTime? DueDate { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public string? AssignedToId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<TagDto>? Tags { get; set; }
    public List<AttachmentDto>? Attachments { get; set; }
    public List<CommentDto>? Comments { get; set; }
}

public class CreateTaskRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = nameof(TaskPriority.Medium);
    public DateTime? DueDate { get; set; }
    public string? AssignedToId { get; set; }
    public List<Guid>? TagIds { get; set; }
}

public class UpdateTaskRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public DateTime? DueDate { get; set; }
    public string? AssignedToId { get; set; }
    public List<Guid>? TagIds { get; set; }
}

public class MoveTaskRequest
{
    public Guid TargetColumnId { get; set; }
    public int Position { get; set; }
}

public class MoveTaskDto
{
    public Guid TaskId { get; set; }
    public Guid FromColumnId { get; set; }
    public Guid ToColumnId { get; set; }
    public int Position { get; set; }
}

public class AddCommentRequest
{
    public string Content { get; set; } = string.Empty;
}

public class CommentDto
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? UserDisplayName { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TagDto
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public class AttachmentDto
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string UploadedById { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}
