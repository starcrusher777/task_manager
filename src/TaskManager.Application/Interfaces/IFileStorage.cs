namespace TaskManager.Application.Interfaces;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream fileStream, Guid boardId, string fileName, long fileSize, CancellationToken ct = default);
}
