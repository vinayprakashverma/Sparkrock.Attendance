using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sparkrock.Attendance.Api.Contracts;
using Sparkrock.Attendance.Api.Security;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

namespace Sparkrock.Attendance.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/schools/{schoolId:guid}/attendance")]
[Authorize(Policy = AttendancePolicies.WriteAttendance)]
[Produces("application/json")]
public sealed class AttendanceController(IRequestDispatcher dispatcher) : ControllerBase
{
    /// <summary>Records (creates or amends) the attendance marking for a set of students on one day.</summary>
    /// <remarks>The batch is atomic: if any entry is invalid, nothing is written.</remarks>
    [HttpPost("daily")]
    [ProducesResponseType(typeof(SaveDailyAttendanceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SaveDailyAttendanceResult>> SaveDaily(
        Guid schoolId,
        [FromBody] SaveDailyAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(request.ToCommand(schoolId), cancellationToken);
        return Ok(result);
    }
}
