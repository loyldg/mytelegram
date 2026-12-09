using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class UserDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IEventBus eventBus,
    ILogger<UserDomainEventHandler> logger,
    IPhotoAppService photoAppService,
    ILayeredService<IPhotoConverter> photoLayeredConverter,
    ILayeredService<IAuthorizationConverter> layeredAuthorizationService,
    IUserConverterService userConverterService,
    IUpdateLogWriter updateLogWriter)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserCreatedEvent>,
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserProfileUpdatedEvent>,
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserNameUpdatedEvent>,
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserProfilePhotoChangedEvent>,
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserProfilePhotoUploadedEvent>
{
    public async Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        logger.UserCreated(domainEvent.AggregateEvent.UserId, domainEvent.AggregateEvent.PhoneNumber.MaskPhoneNumber());

        var userId = domainEvent.AggregateEvent.UserId;

        await eventBus.PublishAsync(new UserSignUpSuccessIntegrationEvent(
            domainEvent.AggregateEvent.RequestInfo.AuthKeyId,
            domainEvent.AggregateEvent.RequestInfo.PermAuthKeyId,
            userId));
        var user = await userConverterService.GetUserAsync(domainEvent.AggregateEvent.RequestInfo, userId);
        user.Self = true;
        // Fix the issue where a user is successfully created, but the ReadModel data is still being saved and hasn't finished yet.
        // When the Query server performs a query during this period, it returns an empty result, causing the client to display incorrect information.
        if (user.Deleted)
        {
            user.Deleted = false;
            user.FirstName = domainEvent.AggregateEvent.FirstName;
            user.LastName = domainEvent.AggregateEvent.LastName;
            user.Phone = domainEvent.AggregateEvent.PhoneNumber;
        }

        var r = layeredAuthorizationService.GetConverter(domainEvent.AggregateEvent.RequestInfo.Layer)
            .CreateAuthorization(user);
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            r,
            domainEvent.AggregateEvent.UserId);
    }

    public async Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserNameUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var userId = domainEvent.AggregateEvent.UserItem.UserId;
        if (userId == 0)
        {
            return;
        }
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        var user = await userConverterService.GetUserAsync(requestInfo, userId);

        await SendRpcMessageToClientAsync(requestInfo, user);
        await PushUserNameUpdateAsync(requestInfo, userId, user);
    }

    /// <summary>
    /// Notifies the owner's other sessions (and all of them when a business bot made the change)
    /// that the username changed, the requesting session already received the user in the rpc result.
    /// </summary>
    private Task PushUserNameUpdateAsync(RequestInfo requestInfo, long ownerUserId, IUser user)
    {
        if (user is not TUser tUser)
        {
            return Task.CompletedTask;
        }

        var usernames = tUser.Usernames;
        if (usernames == null)
        {
            usernames = [];
            if (!string.IsNullOrEmpty(tUser.Username))
            {
                usernames.Add(new TUsername { Active = true, Editable = true, Username = tUser.Username });
            }
        }

        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateUserName
            {
                UserId = ownerUserId,
                FirstName = tUser.FirstName ?? string.Empty,
                LastName = tUser.LastName ?? string.Empty,
                Usernames = usernames
            }),
            Users = [user],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };

        long? excludeAuthKeyId = ownerUserId == requestInfo.UserId && requestInfo.ReqMsgId != 0
            ? requestInfo.PermAuthKeyId
            : null;

        return PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(), updates, excludeAuthKeyId: excludeAuthKeyId);
    }

    public async Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserProfilePhotoChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var userId = domainEvent.AggregateEvent.UserId;
        var user = await userConverterService.GetUserAsync(domainEvent.AggregateEvent.RequestInfo, userId);
        var photoReadModel = await photoAppService.GetAsync(domainEvent.AggregateEvent.PhotoId);

        var photo = new MyTelegram.Schema.Photos.TPhoto
        {
            Photo = photoLayeredConverter.GetConverter(domainEvent.AggregateEvent.RequestInfo.Layer).ToPhoto(photoReadModel),
            Users = [user]
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, photo);
        await PushProfilePhotoUpdateAsync(domainEvent.AggregateEvent.RequestInfo, userId);
    }

    public async Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserProfilePhotoUploadedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var userId = domainEvent.AggregateEvent.UserId != 0
            ? domainEvent.AggregateEvent.UserId
            : domainEvent.AggregateEvent.RequestInfo.UserId;
        var user = await userConverterService.GetUserAsync(domainEvent.AggregateEvent.RequestInfo, userId);
        var photoReadModel = await photoAppService.GetAsync(domainEvent.AggregateEvent.PhotoId);

        var photo = new MyTelegram.Schema.Photos.TPhoto
        {
            Photo = photoLayeredConverter.GetConverter(domainEvent.AggregateEvent.RequestInfo.Layer).ToPhoto(photoReadModel),
            Users = [user]
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, photo);
        await PushProfilePhotoUpdateAsync(domainEvent.AggregateEvent.RequestInfo, userId);
    }

    public async Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserProfileUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var userId = domainEvent.AggregateEvent.UserId;
        var user = await userConverterService.GetUserAsync(domainEvent.AggregateEvent.RequestInfo, userId);
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, user, userId);
        await PushUserUpdateIfModifiedByBusinessBotAsync(domainEvent.AggregateEvent.RequestInfo, userId);
    }

    private Task PushUserUpdateIfModifiedByBusinessBotAsync(RequestInfo requestInfo, long ownerUserId)
    {
        if (ownerUserId == 0 || ownerUserId == requestInfo.UserId)
        {
            return Task.CompletedTask;
        }

        return PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(), CreateUserUpdates(ownerUserId));
    }

    /// <summary>
    /// Notifies the other sessions of the owner that the profile photo changed, the requesting session already
    /// received the photo in the rpc result.
    /// </summary>
    private Task PushProfilePhotoUpdateAsync(RequestInfo requestInfo, long ownerUserId)
    {
        if (ownerUserId == 0)
        {
            return Task.CompletedTask;
        }

        long? excludeAuthKeyId = ownerUserId == requestInfo.UserId && requestInfo.ReqMsgId != 0
            ? requestInfo.PermAuthKeyId
            : null;

        return PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(), CreateUserUpdates(ownerUserId),
            excludeAuthKeyId: excludeAuthKeyId);
    }

    private static TUpdates CreateUserUpdates(long userId)
    {
        return new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateUser { UserId = userId }),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };
    }

    private Task PushSelfUserUpdateAsync(RequestInfo requestInfo, long userId)
    {
        if (userId == 0)
        {
            return Task.CompletedTask;
        }

        var updates = new TUpdates
        {
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0,
            Updates = [new TUpdateUser { UserId = userId }]
        };

        return PushUpdatesToPeerAsync(userId.ToUserPeer(), updates,
            excludeAuthKeyId: GetExcludeAuthKeyId(requestInfo));
    }

    private static long? GetExcludeAuthKeyId(RequestInfo requestInfo)
    {
        return requestInfo.PermAuthKeyId == 0 ? null : requestInfo.PermAuthKeyId;
    }
}
