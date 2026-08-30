using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Infrastructure.Persistence;
using Sparkrock.Attendance.Infrastructure.Persistence.Repositories;
using Sparkrock.Attendance.Infrastructure.Time;

namespace Sparkrock.Attendance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<PersistenceOptions>()
            .Bind(configuration.GetSection(PersistenceOptions.SectionName))
            .ValidateDataAnnotations();

        var persistence = configuration.GetSection(PersistenceOptions.SectionName).Get<PersistenceOptions>() ?? new PersistenceOptions();
        var connectionString = configuration.GetConnectionString(persistence.ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{persistence.ConnectionStringName}' was not found in configuration.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(persistence.MaxRetryCount);
            }));

        services.AddCommonInfrastructure();
        return services;
    }

    /// <summary>
    /// Registers everything except the <see cref="ApplicationDbContext"/> provider, so tests can
    /// supply their own (e.g. SQLite in-memory).
    /// </summary>
    public static IServiceCollection AddCommonInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddScoped<ISchoolRepository, SchoolRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IAttendanceCodeRepository, AttendanceCodeRepository>();
        services.AddScoped<IAttendanceRecordRepository, AttendanceRecordRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ApplicationDbContextInitialiser>();

        return services;
    }
}
