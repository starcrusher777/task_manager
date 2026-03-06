using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.DTOs;
using TaskManager.Application.Services;

namespace TaskManager.WebApi.Controllers;

[ApiController]
[Route("api/boards")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class BoardsController : ControllerBase
{
    private readonly IBoardService _boardService;

    public BoardsController(IBoardService boardService)
    {
        _boardService = boardService;
    }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BoardListDto>>> GetAll(CancellationToken ct)
    {
        var boards = await _boardService.GetAllForUserAsync(UserId, ct);
        return Ok(boards);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BoardDto>> GetById(Guid id, CancellationToken ct)
    {
        var board = await _boardService.GetByIdAsync(id, UserId, ct);
        if (board == null) return Forbid();
        return Ok(board);
    }

    [HttpPost]
    public async Task<ActionResult<BoardDto>> Create([FromBody] CreateBoardRequest request, CancellationToken ct)
    {
        var board = await _boardService.CreateAsync(request, UserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = board.Id }, board);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BoardDto>> Update(Guid id, [FromBody] UpdateBoardRequest request, CancellationToken ct)
    {
        var board = await _boardService.UpdateAsync(id, request, UserId, ct);
        if (board == null) return Forbid();
        return Ok(board);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _boardService.DeleteAsync(id, UserId, ct);
        if (!deleted) return Forbid();
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    public async Task<ActionResult<BoardMemberDto>> AddMember(Guid id, [FromBody] AddBoardMemberRequest request, CancellationToken ct)
    {
        var member = await _boardService.AddMemberAsync(id, request, UserId, ct);
        if (member == null) return Forbid();
        return Ok(member);
    }

    [HttpDelete("{id:guid}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, string userId, CancellationToken ct)
    {
        var removed = await _boardService.RemoveMemberAsync(id, userId, UserId, ct);
        if (!removed) return Forbid();
        return NoContent();
    }

    [HttpPut("{id:guid}/members/{userId}/role")]
    public async Task<ActionResult<BoardMemberDto>> UpdateMemberRole(Guid id, string userId, [FromBody] UpdateMemberRoleRequest request, CancellationToken ct)
    {
        var member = await _boardService.UpdateMemberRoleAsync(id, userId, request, UserId, ct);
        if (member == null) return Forbid();
        return Ok(member);
    }
}
