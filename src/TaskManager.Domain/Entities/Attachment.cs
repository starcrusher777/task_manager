namespace TaskManager.Domain.Entities;

public class Attachment
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public required string FileName { get; set; }
    public required string FileUrl { get; set; }
    public long FileSize { get; set; }
    public required string UploadedById { get; set; }
    public DateTime UploadedAt { get; set; }

    public TaskItem Task { get; set; } = null!;
}
