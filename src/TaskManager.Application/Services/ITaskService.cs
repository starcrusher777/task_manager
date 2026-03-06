namespace TaskManager.Application.Services;

public interface ITaskService
{
    Task<IReadOnlyList<DTOs.TaskDto>> GetByColumnIdAsync(Guid columnId, string userId, CancellationToken ct = default);
    Task<DTOs.TaskDto?> GetByIdAsync(Guid id, string userId, CancellationToken ct = default);
    Task<DTOs.TaskDto?> CreateAsync(Guid columnId, DTOs.CreateTaskRequest request, string userId, CancellationToken ct = default);
    Task<DTOs.TaskDto?> UpdateAsync(Guid id, DTOs.UpdateTaskRequest request, string userId, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
    Task<DTOs.TaskDto?> MoveAsync(Guid id, DTOs.MoveTaskRequest request, string userId, CancellationToken ct = default);
    Task<DTOs.CommentDto?> AddCommentAsync(Guid taskId, DTOs.AddCommentRequest request, string userId, CancellationToken ct = default);
    Task<DTOs.AttachmentDto?> AddAttachmentAsync(Guid taskId, string fileName, string fileUrl, long fileSize, string userId, CancellationToken ct = default);
}
