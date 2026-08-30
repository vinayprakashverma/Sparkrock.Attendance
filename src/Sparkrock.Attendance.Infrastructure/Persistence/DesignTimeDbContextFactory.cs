using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sparkrock.Attendance.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the context without booting the API. The connection string is
/// only used to scaffold migrations (no database is touched); override it with
/// <c>SPARKROCK_ATTENDANCE_DESIGN_CONNECTION</c> if needed.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("SPARKROCK_ATTENDANCE_DESIGN_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=SparkrockAttendance;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;

        return new ApplicationDbContext(options);
    }
}
