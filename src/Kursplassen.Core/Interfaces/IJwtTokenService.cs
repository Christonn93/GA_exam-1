using Kursplassen.Core.Entities;

namespace Kursplassen.Core.Interfaces;

public interface IJwtTokenService
{
    // Build a signed access JWT for the given user (claims, expiry, signing key)
    Task<string> GenerateAccessTokenAsync(User user);

    // Build a signed refresh JWT for the given user (longer lived, tokenType claim)
    Task<string> GenerateRefreshTokenAsync(User user);

    // Validate a refresh JWT and return the subject user id (throws UnauthorizedException when invalid)
    Task<Guid> ValidateRefreshTokenAsync(string refreshToken);
}
