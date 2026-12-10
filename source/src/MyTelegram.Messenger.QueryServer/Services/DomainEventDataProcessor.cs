using MyTelegram.Messenger.Services.Interfaces;
using MyTelegram.Messenger.Services;
using MyTelegram.Messenger.Services.Caching;

namespace MyTelegram.Messenger.QueryServer.Services;

public class DomainEventDataProcessor(IDispatchToEventSubscribers dispatchToEventSubscribers,
    ICachedReadModelUpdater cachedReadModelUpdater,
    IChatEventCacheHelper chatEventCacheHelper,
    IUpdateOutboxStore updateOutboxStore,
    ILogger<DomainEventDataProcessor> logger) : IDataProcessor<IDomainEvent>, ITransientDependency
{
    public async Task ProcessAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var maxMillSeconds = 500;
        var sw = Stopwatch.StartNew();

        var aggregateEvent = domainEvent.GetAggregateEvent();

        switch (aggregateEvent)
        {
            case ChannelCreatedEvent channelCreatedEvent:
                chatEventCacheHelper.Add(channelCreatedEvent);
                break;
        }

        // The update log entries written by the subscribers have this event as their source
        using var sourceScope = UpdateLogSourceContext.Begin(domainEvent.Metadata.EventId.Value);
        try
        {
            await ProcessCoreAsync(domainEvent, aggregateEvent, sourceScope, sw, maxMillSeconds, cancellationToken);
        }
        finally
        {
            // Started by DistributedDomainEventHandler, the redelivery skips the event until it ends
            UpdateOutboxInFlightTracker.End(sourceScope.EventId);
        }
    }

    private async Task ProcessCoreAsync(IDomainEvent domainEvent, IAggregateEvent aggregateEvent,
        UpdateLogSourceContext.Scope sourceScope, Stopwatch sw, int maxMillSeconds, CancellationToken cancellationToken)
    {
        try
        {
            await cachedReadModelUpdater.UpdateAsync([domainEvent], cancellationToken);
            await dispatchToEventSubscribers.DispatchToSynchronousSubscribersAsync([domainEvent],
                cancellationToken);
            await dispatchToEventSubscribers.DispatchToAsynchronousSubscribersAsync(domainEvent, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            UpdateLogSourceContext.ReportFailedWrite();
            return;
        }
        catch (Exception ex)
        {
            UpdateLogSourceContext.ReportFailedWrite();
            var requestInfo = (aggregateEvent as IHasRequestInfo)?.RequestInfo;
            if (ex.IsLogged())
            {
                // The subscriber that failed already logged the exception with its stack trace
                logger.DomainEventDispatchFailedAlreadyLogged(aggregateEvent.GetType().Name, sourceScope.EventId,
                    domainEvent.GetIdentity().Value, requestInfo?.UserId ?? 0, requestInfo?.ReqMsgId ?? 0);
            }
            else
            {
                logger.DomainEventDispatchFailed(ex, aggregateEvent.GetType().Name, sourceScope.EventId,
                    domainEvent.GetIdentity().Value, requestInfo?.UserId ?? 0, requestInfo?.ReqMsgId ?? 0);
            }
        }

        if (sourceScope.HasFailedWrites)
        {
            // Left in the outbox, it is delivered again
            logger.UpdateLogEntriesNotWritten(aggregateEvent.GetType().Name, sourceScope.EventId);
        }
        else
        {
            try
            {
                await updateOutboxStore.MarkHandledAsync(sourceScope.EventId, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.DomainEventDispatchFailed(ex, aggregateEvent.GetType().Name, sourceScope.EventId,
                    domainEvent.GetIdentity().Value, 0, 0);
            }
        }

        sw.Stop();

        if (sw.Elapsed.TotalMilliseconds > maxMillSeconds)
        {
            logger.SlowDomainEventDispatch(domainEvent.GetAggregateEvent().GetType().Name, (long)sw.Elapsed.TotalMilliseconds);
        }
    }
}