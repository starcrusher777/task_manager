using System.IO;
using TaskManager.Application.Interfaces;

namespace TaskManager.Infrastructure.Services;

public class FileStorage : IFileStorage
{
    private readonly string _basePath;

    public FileStorage(string basePath)
    {
        _basePath = basePath;
    }

    public async Task<string> SaveAsync(Stream fileStream, Guid boardId, string fileName, long fileSize, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName);
        var savedName = $"{Guid.NewGuid()}{ext}";
        var dir = Path.Combine(_basePath, boardId.ToString());
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, savedName);
        await using (var fs = File.Create(path))
            await fileStream.CopyToAsync(fs, ct);
        return $"/uploads/{boardId}/{savedName}";
    }
}
