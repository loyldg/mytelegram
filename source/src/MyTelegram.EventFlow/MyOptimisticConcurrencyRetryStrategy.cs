using EventFlow.Configuration;
using EventFlow.Core;
using EventFlow.Core.RetryStrategies;
using EventFlow.Exceptions;

namespace MyTelegram.EventFlow;

/// <summary>
/// Retries optimistic concurrency conflicts with bounded exponential backoff and random jitter
/// so hot aggregates and read models do not collide in lockstep.
/// </summary>
public sealed class MyOptimisticConcurrencyRetryStrategy(IEventFlowConfiguration eventFlowConfiguration)
    : IOptimisticConcurrencyRetryStrategy
{
    private const int MinimumRetryCount = 8;
    private const int BaseDelayMilliseconds = 15;
    private const int MaxDelayMilliseconds = 500;
    private const int MaxJitterMilliseconds = 30;

    public Retry ShouldThisBeRetried(Exception exception, TimeSpan totalExecutionTime, int currentRetryCount)
    {
        if (exception is not OptimisticConcurrencyException)
        {
            return Retry.No;
        }

        var maxRetries = Math.Max(eventFlowConfiguration.NumberOfRetriesOnOptimisticConcurrencyExceptions, MinimumRetryCount);
        if (currentRetryCount > maxRetries)
        {
            return Retry.No;
        }

        var shift = Math.Min(Math.Max(currentRetryCount - 1, 0), 6);
        var delayMs = Math.Min(BaseDelayMilliseconds * (1 << shift), MaxDelayMilliseconds);
        var jitterMs = Random.Shared.Next(0, MaxJitterMilliseconds);

        return Retry.YesAfter(TimeSpan.FromMilliseconds(delayMs + jitterMs));
    }
}
