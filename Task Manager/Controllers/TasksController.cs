using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Task_Manager.Data;
using Task_Manager.DTOs;
using Task_Manager.Hubs;
using Task_Manager.Models;
using Task_Manager.Models.Enums;
using Task_Manager.Services;

namespace Task_Manager.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly BoardAuthorizationService _auth;
    private readonly IHubContext<TaskHub> _hubContext;

    public TasksController(ApplicationDbContext db, BoardAuthorizationService auth, IHubContext<TaskHub> hubContext)
    {
        _db = db;
        _auth = auth;
        _hubContext = hubContext;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet("columns/{columnId:guid}/tasks")]
    public async Task<ActionResult<List<TaskDto>>> GetByColumn(Guid columnId, CancellationToken ct)
    {
        var column = await _db.Columns.FindAsync(new object[] { columnId }, ct);
        if (column == null) return NotFound();
        if (!await _auth.CanViewAsync(column.BoardId, UserId, ct))
            return Forbid();

        var tasks = await _db.Tasks
            .AsNoTracking()
            .Where(t => t.ColumnId == columnId)
            .OrderBy(t => t.Position)
            .Include(t => t.Tags)
            .Include(t => t.Attachments)
            .Include(t => t.Comments)
            .ToListAsync(ct);
        return Ok(tasks.Select(TaskMappingHelper.ToDto).ToList());
    }

    [HttpGet("tasks/{id:guid}")]
    public async Task<ActionResult<TaskDto>> GetById(Guid id, CancellationToken ct)
    {
        var task = await _db.Tasks
            .AsNoTracking()
            .Include(t => t.Column)
            .Include(t => t.Tags)
            .Include(t => t.Attachments)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();
        if (!await _auth.CanViewAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        var dto = TaskMappingHelper.ToDto(task);
        return Ok(dto);
    }

    [HttpPost("columns/{columnId:guid}/tasks")]
    public async Task<ActionResult<TaskDto>> Create(Guid columnId, [FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        var column = await _db.Columns.FindAsync(new object[] { columnId }, ct);
        if (column == null) return NotFound();
        if (!await _auth.CanEditTasksAsync(column.BoardId, UserId, ct))
            return Forbid();

        var maxPos = await _db.Tasks.Where(t => t.ColumnId == columnId).MaxAsync(t => (int?)t.Position, ct) ?? -1;
        var priority = Enum.TryParse<TaskPriority>(request.Priority, true, out var p) ? p : TaskPriority.Medium;

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ColumnId = columnId,
            Title = request.Title,
            Description = request.Description,
            Position = maxPos + 1,
            Priority = priority,
            DueDate = request.DueDate,
            CreatedById = UserId,
            AssignedToId = request.AssignedToId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Tasks.Add(task);
        if (request.TagIds?.Count > 0)
        {
            var tags = await _db.Tags.Where(t => request.TagIds.Contains(t.Id) && t.BoardId == column.BoardId).ToListAsync(ct);
            foreach (var tag in tags)
                task.Tags.Add(tag);
        }
        await _db.SaveChangesAsync(ct);

        await _db.Entry(task).Collection(t => t.Tags).LoadAsync(ct);
        var dto = TaskMappingHelper.ToDto(task);
        await _hubContext.Clients.Group(column.BoardId.ToString()).SendAsync("TaskCreated", dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, dto);
    }

    [HttpPut("tasks/{id:guid}")]
    public async Task<ActionResult<TaskDto>> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.Include(t => t.Column).Include(t => t.Tags).Include(t => t.Attachments).Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        if (request.Title != null) task.Title = request.Title;
        if (request.Description != null) task.Description = request.Description;
        if (request.Priority != null && Enum.TryParse<TaskPriority>(request.Priority, true, out var p)) task.Priority = p;
        if (request.DueDate.HasValue) task.DueDate = request.DueDate;
        if (request.AssignedToId != null) task.AssignedToId = request.AssignedToId;
        if (request.TagIds != null)
        {
            task.Tags.Clear();
            var tags = await _db.Tags.Where(t => request.TagIds.Contains(t.Id) && t.BoardId == task.Column.BoardId).ToListAsync(ct);
            foreach (var tag in tags)
                task.Tags.Add(tag);
        }
        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var dto = TaskMappingHelper.ToDto(task);
        await _hubContext.Clients.Group(task.Column.BoardId.ToString()).SendAsync("TaskUpdated", dto, ct);
        return Ok(dto);
    }

    [HttpDelete("tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var task = await _db.Tasks.Include(t => t.Column).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        var boardId = task.Column.BoardId;
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
        await _hubContext.Clients.Group(boardId.ToString()).SendAsync("TaskDeleted", id, ct);
        return NoContent();
    }

    [HttpPatch("tasks/{id:guid}/move")]
    public async Task<ActionResult<TaskDto>> Move(Guid id, [FromBody] MoveTaskRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.Include(t => t.Column).Include(t => t.Tags).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();

        var targetColumn = await _db.Columns.FindAsync(new object[] { request.TargetColumnId }, ct);
        if (targetColumn == null) return NotFound();
        if (task.Column.BoardId != targetColumn.BoardId)
            return BadRequest("Target column must be on the same board.");
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        var fromColumnId = task.ColumnId;
        task.ColumnId = request.TargetColumnId;
        task.Position = request.Position;
        task.UpdatedAt = DateTime.UtcNow;

        if (fromColumnId != request.TargetColumnId)
        {
            var others = await _db.Tasks.Where(t => t.ColumnId == request.TargetColumnId && t.Id != id).OrderBy(t => t.Position).ToListAsync(ct);
            var idx = 0;
            foreach (var t in others)
            {
                if (idx == request.Position) idx++;
                t.Position = idx++;
            }
        }
        else
        {
            var others = await _db.Tasks.Where(t => t.ColumnId == request.TargetColumnId && t.Id != id).OrderBy(t => t.Position).ToListAsync(ct);
            var idx = 0;
            foreach (var t in others)
            {
                if (idx == request.Position) idx++;
                t.Position = idx++;
            }
        }
        await _db.SaveChangesAsync(ct);

        var dto = TaskMappingHelper.ToDto(task);
        await _hubContext.Clients.Group(task.Column.BoardId.ToString()).SendAsync("TaskMoved", new MoveTaskDto
        {
            TaskId = task.Id,
            FromColumnId = fromColumnId,
            ToColumnId = request.TargetColumnId,
            Position = request.Position
        }, ct);
        return Ok(dto);
    }

    [HttpPost("tasks/{id:guid}/comments")]
    public async Task<ActionResult<CommentDto>> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.Include(t => t.Column).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TaskId = id,
            UserId = UserId,
            Content = request.Content,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Comments.Add(comment);
        await _db.SaveChangesAsync(ct);

        var user = await _db.Users.FindAsync(new object[] { UserId }, ct);
        var dto = new CommentDto
        {
            Id = comment.Id,
            TaskId = comment.TaskId,
            UserId = comment.UserId,
            UserDisplayName = user?.DisplayName ?? user?.UserName,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
        await _hubContext.Clients.Group(task.Column.BoardId.ToString()).SendAsync("CommentAdded", id, dto, ct);
        return Ok(dto);
    }

    [HttpPost("tasks/{id:guid}/attachments")]
    public async Task<ActionResult<AttachmentDto>> UploadAttachment(Guid id, IFormFile formFile, CancellationToken ct)
    {
        const long maxSize = 10 * 1024 * 1024; // 10 MB
        if (formFile.Length > maxSize) return BadRequest("File too large.");
        var allowed = new[] { ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".doc", ".docx", ".txt" };
        var ext = Path.GetExtension(formFile.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !allowed.Contains(ext)) return BadRequest("File type not allowed.");

        var task = await _db.Tasks.Include(t => t.Column).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task == null) return NotFound();
        if (!await _auth.CanEditTasksAsync(task.Column.BoardId, UserId, ct))
            return Forbid();

        var fileName = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine("uploads", task.Column.BoardId.ToString(), fileName);
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await using (var stream = System.IO.File.Create(path))
            await formFile.CopyToAsync(stream, ct);

        var attachment = new Attachment
        {
            Id = Guid.NewGuid(),
            TaskId = id,
            FileName = formFile.FileName,
            FileUrl = $"/uploads/{task.Column.BoardId}/{fileName}",
            FileSize = formFile.Length,
            UploadedById = UserId,
            UploadedAt = DateTime.UtcNow
        };
        _db.Attachments.Add(attachment);
        await _db.SaveChangesAsync(ct);

        return Ok(new AttachmentDto
        {
            Id = attachment.Id,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            FileUrl = attachment.FileUrl,
            FileSize = attachment.FileSize,
            UploadedById = attachment.UploadedById,
            UploadedAt = attachment.UploadedAt
        });
    }
}
