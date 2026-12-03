namespace Kursplassen.Core.Enums;

/// <summary>
/// Outcome of an atomic attempt to add an active registration.
/// </summary>
public enum RegistrationAddResult
{
    Added,
    CourseFull,
    Duplicate
}
