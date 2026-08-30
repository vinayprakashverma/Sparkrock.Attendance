using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Api.Infrastructure;

/// <summary>
/// Translates Application/Domain exceptions into RFC 7807 problem responses. Unexpected
/// exceptions become an opaque 500 (details logged, not returned).
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ProblemDetailsFactory problemDetailsFactory,
    ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    private const string ErrorCodeExtension = "errorCode";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, code) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception processing {Method} {Path}.", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request failed ({Status} {Code}): {Message}", status, code, exception.Message);
        }

        httpContext.Response.StatusCode = status;

        var problem = exception is ValidationException validationException
            ? problemDetailsFactory.CreateValidationProblemDetails(httpContext, ToModelState(validationException), statusCode: status, title: title)
            : problemDetailsFactory.CreateProblemDetails(
                httpContext,
                statusCode: status,
                title: title,
                detail: status >= StatusCodes.Status500InternalServerError ? null : exception.Message);

        if (code is not null)
        {
            problem.Extensions[ErrorCodeExtension] = code;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        }).ConfigureAwait(false);
    }

    private static ModelStateDictionary ToModelState(ValidationException exception)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in exception.Errors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        return modelState;
    }

    private static (int Status, string Title, string? Code) Map(Exception exception) => exception switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, "One or more validation errors occurred.", null),
        NotFoundException nf => (StatusCodes.Status404NotFound, "Resource not found.", nf.Resource.ToLowerInvariant() + ".not_found"),
        ForbiddenAccessException => (StatusCodes.Status403Forbidden, "Access denied.", "access.forbidden"),
        BusinessRuleException br => (StatusCodes.Status422UnprocessableEntity, "The request could not be processed.", br.Code),
        ConflictException c => (StatusCodes.Status409Conflict, "The request conflicts with the current state.", c.Code),
        DomainException d => (StatusCodes.Status422UnprocessableEntity, "The request could not be processed.", d.Code),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null),
    };
}
