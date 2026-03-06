using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Entities;

public class BoardMember
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string UserId { get; set; }
    public BoardMemberRole Role { get; set; }
    public DateTime JoinedAt { get; set; }

    public Board Board { get; set; } = null!;
}
