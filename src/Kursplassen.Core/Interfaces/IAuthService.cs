using Kursplassen.Core.DTOs.Auth;
using Kursplassen.Core.Entities;
using Kursplassen.Core.Interfaces;

namespace Kursplassen.Core.Interfaces;

public interface IAuthService
{
    // Create a new user after validation and password hashing;
    // throws ConflictException when the email is already taken
    Task<User> RegisterAsync(string email, string displayName, string password);

    // Validate credentials and return access + refresh tokens;
    // throws UnauthorizedException on invalid email/password
    Task<LoginResponse> LoginAsync(string email, string password);

    // Exchange a valid refresh token for a new access token (and rotated refresh token);
    // throws UnauthorizedException when the refresh token is invalid or expired
    Task<LoginResponse> RefreshAsync(string refreshToken);
}