using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;
using Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;
using Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Domain.ChronicAbsence;

namespace Sparkrock.Attendance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<AttendanceOptions>()
            .Bind(configuration.GetSection(AttendanceOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddScoped<IRequestDispatcher, RequestDispatcher>();

        services.AddValidatorsFromAssemblyContaining<SaveDailyAttendanceValidator>(ServiceLifetime.Scoped, includeInternalTypes: true);

        services.AddSingleton<IChronicAbsenceCalculator, ThresholdChronicAbsenceCalculator>();

        services.AddScoped<IRequestHandler<SaveDailyAttendanceCommand, SaveDailyAttendanceResult>, SaveDailyAttendanceHandler>();
        services.AddScoped<IRequestHandler<GetAttendanceHistoryQuery, AttendanceHistoryResponse>, GetAttendanceHistoryHandler>();
        services.AddScoped<IRequestHandler<GetChronicAbsenceStatusQuery, ChronicAbsenceStatusResponse>, GetChronicAbsenceStatusHandler>();

        return services;
    }
}
