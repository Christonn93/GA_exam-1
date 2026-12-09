using Kursplassen.Core.Entities;
using Kursplassen.Core.Enums;
using Kursplassen.Core.Interfaces;
using Kursplassen.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Kursplassen.Infrastructure.Repositories;

public class RegistrationRepository : IRegistrationRepository
{
    private const int MaxAttempts = 5;
    private const int BaseDelayMilliseconds = 25;

    // EF Core context used for all registration queries and writes
    protected readonly KursplassenDbContext _context;

    public RegistrationRepository(KursplassenDbContext context)
    {
        _context = context;
    }

    // Load a single registration by its ID; returns null when no matching row exists
    public async Task<Registration?> GetByIdAsync(Guid registrationId)
        => await _context.Registrations
            .FirstOrDefaultAsync(registration => registration.Id == registrationId);

    // Load every registration belonging to a participant,
    // newest first so callers can show the most recent sign-ups on top
    public async Task<IReadOnlyList<Registration>> GetByParticipantAsync(Guid participantUserId)
        => await _context.Registrations
            .Where(registration => registration.ParticipantUserId == participantUserId)
            // Most recent registrations first
            .OrderByDescending(registration => registration.RegisteredAtUtc)
            .ToListAsync();

    // Same list as above, but with each registration's course eager-loaded so
    // callers can project course data without extra round-trips
    public async Task<IReadOnlyList<Registration>> GetByParticipantWithCourseAsync(Guid participantUserId)
        => await _context.Registrations
            .Include(registration => registration.Course)
            .Where(registration => registration.ParticipantUserId == participantUserId)
            .OrderByDescending(registration => registration.RegisteredAtUtc)
            .ToListAsync();

    // Check capacity and insert inside one serializable transaction.
    // The transaction prevents two requests from both observing the last free seat.
    public async Task<RegistrationAddResult> TryAddActiveAsync(Registration registration, int capacity)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await TryAddActiveOnceAsync(registration, capacity);
            }
            catch (Exception exception) when (IsTransientLock(exception) && attempt < MaxAttempts)
            {
                // The transaction rolled back; detach the entity before retrying.
                _context.ChangeTracker.Clear();
                await Task.Delay(BaseDelayMilliseconds * attempt);
            }
        }
    }

    private async Task<RegistrationAddResult> TryAddActiveOnceAsync(Registration registration, int capacity)
    {
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var activeCount = await _context.Registrations.CountAsync(record =>
                record.CourseId == registration.CourseId &&
                record.Status == RegistrationStatus.Active);

            if (activeCount >= capacity)
            {
                await transaction.RollbackAsync();
                return RegistrationAddResult.CourseFull;
            }

            _context.Registrations.Add(registration);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RegistrationAddResult.Added;
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();

            // The unique index on (course_id, active_participant_user_id) caught
            // a duplicate that passed the service-level pre-check.
            return RegistrationAddResult.Duplicate;
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        if (exception.InnerException is SqliteException sqlite)
        {
            return sqlite.SqliteErrorCode == 19 &&
                   (sqlite.SqliteExtendedErrorCode == 2067 || // SQLITE_CONSTRAINT_UNIQUE
                    sqlite.SqliteExtendedErrorCode == 1555);   // SQLITE_CONSTRAINT_PRIMARYKEY
        }

        // MySQL duplicate-key error (1062), without a compile-time dependency on
        // the MySQL provider.
        return GetProviderErrorNumber(exception.InnerException) == 1062;
    }

    private static bool IsTransientLock(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqliteException sqlite &&
                (sqlite.SqliteErrorCode == 5 || sqlite.SqliteErrorCode == 6))
            {
                return true;
            }

            // MySQL lock wait timeout (1205) and deadlock (1213).
            var number = GetProviderErrorNumber(current);
            if (number is 1205 or 1213)
            {
                return true;
            }
        }

        return false;
    }

    private static int? GetProviderErrorNumber(Exception? exception)
    {
        var value = exception?.GetType()
            .GetProperty("Number")?
            .GetValue(exception);

        return value is int number ? number : null;
    }

    // Mark the given registration as modified, persist all changes,
    // and return it so callers can continue using the updated entity
    public async Task<Registration?> UpdateAsync(Registration registration)
    {
        // Mark entity as modified and persist
        _context.Registrations.Update(registration);
        await _context.SaveChangesAsync();
        return registration;
    }

    // Count active (non-cancelled) registrations for a course
    public async Task<int> GetActiveCountAsync(Guid courseId)
        => await _context.Registrations
            .CountAsync(registration =>
                registration.CourseId == courseId &&
                registration.Status == RegistrationStatus.Active);

    // Find the active registration for a given course and participant (null if none)
    public async Task<Registration?> GetActiveByCourseAndParticipantAsync(Guid courseId, Guid participantUserId)
        => await _context.Registrations
            .FirstOrDefaultAsync(registration =>
                registration.CourseId == courseId &&
                registration.ParticipantUserId == participantUserId &&
                registration.Status == RegistrationStatus.Active);
}