using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Interfaces;
using Kursplassen.Core.Services;
using Moq;

namespace Kursplassen.UnitTests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IRegistrationRepository> _registrationRepository = new();

    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(_userRepository.Object, _registrationRepository.Object);
    }

    [Fact]
    public async Task GetByIdAsync_SplitsRegistrationsIntoActiveAndInactiveCourses()
    {
        // Arrange: one running course, plus three inactive variants.
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            DisplayName = "Chris",
            Email = "chris@example.com",
            PasswordHash = "hash",
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        };

        _userRepository
            .Setup(repository => repository.GetByIdAsync(userId))
            .ReturnsAsync(user);

        var runningCourse = CreateCourse("Running", DateTime.UtcNow.AddDays(1));
        var endedCourse = CreateCourse("Ended", DateTime.UtcNow.AddDays(-1));
        var cancelledCourse = CreateCourse("Cancelled", DateTime.UtcNow.AddDays(1), CourseStatus.Cancelled);
        var futureCourse = CreateCourse("Future", DateTime.UtcNow.AddDays(1));

        _registrationRepository
            .Setup(repository => repository.GetByParticipantWithCourseAsync(userId))
            .ReturnsAsync(new List<Registration>
            {
                CreateRegistration(runningCourse, RegistrationStatus.Active),
                CreateRegistration(endedCourse, RegistrationStatus.Active),
                CreateRegistration(futureCourse, RegistrationStatus.Cancelled),
                CreateRegistration(cancelledCourse, RegistrationStatus.Active)
            });

        // Act
        var result = await _sut.GetByIdAsync(userId);

        // Assert: only the running, still-active registration is active.
        Assert.Equal(user.Id, result.Id);
        Assert.Equal("Running", Assert.Single(result.ActiveCourses).Title);
        Assert.Equal(
            new[] { "Cancelled", "Ended", "Future" },
            result.InactiveCourses.Select(course => course.Title).OrderBy(title => title));
    }

    private static Course CreateCourse(
        string title,
        DateTime endsAtUtc,
        CourseStatus status = CourseStatus.Published) => new()
    {
        Id = Guid.NewGuid(),
        OwnerUserId = Guid.NewGuid(),
        Title = title,
        Description = $"{title} description",
        StartsAtUtc = endsAtUtc.AddDays(-1),
        EndsAtUtc = endsAtUtc,
        Location = "Online",
        Capacity = 10,
        Status = status,
        CreatedAtUtc = DateTime.UtcNow,
        UpdatedAtUtc = DateTime.UtcNow
    };

    private static Registration CreateRegistration(Course course, RegistrationStatus status) => new()
    {
        Id = Guid.NewGuid(),
        CourseId = course.Id,
        Course = course,
        ParticipantUserId = Guid.NewGuid(),
        Status = status,
        RegisteredAtUtc = DateTime.UtcNow.AddDays(-2),
        CancelledAtUtc = status == RegistrationStatus.Cancelled ? DateTime.UtcNow.AddDays(-1) : null,
        ActiveParticipantUserId = status == RegistrationStatus.Active ? Guid.NewGuid() : null
    };
}
