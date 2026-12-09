namespace Kursplassen.Core.DTOs.Users;

public class UserResponse
{
    public Guid Id { get; set; }

    // Public profile fields only (no email / password hash)
    public string DisplayName { get; set; } = default!;

    public string Role { get; set; } = default!; // e.g. "Participant" / "Instructor"

    public DateTime CreatedAtUtc { get; set; }

    // Courses the user is currently registered for and that are still running
    public IReadOnlyList<UserCourseResponse> ActiveCourses { get; set; } = new List<UserCourseResponse>();

    // Courses the user cancelled their registration for, or that have already ended
    public IReadOnlyList<UserCourseResponse> InactiveCourses { get; set; } = new List<UserCourseResponse>();
}
