using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Domain.Attendance;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Repositories;

internal sealed class AttendanceCodeRepository(ApplicationDbContext dbContext) : IAttendanceCodeRepository
{
    public async Task<IReadOnlyDictionary<string, AttendanceCode>> GetActiveByValuesAsync(
        IReadOnlyCollection<string> codeValues,
        CancellationToken cancellationToken)
    {
        if (codeValues.Count == 0)
        {
            return new Dictionary<string, AttendanceCode>(StringComparer.OrdinalIgnoreCase);
        }

        var normalised = codeValues.Select(c => c.Trim().ToUpperInvariant()).Distinct().ToArray();

        var codes = await dbContext.AttendanceCodes
            .Where(c => c.IsActive && normalised.Contains(c.Code))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return codes.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<AttendanceCode>> GetAllAsync(CancellationToken cancellationToken)
        => await dbContext.AttendanceCodes
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}
