using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sparkrock.Attendance.Api.Security;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;
using Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;

namespace Sparkrock.Attendance.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/students/{studentId:guid}/attendance")]
[Authorize(Policy = AttendancePolicies.ReadAttendance)]
[Produces("application/json")]
public sealed class StudentAttendanceController(IRequestDispatcher dispatcher) : ControllerBase
{
    /// <summary>Returns a student's day-by-day attendance for a school year or an explicit date range.</summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(AttendanceHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceHistoryResponse>> GetHistory(
        Guid studentId,
        [FromQuery] string? schoolYear,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var query = new GetAttendanceHistoryQuery
        {
            StudentId = studentId,
            SchoolYear = schoolYear,
            From = from,
            To = to,
        };

        return Ok(await dispatcher.Send(query, cancellationToken));
    }

    /// <summary>Returns whether the student is chronically absent for a school year, and the counts behind it.</summary>
    [HttpGet("chronic-absence")]
    [ProducesResponseType(typeof(ChronicAbsenceStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChronicAbsenceStatusResponse>> GetChronicAbsence(
        Guid studentId,
        [FromQuery] string? schoolYear,
        CancellationToken cancellationToken)
    {
        var query = new GetChronicAbsenceStatusQuery
        {
            StudentId = studentId,
            SchoolYear = schoolYear,
        };

        return Ok(await dispatcher.Send(query, cancellationToken));
    }
}
