using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.ChronicAbsence;
using Sparkrock.Attendance.Domain.Schools;
using Sparkrock.Attendance.Domain.Students;
using Sparkrock.Attendance.Infrastructure.Persistence;
using Sparkrock.Attendance.Infrastructure.Persistence.Repositories;

namespace Sparkrock.Attendance.Application.UnitTests.TestSupport;

internal sealed class FakeCurrentUser : ICurrentUser
{
    public bool IsAuthenticated { get; set; } = true;

    public string UserId { get; set; } = "teacher@school";

    public string DisplayName { get; set; } = "Test Teacher";

    public bool IsDistrictAdmin { get; set; }

    public HashSet<Guid> Schools { get; } = [];

    IReadOnlyCollection<Guid> ICurrentUser.SchoolIds => Schools;

    public bool CanAccessSchool(Guid schoolId) => IsDistrictAdmin || Schools.Contains(schoolId);
}

internal sealed class FakeDateTimeProvider(DateOnly today) : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    public DateOnly Today { get; set; } = today;
}

/// <summary>
/// A self-contained Application-layer test rig: a real SQLite in-memory database, the real
/// repositories / unit of work, and fakes for identity and the clock.
/// </summary>
internal sealed class AttendanceTestHarness : IAsyncDisposable
{
    public static readonly Guid SchoolId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherSchoolId = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid AdaId = new("33333333-3333-3333-3333-333333333331");
    public static readonly Guid AlanId = new("33333333-3333-3333-3333-333333333332");
    public static readonly Guid InactiveId = new("33333333-3333-3333-3333-333333333333");
    public static readonly Guid OtherSchoolStudentId = new("33333333-3333-3333-3333-333333333334");

    private readonly SqliteConnection _connection;

    private AttendanceTestHarness(SqliteConnection connection, ApplicationDbContext db, DateOnly today)
    {
        _connection = connection;
        Db = db;
        Clock = new FakeDateTimeProvider(today);
        CurrentUser = new FakeCurrentUser();
        CurrentUser.Schools.Add(SchoolId);

        Schools = new SchoolRepository(db);
        Students = new StudentRepository(db);
        Codes = new AttendanceCodeRepository(db);
        Records = new AttendanceRecordRepository(db);
        UnitOfWork = new UnitOfWork(db);
        Options = Microsoft.Extensions.Options.Options.Create(new AttendanceOptions());
        Calculator = new ThresholdChronicAbsenceCalculator();
    }

    public ApplicationDbContext Db { get; }

    public FakeDateTimeProvider Clock { get; }

    public FakeCurrentUser CurrentUser { get; }

    public SchoolRepository Schools { get; }

    public StudentRepository Students { get; }

    public AttendanceCodeRepository Codes { get; }

    public AttendanceRecordRepository Records { get; }

    public UnitOfWork UnitOfWork { get; }

    public IOptions<AttendanceOptions> Options { get; }

    public ThresholdChronicAbsenceCalculator Calculator { get; }

    public static NullLogger<T> Logger<T>() => NullLogger<T>.Instance;

    public static async Task<AttendanceTestHarness> CreateAsync(DateOnly? today = null, int chronicThreshold = 10)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        db.Schools.Add(School.Create(SchoolId, "Test High School", chronicAbsenceDayThreshold: chronicThreshold));
        db.Schools.Add(School.Create(OtherSchoolId, "Other High School"));
        db.Students.Add(Student.Create(AdaId, SchoolId, "Ada", "Lovelace", "10"));
        db.Students.Add(Student.Create(AlanId, SchoolId, "Alan", "Turing", "10"));
        db.Students.Add(Student.Create(InactiveId, SchoolId, "Inez", "Active", "10", isActive: false));
        db.Students.Add(Student.Create(OtherSchoolStudentId, OtherSchoolId, "Otto", "Elsewhere", "9"));
        await db.SaveChangesAsync();

        return new AttendanceTestHarness(connection, db, today ?? new DateOnly(2026, 2, 2));
    }

    public async Task<AttendanceCode> CodeAsync(string value)
        => await Db.AttendanceCodes.FirstAsync(c => c.Code == value);

    /// <summary>Writes attendance rows straight to the database, bypassing the handler.</summary>
    public async Task GivenAttendanceAsync(Guid studentId, params (DateOnly Date, string Code)[] days)
    {
        foreach (var (date, code) in days)
        {
            var attendanceCode = await CodeAsync(code);
            Db.Add(AttendanceRecord.Create(
                Guid.NewGuid(), studentId, SchoolId, date, attendanceCode,
                minutesLate: 0, note: null, recordedBy: "seed", recordedAtUtc: DateTimeOffset.UtcNow));
        }

        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
