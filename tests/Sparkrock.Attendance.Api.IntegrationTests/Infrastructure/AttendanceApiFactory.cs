using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sparkrock.Attendance.Domain.Schools;
using Sparkrock.Attendance.Domain.Students;
using Sparkrock.Attendance.Infrastructure.Persistence;

namespace Sparkrock.Attendance.Api.IntegrationTests.Infrastructure;

public sealed class AttendanceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly Guid SchoolId = new("aaaaaaa1-0000-0000-0000-000000000001");
    public static readonly Guid OtherSchoolId = new("aaaaaaa2-0000-0000-0000-000000000002");
    public static readonly Guid AdaId = new("bbbbbbb1-0000-0000-0000-000000000001");
    public static readonly Guid AlanId = new("bbbbbbb1-0000-0000-0000-000000000002");
    public static readonly Guid OtherSchoolStudentId = new("bbbbbbb2-0000-0000-0000-000000000003");

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AttendanceDb"] = "Server=unused;Database=unused;Trusted_Connection=True",
            ["Persistence:MigrateOnStartup"] = "false",
            ["Persistence:SeedDemoData"] = "false",
            ["Jwt:RequireHttpsMetadata"] = "false",
        }));

        builder.ConfigureServices(services =>
        {
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                            || d.ServiceType == typeof(DbContextOptions)
                            || d.ServiceType == typeof(ApplicationDbContext)
                            || (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration", StringComparison.Ordinal) ?? false))
                .ToList();
            foreach (var descriptor in toRemove)
            {
                services.Remove(descriptor);
            }

            _connection.Open();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultScheme = TestAuthHandler.SchemeName;
            });
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        db.Schools.Add(School.Create(SchoolId, "Integration High School"));
        db.Schools.Add(School.Create(OtherSchoolId, "Other High School"));
        db.Students.Add(Student.Create(AdaId, SchoolId, "Ada", "Lovelace", "10"));
        db.Students.Add(Student.Create(AlanId, SchoolId, "Alan", "Turing", "10"));
        db.Students.Add(Student.Create(OtherSchoolStudentId, OtherSchoolId, "Otto", "Elsewhere", "9"));
        await db.SaveChangesAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
