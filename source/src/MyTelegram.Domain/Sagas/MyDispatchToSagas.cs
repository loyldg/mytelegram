using System.Collections.Concurrent;

namespace MyTelegram.Domain.Sagas;

public class MyDispatchToSagas(
    ILogger<MyDispatchToSagas> logger,
    IServiceProvider serviceProvider,
    ISagaStore sagaStore,
    ISagaDefinitionService sagaDefinitionService,
    ISagaErrorHandler sagaErrorHandler,
    ISagaUpdateResilienceStrategy sagaUpdateLog,
    Func<Type, ISagaErrorHandler> sagaErrorHandlerFactory,
    IInMemorySagaStore inMemorySagaStore)
    : IDispatchToSagas
{
    private static readonly ConcurrentDictionary<(Type AggregateType, Type IdentityType, Type EventType, Type SagaType), Type> SagaUpdaterTypeCache = new();
    public async Task ProcessAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            await ProcessAsync(
                    domainEvent,
                    cancellationToken)
         ;
        }
    }

    private async Task ProcessAsync(
        IDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var sagaTypeDetails = sagaDefinitionService.GetSagaDetails(domainEvent.EventType);

        if (logger.IsEnabled(LogLevel.Trace))
        {
            logger.SagaTypesResolved(domainEvent.EventType,
                string.Join(", ", sagaTypeDetails.Select(d => d.SagaType.PrettyPrint())));
        }

        foreach (var details in sagaTypeDetails)
        {
            var locator = (ISagaLocator)serviceProvider.GetRequiredService(details.SagaLocatorType);
            var sagaId = await locator.LocateSagaAsync(domainEvent, cancellationToken);

            if (sagaId == null)
            {
                logger.SagaNotLocated(details.SagaLocatorType);
                continue;
            }

            await ProcessSagaAsync(domainEvent, sagaId, details, cancellationToken);
        }
    }

    private async Task ProcessSagaAsync(
        IDomainEvent domainEvent,
        ISagaId sagaId,
        SagaDetails details,
        CancellationToken cancellationToken)
    {
        try
        {
            logger.SagaLoading(details.SagaType, sagaId);

            if (typeof(IInMemorySaga).IsAssignableFrom(details.SagaType))
            {
                await inMemorySagaStore.UpdateAsync(
                        sagaId,
                        details.SagaType,
                        domainEvent.Metadata.EventId,
                        (s,
                            c) => UpdateSagaAsync(s, domainEvent, details, c),
                        cancellationToken)
             ;
            }
            else
            {
                await sagaStore.UpdateAsync(
                        sagaId,
                        details.SagaType,
                        domainEvent.Metadata.EventId,
                        (s,
                            c) => UpdateSagaAsync(s, domainEvent, details, c),
                        cancellationToken)
             ;
            }
        }
        catch (Exception e)
        {
            // Search for a specific SagaErrorHandler<Saga> based on saga type
            ISagaErrorHandler specificSagaErrorHandler = sagaErrorHandlerFactory(details.SagaType);

            bool handled = specificSagaErrorHandler != null ?
                await specificSagaErrorHandler.HandleAsync(sagaId, details, e, cancellationToken).ConfigureAwait(false) :
                await sagaErrorHandler.HandleAsync(sagaId, details, e, cancellationToken);

            if (handled)
            {
                return;
            }

            var requestInfo = (domainEvent.GetAggregateEvent() as IHasRequestInfo)?.RequestInfo;
            logger.SagaDomainEventProcessingFailed(e, details.SagaType, sagaId.Value, domainEvent.EventType,
                domainEvent.Metadata.EventId.Value, domainEvent.GetIdentity().Value, requestInfo?.UserId ?? 0,
                requestInfo?.ReqMsgId ?? 0);
            e.MarkAsLogged();
            throw;
        }
    }

    private async Task UpdateSagaAsync(
        ISaga saga,
        IDomainEvent domainEvent,
        SagaDetails details,
        CancellationToken cancellationToken)
    {
        if (saga.State == SagaState.Completed)
        {
            logger.SagaCompletedSkipped(details.SagaType, domainEvent.EventType);
            return;
        }

        if (saga.State == SagaState.New && !details.IsStartedBy(domainEvent.EventType))
        {
            logger.SagaNotStartedSkipped(details.SagaType, domainEvent.EventType);
            return;
        }

        var sagaUpdaterType = SagaUpdaterTypeCache.GetOrAdd(
            (domainEvent.AggregateType, domainEvent.IdentityType, domainEvent.EventType, details.SagaType),
            static key => typeof(ISagaUpdater<,,,>).MakeGenericType(key.AggregateType, key.IdentityType, key.EventType, key.SagaType));
        var sagaUpdater = (ISagaUpdater)serviceProvider.GetRequiredService(sagaUpdaterType);

        await sagaUpdateLog.BeforeUpdateAsync(
                saga,
                domainEvent,
                details,
                cancellationToken)
     ;
        try
        {
            await sagaUpdater.ProcessAsync(
                    saga,
                    domainEvent,
                    SagaContext.Empty,
                    cancellationToken)
         ;
            await sagaUpdateLog.UpdateSucceededAsync(
                    saga,
                    domainEvent,
                    details,
                    cancellationToken)
         ;
        }
        catch (Exception e)
        {
            if (!await sagaUpdateLog.HandleUpdateFailedAsync(
                        saga,
                        domainEvent,
                        details,
                        e,
                        cancellationToken)
                    .ConfigureAwait(false))
            {
                throw;
            }
        }
    }
}