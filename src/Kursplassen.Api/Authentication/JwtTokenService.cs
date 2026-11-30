using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using Kursplassen.Core.Entities;
using Kursplassen.Core.Exceptions;
using Kursplassen.Core.Interfaces;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Kursplassen.Api.Authentication;

public class JwtTokenService : IJwtTokenService
{
    // Claim value used to distinguish token kinds
    private const string AccessTokenType = "access";
    private const string RefreshTokenType = "refresh";
    private const string TokenTypeClaimName = "tokenType";

    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    // Short-lived token used on every API call
    public Task<string> GenerateAccessTokenAsync(User user)
    {
        return CreateTokenAsync(user, AccessTokenType, _options.TokenExpiryMinutes);
    }

    // Longer-lived token used only to obtain a new access token
    public Task<string> GenerateRefreshTokenAsync(User user)
    {
        return CreateTokenAsync(user, RefreshTokenType, _options.RefreshTokenExpiryMinutes);
    }

    public Task<Guid> ValidateRefreshTokenAsync(string refreshToken)
    {
        // Validate the refresh token directly against the same signing key,
        // issuer and audience used to issue it (no HttpContext dependency).
        var handler = new JwtSecurityTokenHandler();

        ClaimsPrincipal principal;
        try
        {
            principal = handler.ValidateToken(refreshToken, BuildValidationParameters(), out _);
        }
        catch (SecurityTokenException)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }
        catch (ArgumentException)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        // Only refresh tokens (not access tokens) may be exchanged here.
        var tokenType = principal.FindFirst(TokenTypeClaimName)?.Value;
        if (tokenType != RefreshTokenType)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        // Recover the subject user id from the validated claims.
        var userIdClaim =
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("nameid")?.Value
            ?? principal.FindFirst("sub")?.Value;

        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        return Task.FromResult(userId);
    }

    private TokenValidationParameters BuildValidationParameters()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _options.ValidIssuer,

            ValidateAudience = true,
            ValidAudience = _options.ValidAudience,

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_options.SecretKey)),

            // Match the claim types the token was written with so that
            // FindFirst(ClaimTypes.NameIdentifier) and FindFirst("tokenType")
            // resolve exactly as stored.
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };
    }

    private Task<string> CreateTokenAsync(User user, string tokenType, int expiryMinutes)
    {
        // Build the symmetric signing key from the configured secret
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

        // Sign with HMAC-SHA256 (must match the validation config)
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Standard claims plus a "tokenType" discriminator (access vs refresh)
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(TokenTypeClaimName, tokenType)
        };

        var token = new JwtSecurityToken(
            issuer: _options.ValidIssuer,
            audience: _options.ValidAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        // Serialize to the compact JWT string sent to the client
        var tokenHandler = new JwtSecurityTokenHandler();
        return Task.FromResult(tokenHandler.WriteToken(token));
    }
}
