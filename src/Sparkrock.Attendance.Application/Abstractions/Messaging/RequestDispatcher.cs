using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ValidationException = Sparkrock.Attendance.Application.Common.Exceptions.ValidationException;

namespace Sparkrock.Attendance.Application.Abstractions.Messaging;

internal sealed class RequestDispatcher(IServiceProvider serviceProvider) : IRequestDispatcher
{
    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();

        await ValidateAsync(request, requestType, cancellationToken).ConfigureAwait(false);

        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(requestType, typeof(TResponse));
        dynamic handler = serviceProvider.GetRequiredService(handlerType);

        return await handler.Handle((dynamic)request, cancellationToken).ConfigureAwait(false);
    }

    private async Task ValidateAsync(object request, Type requestType, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(requestType);
        var validators = serviceProvider.GetServices(validatorType).Cast<IValidator>().ToArray();
        if (validators.Length == 0)
        {
            return;
        }

        var context = new ValidationContext<object>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);
            failures.AddRange(result.Errors.Where(f => f is not null));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}
