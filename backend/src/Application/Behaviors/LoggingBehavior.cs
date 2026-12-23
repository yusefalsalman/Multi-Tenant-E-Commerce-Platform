using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MultiTenantCommerce.Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var operation = typeof(TRequest).Name;
        var startedAt = Stopwatch.GetTimestamp();

        logger.LogInformation("Starting {Operation}", operation);

        var response = await next(cancellationToken);

        logger.LogInformation("Finished {Operation} in {ElapsedMs} ms",
            operation, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

        return response;
    }
}
