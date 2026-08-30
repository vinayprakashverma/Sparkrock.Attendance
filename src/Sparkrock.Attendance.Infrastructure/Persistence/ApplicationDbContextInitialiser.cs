using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Domain.Schools;
using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Infrastructure.Persistence;

/// <summary>
/// Applies migrations and (optionally) seeds demo data. Reference attendance codes are seeded
/// by the migration itself via <c>HasData</c>; this only adds a sample school/roster for local runs.
/// </summary>
public sealed class ApplicationDbContextInitialiser(
    ApplicationDbContext dbContext,
    IOptions<PersistenceOptions> options,
    ILogger<ApplicationDbContextInitialiser> logger)
{
    // Stable ids so repeated seeding is idempotent and docs can reference them.
    public static readonly Guid DemoSchoolId = new("5c8000cf-0000-0000-0000-00000000da01");

    public static readonly IReadOnlyList<(Guid Id, string First, string Last, string Grade)> DemoStudents =
    [
        (new("57000000-0000-0000-0000-000000000001"), "Ada", "Lovelace", "10"),
        (new("57000000-0000-0000-0000-000000000002"), "Alan", "Turing", "10"),
        (new("57000000-0000-0000-0000-000000000003"), "Grace", "Hopper", "11"),
        (new("57000000-0000-0000-0000-000000000004"), "Katherine", "Johnson", "11"),
    ];

    public async Task InitialiseAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        if (settings.MigrateOnStartup)
        {
            logger.LogInformation("Applying database migrations.");
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
        }

        if (settings.SeedDemoData)
        {
            await SeedDemoDataAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task SeedDemoDataAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.Schools.AnyAsync(s => s.Id == DemoSchoolId, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        logger.LogInformation("Seeding demo school and roster ({SchoolId}).", DemoSchoolId);

        dbContext.Schools.Add(School.Create(DemoSchoolId, "Sparkrock Demo High School"));

        foreach (var (id, first, last, grade) in DemoStudents)
        {
            dbContext.Students.Add(Student.Create(id, DemoSchoolId, first, last, grade));
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>DI helper to run the initialiser during application start-up.</summary>
public static class ApplicationDbContextInitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
        await initialiser.InitialiseAsync(cancellationToken).ConfigureAwait(false);
    }
}
