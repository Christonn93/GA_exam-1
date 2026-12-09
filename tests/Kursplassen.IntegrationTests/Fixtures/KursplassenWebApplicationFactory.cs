using Kursplassen.Api;
using Kursplassen.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kursplassen.IntegrationTests.Fixtures;

public class KursplassenWebApplicationFactory : WebApplicationFactory<Program>
{
    // Test-only signing key. It is set as an environment variable before the host
    // is constructed because AddApiAuthentication reads JWT:SecretKey during
    // service registration, before WebApplicationFactory's configuration hooks run.
    private const string TestJwtSecretKey = "integration-test-only-signing-key-0123456789abcdef";

    static KursplassenWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("JWT__SecretKey", TestJwtSecretKey);
    }

    // A unique file-backed SQLite database per test host. Unlike a single shared
    // in-memory connection, a file allows concurrent requests to use independent
    // connections, which is required to test registration concurrency realistically.
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"kursplassen-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Run the real app under the Development environment
        builder.UseEnvironment("Development");

        // Keep the test database empty: the Development demo-data seeder is for
        // manual exploration, not for integration tests.
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SeedData:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Replace the configured SQLite (file) DbContext with the per-test file.
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<KursplassenDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            // Each scoped DbContext opens its own connection to the same file, so
            // concurrent requests can genuinely overlap.
            services.AddDbContext<KursplassenDbContext>(options =>
                options.UseSqlite($"Data Source={_databasePath}"));

            // Apply the EF Core migrations so the schema exists before the first test.
            using var serviceProvider = services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();
            scope.ServiceProvider.GetRequiredService<KursplassenDbContext>().Database.Migrate();
        });
    }

    protected override void Dispose(bool disposing)
    {
        // Release pooled connections before deleting the test database file.
        if (disposing)
        {
            SqliteConnection.ClearAllPools();

            foreach (var path in new[] { _databasePath, $"{_databasePath}-shm", $"{_databasePath}-wal" })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        base.Dispose(disposing);
    }
}