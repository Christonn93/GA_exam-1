using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kursplassen.Core.DTOs.Courses;
using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Interfaces;
using Kursplassen.Infrastructure.Data;
using Kursplassen.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Kursplassen.IntegrationTests.Endpoints;

public class CourseEndpointTests : IClassFixture<KursplassenWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly KursplassenWebApplicationFactory _factory;

    public CourseEndpointTests(KursplassenWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // Insert a user with the given role into the in-memory DB and return a valid access token.
    private async Task<string> TokenAsync(UserRole role)
    {
        var userId = Guid.NewGuid();
        var displayName = $"Test {role}";
        var email = $"{userId}@example.com";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();
        db.Users.Add(new User
        {
            Id = userId,
            DisplayName = displayName,
            Email = email,
            PasswordHash = "test-hash",
            Role = role,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var token = await jwt.GenerateAccessTokenAsync(new User
        {
            Id = userId,
            DisplayName = displayName,
            Email = email,
            Role = role
        });

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return token;
    }

    private Task<string> InstructorTokenAsync() => TokenAsync(UserRole.Instructor);

    private Task<string> ParticipantTokenAsync() => TokenAsync(UserRole.Participant);

    private static CreateCourseRequest NewCourseRequest(string title) => new()
    {
        Title = title,
        Description = "Integration test course",
        StartsAtUtc = DateTime.UtcNow.AddDays(1),
        EndsAtUtc = DateTime.UtcNow.AddDays(1).AddHours(3),
        Location = "Nettbasert",
        Capacity = 10
    };

    [Fact]
    public async Task GetMine_AsInstructor_ReturnsOwnDraftCourse()
    {
        // Arrange
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Mine draft"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        // Act
        var response = await _client.GetAsync("/api/courses/mine");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var mine = await response.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(mine);
        Assert.Contains(mine, c => c.Title == "Mine draft");
    }

    [Fact]
    public async Task Patch_WithPartialBody_UpdatesOnlyProvidedField()
    {
        // Arrange
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Patch target"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Act: change only the title
        var response = await _client.PatchAsJsonAsync(
            $"/api/courses/{created.Id}", new { title = "Renamed via PATCH" });

        // Assert: title changed, other fields untouched, still Draft
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Renamed via PATCH", updated.Title);
        Assert.Equal(created.Capacity, updated.Capacity);
        Assert.Equal(created.Location, updated.Location);
        Assert.Equal("Draft", updated.Status);
    }

    [Fact]
    public async Task Patch_StatusToPublished_MakesCourseAppearInPublicList()
    {
        // Arrange
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Publish me"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Act: publish via partial update
        var response = await _client.PatchAsJsonAsync(
            $"/api/courses/{created.Id}", new { status = 1 });

        // Assert: status is Published and the course is now in the public list
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Published", updated.Status);

        var publicList = await _client.GetFromJsonAsync<List<CourseResponse>>("/api/courses");
        Assert.NotNull(publicList);
        Assert.Contains(publicList, c => c.Id == created.Id);
    }

    [Fact]
    public async Task Patch_SettingEndBeforeStart_Returns400()
    {
        // Arrange
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Bad dates"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Act: move the start time to after the existing end time
        var response = await _client.PatchAsJsonAsync(
            $"/api/courses/{created.Id}", new { startsAtUtc = created.EndsAtUtc.AddHours(1) });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithCapacityBelowOne_ReturnsBadRequest()
    {
        // Arrange
        await InstructorTokenAsync();
        var request = NewCourseRequest("Zero seats");
        request.Capacity = 0;

        // Act
        var response = await _client.PostAsJsonAsync("/api/courses", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithCapacityBelowOne_ReturnsBadRequest()
    {
        // Arrange: an existing course owned by this instructor.
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Update capacity"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        var update = new UpdateCourseRequest
        {
            Title = created.Title,
            Description = created.Description,
            StartsAtUtc = created.StartsAtUtc,
            EndsAtUtc = created.EndsAtUtc,
            Location = created.Location,
            Capacity = 0,
            Status = CourseStatus.Draft
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/courses/{created.Id}", update);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_WithCapacityBelowOne_ReturnsBadRequest()
    {
        // Arrange: an existing course owned by this instructor.
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Patch capacity"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Act
        var response = await _client.PatchAsJsonAsync(
            $"/api/courses/{created.Id}", new { capacity = 0 });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_AnotherInstructorsCourse_ReturnsForbidden()
    {
        // Arrange: the owner creates a course.
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Owned course"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Act: a different instructor tries to update the same course.
        await InstructorTokenAsync();
        var update = new UpdateCourseRequest
        {
            Title = "Hijacked title",
            Description = created.Description,
            StartsAtUtc = created.StartsAtUtc,
            EndsAtUtc = created.EndsAtUtc,
            Location = created.Location,
            Capacity = created.Capacity,
            Status = CourseStatus.Draft
        };
        var response = await _client.PutAsJsonAsync($"/api/courses/{created.Id}", update);

        // Assert: ownership is enforced before any change is persisted.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Update_AsParticipant_ReturnsForbidden()
    {
        // Arrange: an instructor creates a course the participant does not own.
        await InstructorTokenAsync();
        var create = await _client.PostAsJsonAsync("/api/courses", NewCourseRequest("Instructor owned"));
        var created = await create.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        var update = new UpdateCourseRequest
        {
            Title = "Participant edit",
            Description = created.Description,
            StartsAtUtc = created.StartsAtUtc,
            EndsAtUtc = created.EndsAtUtc,
            Location = created.Location,
            Capacity = created.Capacity,
            Status = CourseStatus.Draft
        };

        // Act: a participant tries to update another user's course.
        await ParticipantTokenAsync();
        var response = await _client.PutAsJsonAsync($"/api/courses/{created.Id}", update);

        // Assert: the role requirement rejects the request before ownership is checked.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
