namespace Kursplassen.Core.DTOs.Auth;

public class RefreshTokenRequest
{
    // Opaque or signed refresh token issued alongside the access token at login
    public string RefreshToken { get; set; } = default!;
}
