using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Common;

namespace Sparkrock.Attendance.Infrastructure.Time;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _operatingZone;

    public SystemDateTimeProvider(TimeProvider timeProvider, IOptions<AttendanceOptions> options)
    {
        _timeProvider = timeProvider;
        _operatingZone = ResolveZone(options.Value.OperatingTimeZone);
    }

    public DateTimeOffset UtcNow => _timeProvider.GetUtcNow();

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(UtcNow, _operatingZone).DateTime);

    private static TimeZoneInfo ResolveZone(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return TimeZoneInfo.Local;
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Local;
    }
}
