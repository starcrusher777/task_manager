namespace TaskManager.Domain.Entities;

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsArchived { get; set; }

    public ICollection<Column> Columns { get; set; } = new List<Column>();
    public ICollection<BoardMember> Members { get; set; } = new List<BoardMember>();
}
