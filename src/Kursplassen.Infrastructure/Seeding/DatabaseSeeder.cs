using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Interfaces;
using Kursplassen.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursplassen.Infrastructure.Seeding;

/// <summary>
/// Seeds the demo data from the assignment appendix (Vedlegg 1: Forslag til kurs).
/// The seeder is idempotent: users are matched by email, and courses/registrations
/// are matched by their fixed seed IDs, so restarting the API does not duplicate data.
/// </summary>
public class DatabaseSeeder
{
    // Shared password for every seeded demo account. Documented in README.md.
    public const string DemoPassword = "Password1!";

    // Fixed IDs keep the seed stable across fresh databases and let courses and
    // registrations reference each other without extra lookups.
    private static readonly Guid IdaId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    private static readonly Guid OmarId = Guid.Parse("a1000000-0000-0000-0000-000000000002");
    private static readonly Guid NoraId = Guid.Parse("a1000000-0000-0000-0000-000000000003");
    private static readonly Guid EmilId = Guid.Parse("a1000000-0000-0000-0000-000000000004");
    private static readonly Guid SaraId = Guid.Parse("a1000000-0000-0000-0000-000000000005");
    private static readonly Guid JonasId = Guid.Parse("a1000000-0000-0000-0000-000000000006");

    private static readonly Guid PythonCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000001");
    private static readonly Guid SqlCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000002");
    private static readonly Guid RestCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000003");
    private static readonly Guid GitCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000004");
    private static readonly Guid DockerCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000005");
    private static readonly Guid SecurityCourseId = Guid.Parse("c1000000-0000-0000-0000-000000000006");

    private static readonly Guid PythonNoraRegistrationId = Guid.Parse("b1000000-0000-0000-0000-000000000001");
    private static readonly Guid PythonEmilRegistrationId = Guid.Parse("b1000000-0000-0000-0000-000000000002");
    private static readonly Guid SqlNoraRegistrationId = Guid.Parse("b1000000-0000-0000-0000-000000000003");
    private static readonly Guid SqlSaraRegistrationId = Guid.Parse("b1000000-0000-0000-0000-000000000004");
    private static readonly Guid SecurityJonasRegistrationId = Guid.Parse("b1000000-0000-0000-0000-000000000005");

    // Seed timestamps are fixed so the demo data looks the same on every fresh database.
    private static readonly DateTime SeedCreatedAtUtc = new(2026, 11, 15, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime RegisteredAtUtc = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime CancelledRegistrationAtUtc = new(2026, 11, 21, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime CancelledAtUtc = new(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);

    private readonly KursplassenDbContext _context;
    private readonly IPassHashService _passHashService;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        KursplassenDbContext context,
        IPassHashService passHashService,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _passHashService = passHashService;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Load existing users once. Matching on email (not ID) means an account that
        // was registered manually before seeding is reused instead of duplicated.
        var existingUsers = await _context.Users
            .AsNoTracking()
            .Select(user => new { user.Email, user.Id })
            .ToListAsync(cancellationToken);

        var userIdsByEmail = existingUsers.ToDictionary(
            user => user.Email,
            user => user.Id,
            StringComparer.OrdinalIgnoreCase);

        var addedUsers = 0;

        Guid EnsureUser(Guid seedId, string email, string displayName, UserRole role)
        {
            if (userIdsByEmail.TryGetValue(email, out var existingId))
            {
                return existingId;
            }

            _context.Users.Add(new User
            {
                Id = seedId,
                Email = email,
                DisplayName = displayName,
                PasswordHash = _passHashService.Hash(DemoPassword),
                Role = role,
                CreatedAtUtc = SeedCreatedAtUtc
            });

            userIdsByEmail[email] = seedId;
            addedUsers++;
            return seedId;
        }

        var idaId = EnsureUser(IdaId, "ida@example.com", "Ida Hansen", UserRole.Instructor);
        var omarId = EnsureUser(OmarId, "omar@example.com", "Omar Ali", UserRole.Instructor);
        var noraId = EnsureUser(NoraId, "nora@example.com", "Nora Berg", UserRole.Participant);
        var emilId = EnsureUser(EmilId, "emil@example.com", "Emil Olsen", UserRole.Participant);
        var saraId = EnsureUser(SaraId, "sara@example.com", "Sara Nilsen", UserRole.Participant);
        var jonasId = EnsureUser(JonasId, "jonas@example.com", "Jonas Lund", UserRole.Participant);

        var existingCourseIds = await _context.Courses
            .AsNoTracking()
            .Select(course => course.Id)
            .ToListAsync(cancellationToken);

        var courseIds = existingCourseIds.ToHashSet();
        var addedCourses = 0;

        void EnsureCourse(
            Guid seedId,
            Guid ownerUserId,
            string title,
            string description,
            DateTime startsAtUtc,
            DateTime endsAtUtc,
            string location,
            int capacity,
            CourseStatus status)
        {
            if (!courseIds.Add(seedId))
            {
                return;
            }

            _context.Courses.Add(new Course
            {
                Id = seedId,
                OwnerUserId = ownerUserId,
                Title = title,
                Description = description,
                StartsAtUtc = startsAtUtc,
                EndsAtUtc = endsAtUtc,
                Location = location,
                Capacity = capacity,
                Status = status,
                CreatedAtUtc = SeedCreatedAtUtc,
                UpdatedAtUtc = SeedCreatedAtUtc
            });

            addedCourses++;
        }

        EnsureCourse(
            PythonCourseId,
            idaId,
            "Grunnleggende Python",
            "Praktisk introduksjon til Python: syntaks, datatyper, funksjoner og enkle programmer.",
            new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 15, 14, 0, 0, DateTimeKind.Utc),
            "Sandefjord, rom A",
            12,
            CourseStatus.Published);

        EnsureCourse(
            SqlCourseId,
            omarId,
            "Introduksjon til SQL",
            "Lær å skrive spørringer med SELECT, JOIN, INSERT, UPDATE og DELETE.",
            new DateTime(2026, 12, 16, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc),
            "Nettbasert",
            2,
            CourseStatus.Published);

        EnsureCourse(
            RestCourseId,
            idaId,
            "REST API med ASP.NET Core",
            "Bygg et REST API med ASP.NET Core, EF Core og JWT-autentisering.",
            new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc),
            "Sandefjord, rom B",
            10,
            CourseStatus.Draft);

