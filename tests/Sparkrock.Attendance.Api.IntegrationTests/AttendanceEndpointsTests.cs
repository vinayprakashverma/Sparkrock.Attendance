using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Sparkrock.Attendance.Api.IntegrationTests.Infrastructure;

namespace Sparkrock.Attendance.Api.IntegrationTests;

public sealed class AttendanceEndpointsTests(AttendanceApiFactory factory) : IClassFixture<AttendanceApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private HttpClient TeacherClient(Guid? school = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User", "teacher@school");
        client.DefaultRequestHeaders.Add("X-Test-Scope", "attendance:read attendance:write");
        client.DefaultRequestHeaders.Add("X-Test-SchoolId", (school ?? AttendanceApiFactory.SchoolId).ToString());
        return client;
    }

    private static object DailyBody(DateOnly date, params (Guid Student, string Code)[] entries) => new
    {
        date,
        entries = entries.Select(e => new { studentId = e.Student, code = e.Code, minutesLate = 0 }),
    };

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Save_daily_attendance_requires_authentication()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            $"/api/v1/schools/{AttendanceApiFactory.SchoolId}/attendance/daily",
            DailyBody(Today, (AttendanceApiFactory.AdaId, "P")));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Save_daily_attendance_requires_the_write_scope()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User", "readonly@school");
        client.DefaultRequestHeaders.Add("X-Test-Scope", "attendance:read");
        client.DefaultRequestHeaders.Add("X-Test-SchoolId", AttendanceApiFactory.SchoolId.ToString());

        var response = await client.PostAsJsonAsync(
            $"/api/v1/schools/{AttendanceApiFactory.SchoolId}/attendance/daily",
            DailyBody(Today, (AttendanceApiFactory.AdaId, "P")));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Save_daily_attendance_creates_then_amends_and_history_reflects_it()
    {
        var client = TeacherClient();
        var url = $"/api/v1/schools/{AttendanceApiFactory.SchoolId}/attendance/daily";

        var create = await client.PostAsJsonAsync(url, DailyBody(Today,
            (AttendanceApiFactory.AdaId, "A"), (AttendanceApiFactory.AlanId, "P")));
        create.StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        created.GetProperty("created").GetInt32().ShouldBe(2);

        var amend = await client.PostAsJsonAsync(url, DailyBody(Today, (AttendanceApiFactory.AdaId, "E")));
        amend.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await amend.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("updated").GetInt32().ShouldBe(1);

        var history = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/students/{AttendanceApiFactory.AdaId}/attendance/history");
        history.GetProperty("recordedDays").GetInt32().ShouldBe(1);
        history.GetProperty("days")[0].GetProperty("code").GetString().ShouldBe("E");
        history.GetProperty("days")[0].GetProperty("isExcused").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Save_daily_attendance_is_denied_for_a_school_outside_the_callers_scope()
    {
        var client = TeacherClient(); // scoped to SchoolId only

        var response = await client.PostAsJsonAsync(
            $"/api/v1/schools/{AttendanceApiFactory.OtherSchoolId}/attendance/daily",
            DailyBody(Today, (AttendanceApiFactory.OtherSchoolStudentId, "P")));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Unknown_attendance_code_is_a_400_with_a_field_error()
    {
        var client = TeacherClient();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/schools/{AttendanceApiFactory.SchoolId}/attendance/daily",
            DailyBody(Today, (AttendanceApiFactory.AlanId, "NOPE")));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("errors").EnumerateObject().Select(p => p.Name)
            .ShouldContain(n => n.Contains("Code", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Chronic_absence_status_reflects_the_threshold()
    {
        var client = TeacherClient();
        var url = $"/api/v1/schools/{AttendanceApiFactory.SchoolId}/attendance/daily";

        // Record 10 absence days for Alan within the current school year.
        var start = new DateOnly(Today.Month >= 9 ? Today.Year : Today.Year - 1, 9, 2);
        for (var i = 0; i < 10; i++)
        {
            var body = DailyBody(start.AddDays(i), (AttendanceApiFactory.AlanId, "A"));
            (await client.PostAsJsonAsync(url, body)).EnsureSuccessStatusCode();
        }

        var status = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/students/{AttendanceApiFactory.AlanId}/attendance/chronic-absence");

        status.GetProperty("isChronicallyAbsent").GetBoolean().ShouldBeTrue();
        status.GetProperty("absenceDays").GetInt32().ShouldBe(10);
        status.GetProperty("thresholdDays").GetInt32().ShouldBe(10);
    }

    [Fact]
    public async Task History_rejects_a_malformed_school_year()
    {
        var response = await TeacherClient().GetAsync(
            $"/api/v1/students/{AttendanceApiFactory.AdaId}/attendance/history?schoolYear=2025");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task History_is_denied_for_a_student_at_another_school()
    {
        var response = await TeacherClient().GetAsync(
            $"/api/v1/students/{AttendanceApiFactory.OtherSchoolStudentId}/attendance/history");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Health_endpoint_is_anonymous()
    {
        var response = await factory.CreateClient().GetAsync("/health");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
