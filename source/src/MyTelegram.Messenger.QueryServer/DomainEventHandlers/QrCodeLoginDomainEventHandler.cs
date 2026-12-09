using MyTelegram.Messenger.Services.Interfaces;
namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class QrCodeLoginDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IQueryProcessor queryProcessor,
    ILayeredService<IAuthorizationConverter> authorizationLayeredService,
    ICacheManager<QrCodeLoginCacheItem> qrCodeLoginCacheManager,
    IUserAppService userAppService,
    IUserConverterService userConverterService,
    IEventBus eventBus,
    ILogger<QrCodeLoginDomainEventHandler> logger,
    IUpdateLogWriter updateLogWriter)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<QrCodeAggregate, QrCodeId, QrCodeLoginTokenExportedEvent>,
        ISubscribeAsynchronousTo<QrCodeAggregate, QrCodeId, LoginTokenAcceptedEvent>,
        ISubscribeAsynchronousTo<QrCodeAggregate, QrCodeId, QrCodeLoginSuccessEvent>
{
    private const int AcceptedTokenCacheExpireSeconds = 60;
    private readonly IObjectMessageSender _objectMessageSender = objectMessageSender;

    public async Task HandleAsync(IDomainEvent<QrCodeAggregate, QrCodeId, LoginTokenAcceptedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        // Populate the distributed cache before pushing updateLoginToken so the waiting client's
        // second auth.exportLoginToken call can not race ahead of cache population
        var cacheKey = QrCodeLoginCacheItem.GetCacheKey(
            domainEvent.AggregateEvent.QrCodeLoginRequestPermAuthKeyId,
            domainEvent.AggregateEvent.QrCodeLoginRequestTempAuthKeyId);
        var cacheItem = new QrCodeLoginCacheItem(
            domainEvent.AggregateEvent.UserId,
            domainEvent.AggregateIdentity.Value);
        await qrCodeLoginCacheManager.SetAsync(cacheKey, cacheItem, AcceptedTokenCacheExpireSeconds);

        var deviceReadModel = await queryProcessor
            .ProcessAsync(new GetDeviceByAuthKeyIdQuery(domainEvent.AggregateEvent.QrCodeLoginRequestPermAuthKeyId), cancellationToken);

        Schema.IAuthorization authorization;
        if (deviceReadModel == null)
        {
            logger.QrLoginDeviceInfoNotFound(domainEvent.AggregateEvent.QrCodeLoginRequestPermAuthKeyId);
            var now = DateTime.UtcNow.ToTimestamp();
            authorization = new Schema.TAuthorization
            {
                DeviceModel = string.Empty,
                Platform = string.Empty,
                SystemVersion = string.Empty,
                AppName = string.Empty,
                AppVersion = string.Empty,
                DateCreated = now,
                DateActive = now,
                Ip = string.Empty,
                Country = string.Empty,
                Region = string.Empty
            };
        }
        else
        {
            authorization = authorizationLayeredService
                .GetConverter(domainEvent.AggregateEvent.RequestInfo.Layer)
                .ToAuthorization(deviceReadModel);
        }

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, authorization);

        var updateShortForLoginWithTokenRequestOwner =
            new TUpdateShort { Date = DateTime.UtcNow.ToTimestamp(), Update = new TUpdateLoginToken() };

        await _objectMessageSender
            .PushSessionMessageToAuthKeyIdAsync(domainEvent.AggregateEvent.QrCodeLoginRequestTempAuthKeyId,
                updateShortForLoginWithTokenRequestOwner);
    }

    public async Task HandleAsync(
        IDomainEvent<QrCodeAggregate, QrCodeId, QrCodeLoginTokenExportedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var r = new TLoginToken
        {
            Token = domainEvent.AggregateEvent.Token,
            Expires = domainEvent.AggregateEvent.ExpireDate
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, r);
    }

    public async Task HandleAsync(
        IDomainEvent<QrCodeAggregate, QrCodeId, QrCodeLoginSuccessEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        var userId = domainEvent.AggregateEvent.UserId;
        var userReadModel = await userAppService.GetAsync(userId);
        if (userReadModel == null)
        {
            await SendRpcMessageToClientAsync(requestInfo, RpcErrors.RpcErrors400.AuthTokenInvalid.ToRpcError());
            return;
        }

        await eventBus.PublishAsync(new UserSignInSuccessEvent(
            requestInfo.ReqMsgId,
            requestInfo.AuthKeyId,
            requestInfo.PermAuthKeyId,
            userId,
            PasswordState.None));

        var user = await userConverterService.GetUserAsync(requestInfo, userId);
        var r = new TLoginTokenSuccess
        {
            Authorization = authorizationLayeredService.GetConverter(requestInfo.Layer).CreateAuthorization(user)
        };

        await _objectMessageSender.SendRpcMessageToClientAsync(
            requestInfo,
            r,
            requestInfo.AuthKeyId,
            requestInfo.PermAuthKeyId,
            userId);
    }
}
