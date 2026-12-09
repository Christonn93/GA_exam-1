using Kursplassen.Core.DTOs.Users;
using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Exceptions;
using Kursplassen.Core.Interfaces;

namespace Kursplassen.Core.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRegistrationRepository _registrationRepository;

    public UserService(
        IUserRepository userRepository,
        IRegistrationRepository registrationRepository)
    {
        _userRepository = userRepository;
        _registrationRepository = registrationRepository;
    }

    public async Task<UserResponse> GetByIdAsync(Guid userId)
    {
        // Missing user -> 404 via NotFoundException
        var user = await _userRepository.GetByIdAsync(userId)
                   ?? throw new NotFoundException("User not found.");

        // Registrations come with their course loaded, so no extra lookups are needed
        var registrations = await _registrationRepository.GetByParticipantWithCourseAsync(userId);

        var activeCourses = new List<UserCourseResponse>();
        var inactiveCourses = new List<UserCourseResponse>();
        var now = DateTime.UtcNow;

        foreach (var registration in registrations)
        {
            var course = registration.Course;
            if (course is null)
            {
                // Defensive: an orphaned registration has nothing to show
                continue;
            }

            // Active = the registration is still valid and the course is running.
            // Everything else (cancelled, cancelled course, or already ended) is inactive.
            var isActive = registration.Status == RegistrationStatus.Active
                           && course.Status != CourseStatus.Cancelled
                           && course.EndsAtUtc > now;

            var response = MapToCourseResponse(registration, course);
            (isActive ? activeCourses : inactiveCourses).Add(response);
        }

        // Public profile only — no email or password hash is exposed
        return new UserResponse
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            Role = user.Role.ToString(),
            CreatedAtUtc = user.CreatedAtUtc,
            ActiveCourses = activeCourses,
            InactiveCourses = inactiveCourses
        };
    }

    // Shared projection from a registration + its course to the profile DTO
    private static UserCourseResponse MapToCourseResponse(Registration registration, Course course) => new()
    {
        RegistrationId = registration.Id,
        CourseId = course.Id,
        Title = course.Title,
        Description = course.Description,
        StartsAtUtc = course.StartsAtUtc,
        EndsAtUtc = course.EndsAtUtc,
        Location = course.Location,
        CourseStatus = course.Status.ToString(),
        RegistrationStatus = registration.Status.ToString(),
        RegisteredAtUtc = registration.RegisteredAtUtc,
        CancelledAtUtc = registration.CancelledAtUtc
    };
}
