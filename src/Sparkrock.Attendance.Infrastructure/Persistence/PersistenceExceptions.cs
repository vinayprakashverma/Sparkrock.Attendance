using Microsoft.EntityFrameworkCore;

namespace Sparkrock.Attendance.Infrastructure.Persistence;

internal static class PersistenceExceptions
{
    // SQL Server: 2601 (unique index), 2627 (unique/PK constraint). SQLite: error code 19.
    private static readonly int[] SqlServerUniqueViolationCodes = [2601, 2627];

    public static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        var inner = exception.InnerException;
        if (inner is null)
        {
            return false;
        }

        switch (inner.GetType().Name)
        {
            case "SqlException":
                var number = (int?)inner.GetType().GetProperty("Number")?.GetValue(inner);
                return number is not null && Array.IndexOf(SqlServerUniqueViolationCodes, number.Value) >= 0;

            case "SqliteException":
                var sqliteErrorCode = (int?)inner.GetType().GetProperty("SqliteErrorCode")?.GetValue(inner);
                return sqliteErrorCode == 19;

            default:
                return false;
        }
    }
}
