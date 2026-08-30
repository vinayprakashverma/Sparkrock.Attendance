namespace Sparkrock.Attendance.Application.Abstractions.Messaging;

/// <summary>Marker for a command or query that produces a <typeparamref name="TResponse"/>.</summary>
public interface IRequest<out TResponse>;

/// <summary>Handles a single <typeparamref name="TRequest"/>.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
