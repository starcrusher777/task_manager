using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.DTOs;
using TaskManager.Application.Services;

namespace TaskManager.WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ColumnsController : ControllerBase
{
    private readonly IColumnService _columnService;

    public ColumnsController(IColumnService columnService)
    {
        _columnService = columnService;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet("boards/{boardId:guid}/columns")]
    public async Task<ActionResult<IReadOnlyList<ColumnDto>>> GetByBoard(Guid boardId, CancellationToken ct)
    {
        var columns = await _columnService.GetByBoardIdAsync(boardId, UserId, ct);
        return Ok(columns);
    }

    [HttpPost("boards/{boardId:guid}/columns")]
    public async Task<ActionResult<ColumnDto>> Create(Guid boardId, [FromBody] CreateColumnRequest request, CancellationToken ct)
    {
        var column = await _columnService.CreateAsync(boardId, request, UserId, ct);
        if (column == null) return Forbid();
        return CreatedAtAction(nameof(GetByBoard), new { boardId }, column);
    }

    [HttpPut("columns/{id:guid}")]
    public async Task<ActionResult<ColumnDto>> Update(Guid id, [FromBody] UpdateColumnRequest request, CancellationToken ct)
    {
        var column = await _columnService.UpdateAsync(id, request, UserId, ct);
        if (column == null) return Forbid();
        return Ok(column);
    }

    [HttpDelete("columns/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _columnService.DeleteAsync(id, UserId, ct);
        if (!deleted) return Forbid();
        return NoContent();
    }

    [HttpPatch("columns/reorder")]
    public async Task<IActionResult> Reorder([FromBody] ReorderColumnsRequest request, CancellationToken ct)
    {
        await _columnService.ReorderAsync(request, UserId, ct);
        return Ok();
    }
}
