using TaskManager.Domain.Entities;

namespace TaskManager.Application.Services;

public static class TaskMapping
{
    public static DTOs.TaskDto MapToDto(TaskItem t)
    {
        return new DTOs.TaskDto
        {
            Id = t.Id,
            ColumnId = t.ColumnId,
            BoardId = t.Column?.BoardId,
            Title = t.Title,
            Description = t.Description,
            Position = t.Position,
            Priority = t.Priority.ToString(),
            DueDate = t.DueDate,
            CreatedById = t.CreatedById,
            AssignedToId = t.AssignedToId,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            Tags = t.Tags?.Select(tag => new DTOs.TagDto { Id = tag.Id, BoardId = tag.BoardId, Name = tag.Name, Color = tag.Color }).ToList(),
            Attachments = t.Attachments?.Select(a => new DTOs.AttachmentDto
            {
                Id = a.Id,
                TaskId = a.TaskId,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                FileSize = a.FileSize,
                UploadedById = a.UploadedById,
                UploadedAt = a.UploadedAt
            }).ToList(),
            Comments = t.Comments?.Select(c => new DTOs.CommentDto
            {
                Id = c.Id,
                TaskId = c.TaskId,
                UserId = c.UserId,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).ToList()
        };
    }
}
