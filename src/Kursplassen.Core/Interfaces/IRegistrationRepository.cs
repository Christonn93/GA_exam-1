using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;

namespace Kursplassen.Core.Interfaces;

public interface IRegistrationRepository
{
    // Fetch a single registration by ID (null if not found)
    Task<Registration?> GetByIdAsync(Guid registrationId);

    // List all registrations belonging to a participant
    Task<IReadOnlyList<Registration>> GetByParticipantAsync(Guid participantUserId);

    // List a participant's registrations with the related course loaded
    Task<IReadOnlyList<Registration>> GetByParticipantWithCourseAsync(Guid participantUserId);

    // Atomically add an active registration if the course still has capacity.
    // Returns Added, CourseFull or Duplicate.
    Task<RegistrationAddResult> TryAddActiveAsync(Registration registration, int capacity);

    // Persist changes to an existing registration (null if not found)
    Task<Registration?> UpdateAsync(Registration registration);

    // Count active (non-cancelled) registrations for a course
    Task<int> GetActiveCountAsync(Guid courseId);

    // Find the active registration for a given course and participant (null if none)
    Task<Registration?> GetActiveByCourseAndParticipantAsync(Guid courseId, Guid participantUserId);
}