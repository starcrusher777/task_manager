namespace TaskManager.Application.Interfaces;

/// <summary>
/// Abstraction for identity user operations. Implemented in Infrastructure with ASP.NET Identity.
/// </summary>
public interface IUserStore
{
    Task<AuthUserInfo?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<AuthUserInfo?> FindByIdAsync(string userId, CancellationToken ct = default);
    Task<(bool Success, string? UserId, IReadOnlyList<string> Errors)> CreateUserAsync(string email, string password, string? displayName, CancellationToken ct = default);
    Task<bool> ValidatePasswordAsync(string email, string password, CancellationToken ct = default);
}

public class AuthUserInfo
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}
