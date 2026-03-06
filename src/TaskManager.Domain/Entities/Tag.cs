namespace TaskManager.Domain.Entities;

public class Tag
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public required string Color { get; set; }

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
