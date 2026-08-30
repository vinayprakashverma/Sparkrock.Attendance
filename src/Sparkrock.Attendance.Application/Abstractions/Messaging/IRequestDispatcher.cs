namespace Sparkrock.Attendance.Application.Abstractions.Messaging;

/// <summary>
/// Minimal in-process dispatcher. Resolves the handler for a request, runs any registered
/// FluentValidation validators first, then invokes the handler. Deliberately tiny — it exists
/// so controllers depend on one abstraction rather than on every handler, without taking a
/// dependency on a third-party mediator.
/// </summary>
public interface IRequestDispatcher
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken);
}
