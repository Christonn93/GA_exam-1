using Kursplassen.Infrastructure.Seeding;

namespace Kursplassen.Api.Extensions;

public static class SeedDataExtensions
{
    /// <summary>
    /// Runs the idempotent demo-data seeder when <c>SeedData:Enabled</c> is true.
    /// The flag is enabled in appsettings.Development.json only, so production
    /// databases are never populated with demo data.
    /// </summary>
    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("SeedData:Enabled"))
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<DatabaseSeeder>>();

        try
        {
            await seeder.SeedAsync();
        }
        catch (Exception exception)
        {
            // Seeding is a development convenience. Log the failure but keep the
            // API running so the error is visible without blocking startup.
            logger.LogError(exception, "Database seeding failed.");
        }
    }
}
