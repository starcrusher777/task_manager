using TaskManager.Domain.Entities;

namespace TaskManager.Application.Interfaces;

public interface ICommentRepository
{
    void Add(Comment comment);
}
