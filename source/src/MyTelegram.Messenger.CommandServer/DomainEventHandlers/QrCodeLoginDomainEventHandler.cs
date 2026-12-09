namespace MyTelegram.Messenger.CommandServer.DomainEventHandlers;

public class QrCodeLoginDomainEventHandler(ICacheManager<QrCodeLoginCacheItem> cacheManager) : ISubscribeAsynchronousTo<QrCodeAggregate, QrCodeId, LoginTokenAcceptedEvent>
{
    private const int AcceptedTokenCacheExpireSeconds = 60;

    public async Task HandleAsync(IDomainEvent<QrCodeAggregate, QrCodeId, LoginTokenAcceptedEvent> domainEvent, CancellationToken cancellationToken)
    {
        var cacheKey = QrCodeLoginCacheItem.GetCacheKey(
            domainEvent.AggregateEvent.QrCodeLoginRequestPermAuthKeyId,
            domainEvent.AggregateEvent.QrCodeLoginRequestTempAuthKeyId);
        var cacheItem = new QrCodeLoginCacheItem(
            domainEvent.AggregateEvent.UserId,
            domainEvent.AggregateIdentity.Value);
        await cacheManager.SetAsync(cacheKey, cacheItem, AcceptedTokenCacheExpireSeconds);
    }
}