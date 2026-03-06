using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface IAttachmentRepository
{
    void Add(Attachment attachment);
}
