using Kursplassen.Core.DTOs.Auth;
using Kursplassen.Core.Interfaces;
using Kursplassen.Api.Validation;

namespace Kursplassen.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(
        this IEndpointRouteBuilder app)
    {
        // Group all auth routes under /api/auth
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth")
            .AddEndpointFilter<ValidationFilter>();

        // POST /api/auth/register - public registration, server assigns Participant role
        group.MapPost("/register", async (RegisterRequest request, IAuthService authService) =>
        {
            var user = await authService.RegisterAsync(
                request.Email, request.DisplayName, request.Password);

            return Results.Created(
                $"/api/auth/register/{user.Id}",
                new { user.Id, user.DisplayName, Role = user.Role.ToString() });
        });

        // POST /api/auth/login - validates credentials and returns a JWT
        group.MapPost("/login", async (LoginRequest request, IAuthService authService) =>
        {
            var response = await authService.LoginAsync(request.Email, request.Password);
            return Results.Ok(response);
        });
        
        // POST /api/auth/token/refresh - exchanges a valid refresh token for a new access token
        group.MapPost("/token/refresh", async (RefreshTokenRequest request, IAuthService authService) =>
        {
            var response = await authService.RefreshAsync(request.RefreshToken);
            return Results.Ok(response);
        });

        return app;
    }
}
