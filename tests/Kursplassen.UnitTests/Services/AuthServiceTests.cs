using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Exceptions;
using Kursplassen.Core.Interfaces;
using Kursplassen.Core.Services;
using Moq;

namespace Kursplassen.UnitTests.Services;

public class AuthServiceTests
{
    // Mocks for the three collaborators AuthService depends on
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IJwtTokenService> _jwtTokenService = new();
    private readonly Mock<IPassHashService> _passHashService = new();

    // System under test
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_userRepository.Object, _jwtTokenService.Object, _passHashService.Object);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsConflictAndDoesNotPersist()
    {
        // Arrange: repository reports the email is already taken
        const string email = "existing@example.com";
        _userRepository
            .Setup(r => r.GetByEmailAsync(email))
            .ReturnsAsync(new User { Id = Guid.NewGuid(), Email = email });

        // Act
        var act = () => _sut.RegisterAsync(email, "Existing User", "Password1!");

        // Assert: conflict thrown and nothing written
        await Assert.ThrowsAsync<ConflictException>(act);
        _userRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenValid_CreatesParticipantWithHashedPassword()
    {
        // Arrange: email is free, hashing returns a known value
        const string email = "new@example.com";
        const string displayName = "New User";
        const string password = "Password1!";
        _userRepository
            .Setup(r => r.GetByEmailAsync(email))
            .ReturnsAsync((User?)null);
        _passHashService
            .Setup(p => p.Hash(password))
            .Returns("hashed-password");
        _userRepository
            .Setup(r => r.AddAsync(It.IsAny<User>()))
            .ReturnsAsync((User user) => user);

        // Act
        var result = await _sut.RegisterAsync(email, displayName, password);

        // Assert: default role applied and only the hash is stored
        Assert.Equal(email, result.Email);
        Assert.Equal(displayName, result.DisplayName);
        Assert.Equal(UserRole.Participant, result.Role);
        Assert.Equal("hashed-password", result.PasswordHash);
        Assert.NotEqual(password, result.PasswordHash);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAccessAndRefreshTokens()
    {
        // Arrange: user exists and password verifies
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            DisplayName = "User",
            PasswordHash = "hashed-password",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        };

        _userRepository
            .Setup(r => r.GetByEmailAsync(user.Email))
            .ReturnsAsync(user);
        _passHashService
            .Setup(p => p.Verify("Password1!", user.PasswordHash))
            .Returns(true);
        _jwtTokenService
            .Setup(j => j.GenerateAccessTokenAsync(user))
            .ReturnsAsync("access-token");
        _jwtTokenService
            .Setup(j => j.GenerateRefreshTokenAsync(user))
            .ReturnsAsync("refresh-token");

        // Act
        var login = await _sut.LoginAsync(user.Email, "Password1!");

        // Assert: both tokens and user info are returned
        Assert.Equal("access-token", login.Token);
        Assert.Equal("refresh-token", login.RefreshToken);
        Assert.Equal(user.Id, login.UserId);
        Assert.Equal("User", login.DisplayName);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidCredentials_ThrowsUnauthorized()
    {
        // Arrange: user exists but password verification fails
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            PasswordHash = "hashed-password",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        };

        _userRepository
            .Setup(r => r.GetByEmailAsync(user.Email))
            .ReturnsAsync(user);
        _passHashService
            .Setup(p => p.Verify(It.IsAny<string>(), user.PasswordHash))
            .Returns(false);

        // Act
        var act = () => _sut.LoginAsync(user.Email, "WrongPassword1!");

        // Assert
        await Assert.ThrowsAsync<UnauthorizedException>(act);
    }
}