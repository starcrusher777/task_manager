using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Application.Services;

namespace TaskManager.WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly IFileStorage _fileStorage;

    public TasksController(ITaskService taskService, IFileStorage fileStorage)
    {
        _taskService = taskService;
        _fileStorage = fileStorage;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet("columns/{columnId:guid}/tasks")]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> GetByColumn(Guid columnId, CancellationToken ct)
    {
        var tasks = await _taskService.GetByColumnIdAsync(columnId, UserId, ct);
        return Ok(tasks);
    }

    [HttpGet("tasks/{id:guid}")]
    public async Task<ActionResult<TaskDto>> GetById(Guid id, CancellationToken ct)
    {
        var task = await _taskService.GetByIdAsync(id, UserId, ct);
        if (task == null) return NotFound();
        return Ok(task);
    }

    [HttpPost("columns/{columnId:guid}/tasks")]
    public async Task<ActionResult<TaskDto>> Create(Guid columnId, [FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        var task = await _taskService.CreateAsync(columnId, request, UserId, ct);
        if (task == null) return Forbid();
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpPut("tasks/{id:guid}")]
    public async Task<ActionResult<TaskDto>> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await _taskService.UpdateAsync(id, request, UserId, ct);
        if (task == null) return Forbid();
        return Ok(task);
    }

    [HttpDelete("tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _taskService.DeleteAsync(id, UserId, ct);
        if (!deleted) return Forbid();
        return NoContent();
    }

    [HttpPatch("tasks/{id:guid}/move")]
    public async Task<ActionResult<TaskDto>> Move(Guid id, [FromBody] MoveTaskRequest request, CancellationToken ct)
    {
        var task = await _taskService.MoveAsync(id, request, UserId, ct);
        if (task == null) return Forbid();
        return Ok(task);
    }

    [HttpPost("tasks/{id:guid}/comments")]
    public async Task<ActionResult<CommentDto>> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken ct)
    {
        var comment = await _taskService.AddCommentAsync(id, request, UserId, ct);
        if (comment == null) return Forbid();
        return Ok(comment);
    }

    [HttpPost("tasks/{id:guid}/attachments")]
    public async Task<ActionResult<AttachmentDto>> UploadAttachment(Guid id, IFormFile formFile, CancellationToken ct)
    {
        const long maxSize = 10 * 1024 * 1024;
        if (formFile.Length > maxSize) return BadRequest("File too large.");
        var allowed = new[] { ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".doc", ".docx", ".txt" };
        var ext = Path.GetExtension(formFile.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !allowed.Contains(ext)) return BadRequest("File type not allowed.");

        var task = await _taskService.GetByIdAsync(id, UserId, ct);
        if (task == null) return NotFound();
        if (!task.BoardId.HasValue) return BadRequest("Task has no board.");

        await using var stream = formFile.OpenReadStream();
        var fileUrl = await _fileStorage.SaveAsync(stream, task.BoardId.Value, formFile.FileName, formFile.Length, ct);
        var attachment = await _taskService.AddAttachmentAsync(id, formFile.FileName, fileUrl, formFile.Length, UserId, ct);
        if (attachment == null) return Forbid();
        return Ok(attachment);
    }
}
