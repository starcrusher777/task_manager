using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public class AttachmentRepository : IAttachmentRepository
{
    private readonly ApplicationDbContext _db;

    public AttachmentRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public void Add(Attachment attachment) => _db.Attachments.Add(attachment);
}
