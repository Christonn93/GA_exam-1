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
    // Shared in-memory SQLite connection so all scoped DbContexts share one database.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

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
            // Replace the configured SQLite (file) DbContext with an in-memory one.
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<KursplassenDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            // All DbContexts share the same open connection (required for :memory:)
            services.AddDbContext<KursplassenDbContext>(options => options.UseSqlite(_connection));

            // Open before migrating so the schema is built on the shared connection
            _connection.Open();

            // Apply the EF Core migration so the in-memory database is created.
            using var serviceProvider = services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();
            scope.ServiceProvider.GetRequiredService<KursplassenDbContext>().Database.Migrate();
        });
    }

    protected override void Dispose(bool disposing)
    {
        // Release the shared connection when the factory is torn down
        if (disposing)
        {
            _connection.Dispose();
        }
        base.Dispose(disposing);
    }
}