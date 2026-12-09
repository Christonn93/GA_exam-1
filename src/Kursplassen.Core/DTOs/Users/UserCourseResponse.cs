namespace Kursplassen.Core.DTOs.Users;

// A course a user is (or was) registered for, shown on the public profile.
public class UserCourseResponse
{
    public Guid RegistrationId { get; set; }

    public Guid CourseId { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = default!;

    // Course times (UTC)
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }

    public string Location { get; set; } = default!;

    // Lifecycle state of the course (e.g. "Published" / "Cancelled")
    public string CourseStatus { get; set; } = default!;

    // State of this user's registration (e.g. "Active" / "Cancelled")
    public string RegistrationStatus { get; set; } = default!;

    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
