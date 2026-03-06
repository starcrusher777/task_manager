namespace TaskManager.Application.Services;

public interface IAuthService
{
    Task<DTOs.Auth.AuthResponse> LoginAsync(DTOs.Auth.LoginRequest request, CancellationToken ct = default);
    Task<DTOs.Auth.AuthResponse> RegisterAsync(DTOs.Auth.RegisterRequest request, CancellationToken ct = default);
}
