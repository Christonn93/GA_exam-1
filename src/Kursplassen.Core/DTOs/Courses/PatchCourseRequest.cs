using Kursplassen.Core.Enums;

namespace Kursplassen.Core.DTOs.Courses;

/// <summary>
/// Partial course update. Only the fields the caller sets are applied;
/// a null/absent field leaves the stored value untouched.
/// </summary>
public class PatchCourseRequest
{
    // Short course name shown in listings (updated only when provided)
    public string? Title { get; set; }

    // Full course description (updated only when provided)
    public string? Description { get; set; }

    // Course start time (updated only when provided)
    public DateTime? StartsAtUtc { get; set; }

    // Course end time (updated only when provided)
    public DateTime? EndsAtUtc { get; set; }

    // Physical or virtual location (updated only when provided)
    public string? Location { get; set; }

    // Maximum number of participants (updated only when provided)
    public int? Capacity { get; set; }

    // Lifecycle state (updated only when provided)
    public CourseStatus? Status { get; set; }
}
