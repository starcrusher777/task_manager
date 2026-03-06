using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Task_Manager.DTOs;
using Task_Manager.Services;

namespace Task_Manager.Hubs;

[Authorize]
public class TaskHub : Hub
{
    private readonly BoardAuthorizationService _auth;

    public TaskHub(BoardAuthorizationService auth)
    {
        _auth = auth;
    }

    public async Task JoinBoard(string boardId)
    {
        if (!Guid.TryParse(boardId, out var id))
        {
            await Clients.Caller.SendAsync("Error", "Invalid board id");
            return;
        }
        var userId = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            await Clients.Caller.SendAsync("Error", "Unauthorized");
            return;
        }
        var canView = await _auth.CanViewAsync(id, userId);
        if (!canView)
        {
            await Clients.Caller.SendAsync("Error", "Access denied");
            return;
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, boardId);
        await Clients.OthersInGroup(boardId).SendAsync("MemberJoined", userId);
    }

    public async Task LeaveBoard(string boardId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, boardId);
        var userId = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
            await Clients.OthersInGroup(boardId).SendAsync("MemberLeft", userId);
    }

    public async Task UserTyping(string boardId, string taskId)
    {
        var userId = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var displayName = Context.User?.FindFirst("displayName")?.Value;
        await Clients.OthersInGroup(boardId).SendAsync("UserTyping", taskId, userId, displayName);
    }

    // Server invokes: TaskCreated, TaskUpdated, TaskDeleted, TaskMoved, ColumnUpdated from controllers
}
