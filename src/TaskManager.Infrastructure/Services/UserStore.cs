using Microsoft.AspNetCore.Identity;
using TaskManager.Application.Interfaces;
using TaskManager.Infrastructure.Identity;

namespace TaskManager.Infrastructure.Services;

public class UserStore : IUserStore
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserStore(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<AuthUserInfo?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return null;
        var roles = await _userManager.GetRolesAsync(user);
        return new AuthUserInfo
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            Roles = roles.ToList()
        };
    }

    public async Task<AuthUserInfo?> FindByIdAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return null;
        var roles = await _userManager.GetRolesAsync(user);
        return new AuthUserInfo
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            Roles = roles.ToList()
        };
    }

    public async Task<(bool Success, string? UserId, IReadOnlyList<string> Errors)> CreateUserAsync(string email, string password, string? displayName, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CreatedAt = DateTime.UtcNow
        };
        var result = await _userManager.CreateAsync(user, password);
        IReadOnlyList<string> errors = result.Succeeded
            ? (IReadOnlyList<string>)Array.Empty<string>()
            : result.Errors.Select(e => e.Description).ToList().AsReadOnly();
        return result.Succeeded ? (true, user.Id, errors) : (false, null, errors);
    }

    public async Task<bool> ValidatePasswordAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return false;
        return await _userManager.CheckPasswordAsync(user, password);
    }
}
