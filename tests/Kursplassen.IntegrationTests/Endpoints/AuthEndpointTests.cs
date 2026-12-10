using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kursplassen.Core.DTOs.Auth;
using Xunit;
using Kursplassen.IntegrationTests.Fixtures;

namespace Kursplassen.IntegrationTests.Endpoints;

public class AuthEndpointTests : IClassFixture<KursplassenWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointTests(KursplassenWebApplicationFactory factory)
    {
        // In-memory host spun up per test class
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidRequest_Returns201Created()
    {
        // Arrange: unique email avoids collisions with other tests
        var email = $"{Guid.NewGuid()}@example.com";
        var request = new RegisterRequest
        {
            Email = email,
            Password = "Password1!",
            DisplayName = "Integration User"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Participant", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409Conflict()
    {
        // Arrange
        var email = $"{Guid.NewGuid()}@example.com";
        var request = new RegisterRequest
        {
            Email = email,
            Password = "Password1!",
            DisplayName = "Integration User"
        };

        // Act: register twice with the same payload
        var first = await _client.PostAsJsonAsync("/api/auth/register", request);
        var second = await _client.PostAsJsonAsync("/api/auth/register", request);

        // Assert: first succeeds, second conflicts
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_AfterRegister_Returns200WithToken()
    {
        // Arrange: register first so credentials exist
        var email = $"{Guid.NewGuid()}@example.com";
        var register = new RegisterRequest
        {
            Email = email,
            Password = "Password1!",
            DisplayName = "Integration User"
        };
        await _client.PostAsJsonAsync("/api/auth/register", register);

        var login = new LoginRequest
        {
            Email = email,
            Password = "Password1!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", login);

        // Assert: 200 with both token fields populated
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(body);
        Assert.NotNull(body["token"]);
        Assert.NotNull(body["refreshToken"]);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_Returns401Unauthorized()
    {
        // Arrange: user that was never registered
        var login = new LoginRequest
        {
            Email = "unknown-user@example.com",
            Password = "WrongPassword1!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", login);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}