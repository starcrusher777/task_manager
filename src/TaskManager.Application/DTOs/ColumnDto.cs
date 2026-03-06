namespace TaskManager.Application.DTOs;

public class ColumnDto
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public int? TaskLimit { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TaskDto>? Tasks { get; set; }
}

public class CreateColumnRequest
{
    public string Name { get; set; } = string.Empty;
    public int? Position { get; set; }
    public int? TaskLimit { get; set; }
}

public class UpdateColumnRequest
{
    public string? Name { get; set; }
    public int? Position { get; set; }
    public int? TaskLimit { get; set; }
}

public class ReorderColumnsRequest
{
    public List<ColumnOrderItem> ColumnOrders { get; set; } = new();
}

public class ColumnOrderItem
{
    public Guid ColumnId { get; set; }
    public int Position { get; set; }
}
