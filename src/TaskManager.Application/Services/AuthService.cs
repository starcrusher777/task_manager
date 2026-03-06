using TaskManager.Application.DTOs;
using TaskManager.Application.DTOs.Auth;
using TaskManager.Application.Interfaces;

namespace TaskManager.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserStore _userStore;
    private readonly IJwtTokenGenerator _jwtGenerator;

    public AuthService(IUserStore userStore, IJwtTokenGenerator jwtGenerator)
    {
        _userStore = userStore;
        _jwtGenerator = jwtGenerator;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _userStore.FindByEmailAsync(request.Email, ct);
        if (user == null)
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!await _userStore.ValidatePasswordAsync(request.Email, request.Password, ct))
            throw new UnauthorizedAccessException("Invalid email or password.");

        var token = _jwtGenerator.GenerateToken(user.Id, user.Email, user.DisplayName, user.Roles);
        var duration = _jwtGenerator.GetDurationMinutes();

        return new AuthResponse
        {
            Token = token,
            UserId = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            ExpiresAt = DateTime.UtcNow.AddMinutes(duration)
        };
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var (success, userId, errors) = await _userStore.CreateUserAsync(request.Email, request.Password, request.DisplayName, ct);
        if (!success || userId == null)
            throw new InvalidOperationException(errors.Count > 0 ? string.Join(" ", errors) : "Registration failed.");

        var user = await _userStore.FindByIdAsync(userId, ct);
        if (user == null)
            throw new InvalidOperationException("User created but could not be retrieved.");

        var token = _jwtGenerator.GenerateToken(user.Id, user.Email, user.DisplayName, user.Roles);
        var duration = _jwtGenerator.GetDurationMinutes();

        return new AuthResponse
        {
            Token = token,
            UserId = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            ExpiresAt = DateTime.UtcNow.AddMinutes(duration)
        };
    }
}
