using System.ComponentModel.DataAnnotations;

namespace Sparkrock.Attendance.Infrastructure.Persistence;

/// <summary>Persistence configuration, bound from the <c>Persistence</c> section.</summary>
public sealed class PersistenceOptions
{
    public const string SectionName = "Persistence";

    /// <summary>Connection string name in <c>ConnectionStrings</c>. Defaults to <c>AttendanceDb</c>.</summary>
    [Required]
    public string ConnectionStringName { get; set; } = "AttendanceDb";

    /// <summary>Apply EF migrations on startup. Convenient for dev; a deploy step in production.</summary>
    public bool MigrateOnStartup { get; set; }

    /// <summary>Seed a small demo school + students on startup (development only).</summary>
    public bool SeedDemoData { get; set; }

    /// <summary>Number of transient-fault retries the SQL Server provider should attempt.</summary>
    [Range(0, 10)]
    public int MaxRetryCount { get; set; } = 3;
}
