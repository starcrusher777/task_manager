namespace TaskManager.Application.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(string userId, string email, string? displayName, IList<string> roles);
    int GetDurationMinutes();
}
