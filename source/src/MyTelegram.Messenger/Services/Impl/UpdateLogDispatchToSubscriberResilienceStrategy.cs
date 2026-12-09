using EventFlow.Aggregates;
using EventFlow.Subscribers;

namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Records subscriber dispatch failures in <see cref="UpdateLogSourceContext"/> so the QueryServer
/// keeps the domain event in the update outbox for redelivery instead of marking it handled.
/// </summary>
public sealed class UpdateLogDispatchToSubscriberResilienceStrategy(
    ILogger<UpdateLogDispatchToSubscriberResilienceStrategy> logger) : IDispatchToSubscriberResilienceStrategy
{
    public Task BeforeHandleEventAsync(ISubscribe subscriberTo, IDomainEvent domainEvent,
        CancellationToken cancellationToken) => Task.CompletedTask;

    public Task HandleEventFailedAsync(ISubscribe subscriberTo, IDomainEvent domainEvent, Exception exception,
        bool swallowException, CancellationToken cancellationToken)
    {
        UpdateLogSourceContext.ReportFailedWrite();
        // The exception itself is logged by MyDispatchToEventSubscribers
        logger.UpdateLogSubscriberFailureRecorded(subscriberTo.GetType().Name, domainEvent.EventType.Name,
            domainEvent.Metadata?.EventId?.Value, swallowException);
        return Task.CompletedTask;
    }

    public Task HandleEventSucceededAsync(ISubscribe subscriberTo, IDomainEvent domainEvent,
        CancellationToken cancellationToken) => Task.CompletedTask;

    public Task BeforeDispatchToSubscribersAsync(IDomainEvent domainEvent,
        IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DispatchToSubscribersSucceededAsync(IDomainEvent domainEvent,
        IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> HandleDispatchToSubscribersFailedAsync(IDomainEvent domainEvent,
        IReadOnlyCollection<IDomainEvent> domainEvents, Exception exception, CancellationToken cancellationToken)
    {
        UpdateLogSourceContext.ReportFailedWrite();
        logger.UpdateLogDispatchFailureRecorded(domainEvent.EventType.Name, domainEvent.Metadata?.EventId?.Value);
        return Task.FromResult(false);
    }
}