        EnsureCourse(
            GitCourseId,
            omarId,
            "Git og GitHub",
            "Versjonskontroll og samarbeid med Git og GitHub.",
            new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc),
            "Nettbasert",
            8,
            CourseStatus.Cancelled);

        // Deliberately in the past so GET /api/courses can be shown to exclude it.
        EnsureCourse(
            DockerCourseId,
            omarId,
            "Docker for utviklere",
            "Containerisering med Docker: images, containere og docker-compose.",
            new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 10, 14, 0, 0, DateTimeKind.Utc),
            "Sandefjord, rom A",
            10,
            CourseStatus.Published);

        EnsureCourse(
            SecurityCourseId,
            idaId,
            "Sikkerhet i webapplikasjoner",
            "Autentisering, autorisasjon og vanlige sårbarheter i webapplikasjoner.",
            new DateTime(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 21, 13, 0, 0, DateTimeKind.Utc),
            "Nettbasert",
            6,
            CourseStatus.Published);

        var existingRegistrationIds = await _context.Registrations
            .AsNoTracking()
            .Select(registration => registration.Id)
            .ToListAsync(cancellationToken);

        var registrationIds = existingRegistrationIds.ToHashSet();
        var addedRegistrations = 0;

        void EnsureRegistration(
            Guid seedId,
            Guid courseId,
            Guid participantUserId,
            RegistrationStatus status,
            DateTime registeredAtUtc,
            DateTime? cancelledAtUtc)
        {
            if (!registrationIds.Add(seedId))
            {
                return;
            }

            _context.Registrations.Add(new Registration
            {
                Id = seedId,
                CourseId = courseId,
                ParticipantUserId = participantUserId,
                Status = status,
                RegisteredAtUtc = registeredAtUtc,
                CancelledAtUtc = cancelledAtUtc,
                // Only active registrations occupy the per-course uniqueness slot.
                ActiveParticipantUserId = status == RegistrationStatus.Active
                    ? participantUserId
                    : null
            });

            addedRegistrations++;
        }

        EnsureRegistration(
            PythonNoraRegistrationId,
            PythonCourseId,
            noraId,
            RegistrationStatus.Active,
            RegisteredAtUtc,
            null);

        EnsureRegistration(
            PythonEmilRegistrationId,
            PythonCourseId,
            emilId,
            RegistrationStatus.Active,
            RegisteredAtUtc,
            null);

        EnsureRegistration(
            SqlNoraRegistrationId,
            SqlCourseId,
            noraId,
            RegistrationStatus.Active,
            RegisteredAtUtc,
            null);

        // SQL has capacity 2, so these two active registrations make it fully booked.
        EnsureRegistration(
            SqlSaraRegistrationId,
            SqlCourseId,
            saraId,
            RegistrationStatus.Active,
            RegisteredAtUtc,
            null);

        EnsureRegistration(
            SecurityJonasRegistrationId,
            SecurityCourseId,
            jonasId,
            RegistrationStatus.Cancelled,
            CancelledRegistrationAtUtc,
            CancelledAtUtc);

        if (addedUsers == 0 && addedCourses == 0 && addedRegistrations == 0)
        {
            _logger.LogInformation("Seed data already present; nothing to seed.");
            return;
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seeded demo data: {UserCount} users, {CourseCount} courses, {RegistrationCount} registrations.",
            addedUsers,
            addedCourses,
            addedRegistrations);
    }
}
