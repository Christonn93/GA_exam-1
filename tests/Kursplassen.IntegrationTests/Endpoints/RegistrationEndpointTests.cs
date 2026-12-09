using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Kursplassen.Core.DTOs.Registrations;
using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Interfaces;
using Kursplassen.Infrastructure.Data;
using Kursplassen.IntegrationTests.Fixtures;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kursplassen.IntegrationTests.Endpoints;

public class RegistrationEndpointTests : IClassFixture<KursplassenWebApplicationFactory>
{
    private readonly KursplassenWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RegistrationEndpointTests(KursplassenWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ConcurrentRegistrations_ForLastSpot_DoNotOversell()
    {
        // Arrange: one published course with a single seat and two participants.
        var courseId = await CreateCourseAsync(capacity: 1);
        var firstToken = await CreateParticipantTokenAsync();
        var secondToken = await CreateParticipantTokenAsync();

        // Act: both participants try to take the last seat at the same time.
        var responses = await Task.WhenAll(
            RegisterAsync(courseId, firstToken),
            RegisterAsync(courseId, secondToken));

        // Assert: exactly one succeeds and exactly one is rejected as a conflict.
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await CountActiveRegistrationsAsync(courseId));
    }

    [Fact]
    public async Task ConcurrentRegistrations_BySameParticipant_CreateOnlyOneActiveRegistration()
    {
        // Arrange: ample capacity, but the same participant sends two requests.
        var courseId = await CreateCourseAsync(capacity: 10);
        var token = await CreateParticipantTokenAsync();

        // Act
        var responses = await Task.WhenAll(
            RegisterAsync(courseId, token),
            RegisterAsync(courseId, token));

        // Assert: the duplicate active registration is rejected at the API boundary.
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await CountActiveRegistrationsAsync(courseId));
    }

    [Fact]
    public async Task Register_ForFullCourse_ReturnsConflict()
    {
        // Arrange: course with no free seats and a participant who is not registered.
        var courseId = await CreateCourseAsync(capacity: 1);
        await CreateActiveRegistrationAsync(courseId);
        var token = await CreateParticipantTokenAsync();

        // Act
        var response = await RegisterAsync(courseId, token);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_ForDraftCourse_ReturnsConflict()
    {
        // Arrange: the course exists but is not published.
        var courseId = await CreateCourseAsync(capacity: 10, status: CourseStatus.Draft);
        var token = await CreateParticipantTokenAsync();

        // Act
        var response = await RegisterAsync(courseId, token);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_ForStartedCourse_ReturnsConflict()
    {
        // Arrange: the course is published but its start time is in the past.
        var courseId = await CreateCourseAsync(
            capacity: 10,
            startsAtUtc: DateTime.UtcNow.AddHours(-1));
        var token = await CreateParticipantTokenAsync();

        // Act
        var response = await RegisterAsync(courseId, token);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_OwnRegistration_FreesSpotAndAllowsReRegistration()
    {
        // Arrange: a one-seat course and a participant holding the seat.
        var courseId = await CreateCourseAsync(capacity: 1);
        var token = await CreateParticipantTokenAsync();

        var register = await RegisterAsync(courseId, token);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var registration = await register.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.NotNull(registration);
        Assert.Equal(1, await CountActiveRegistrationsAsync(courseId));

        // Act: cancel the registration.
        var cancel = await CancelAsync(registration.Id, token);

        // Assert: the seat is free and can be taken again.
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal(0, await CountActiveRegistrationsAsync(courseId));

        var reRegister = await RegisterAsync(courseId, token);
        Assert.Equal(HttpStatusCode.Created, reRegister.StatusCode);
        Assert.Equal(1, await CountActiveRegistrationsAsync(courseId));
    }

    [Fact]
    public async Task Cancel_AnotherParticipantsRegistration_ReturnsForbidden()
    {
        // Arrange: one participant owns a registration, another tries to cancel it.
        var courseId = await CreateCourseAsync(capacity: 10);
        var ownerToken = await CreateParticipantTokenAsync();
        var otherToken = await CreateParticipantTokenAsync();

        var register = await RegisterAsync(courseId, ownerToken);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var registration = await register.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.NotNull(registration);

        // Act
        var cancel = await CancelAsync(registration.Id, otherToken);

        // Assert: the registration is still active.
        Assert.Equal(HttpStatusCode.Forbidden, cancel.StatusCode);
        Assert.Equal(1, await CountActiveRegistrationsAsync(courseId));
    }

    private async Task<HttpResponseMessage> RegisterAsync(Guid courseId, string token)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/courses/{courseId}/registrations");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> CancelAsync(Guid registrationId, string token)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/registrations/{registrationId}");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await _client.SendAsync(request);
    }

    private async Task<int> CountActiveRegistrationsAsync(Guid courseId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();

        return await db.Registrations.CountAsync(registration =>
            registration.CourseId == courseId &&
            registration.Status == RegistrationStatus.Active);
    }

    private async Task<Guid> CreateCourseAsync(
        int capacity,
        CourseStatus status = CourseStatus.Published,
        DateTime? startsAtUtc = null)
    {
        var courseId = Guid.NewGuid();
        var instructorId = Guid.NewGuid();
        var start = startsAtUtc ?? DateTime.UtcNow.AddDays(1);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();

        db.Users.Add(new User
        {
            Id = instructorId,
            Email = $"{instructorId}@example.com",
            DisplayName = "Test Instructor",
            PasswordHash = "test-hash",
            Role = UserRole.Instructor,
            CreatedAtUtc = DateTime.UtcNow
        });

        db.Courses.Add(new Course
        {
            Id = courseId,
            OwnerUserId = instructorId,
            Title = "Concurrency test course",
            Description = "Integration test course",
            StartsAtUtc = start,
            EndsAtUtc = start.AddHours(3),
            Location = "Nettbasert",
            Capacity = capacity,
            Status = status,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return courseId;
    }

    private async Task CreateActiveRegistrationAsync(Guid courseId)
    {
        var participantId = Guid.NewGuid();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();

        db.Users.Add(new User
        {
            Id = participantId,
            Email = $"{participantId}@example.com",
            DisplayName = "Seat Holder",
            PasswordHash = "test-hash",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        });

        db.Registrations.Add(new Registration
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ParticipantUserId = participantId,
            Status = RegistrationStatus.Active,
            RegisteredAtUtc = DateTime.UtcNow,
            ActiveParticipantUserId = participantId
        });

        await db.SaveChangesAsync();
    }

    private async Task<string> CreateParticipantTokenAsync()
    {
        var participantId = Guid.NewGuid();
        var email = $"{participantId}@example.com";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();

        db.Users.Add(new User
        {
            Id = participantId,
            Email = email,
            DisplayName = "Test Participant",
            PasswordHash = "test-hash",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        return await jwt.GenerateAccessTokenAsync(new User
        {
            Id = participantId,
            Email = email,
            DisplayName = "Test Participant",
            Role = UserRole.Participant
        });
    }
}
