using MyTelegram.Messenger.Services.Interfaces;
namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class DialogDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IDialogFilterConverterService dialogFilterConverterService, IUpdateLogWriter updateLogWriter)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, DialogPinChangedEvent>,
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, DraftSavedEvent>,
        ISubscribeAsynchronousTo<DialogFilterAggregate, DialogFilterId, DialogFilterUpdatedEvent>,
        ISubscribeAsynchronousTo<DialogFilterAggregate, DialogFilterId, DialogFilterDeletedEvent>,
        ISubscribeAsynchronousTo<EditPeerFoldersSaga, EditPeerFoldersSagaId, EditPeerFoldersCompletedSagaEvent>
{
    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, DialogPinChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo,
            new TBoolTrue(),
            aggregateEvent.OwnerPeerId);

        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdateDialogPinned
                {
                    Pinned = aggregateEvent.Pinned,
                    Peer = new TDialogPeer { Peer = aggregateEvent.ToPeer.ToPeer() }
                }
            ],
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await PushUpdatesToPeerAsync(
            aggregateEvent.OwnerPeerId.ToUserPeer(),
            updates,
            excludeAuthKeyId: GetExcludeAuthKeyId(aggregateEvent.RequestInfo));
    }

    public Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, DraftSavedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var ownerUserId = aggregateEvent.OwnerPeerId != 0
            ? aggregateEvent.OwnerPeerId
            : aggregateEvent.RequestInfo.UserId;
        if (ownerUserId == 0 || aggregateEvent.Peer == null)
        {
            return Task.CompletedTask;
        }

        var draft = aggregateEvent.Draft;
        var updateDraft = new TUpdateDraftMessage
        {
            Peer = aggregateEvent.Peer.ToPeer(),
            TopMsgId = aggregateEvent.TopicId,
            Draft = new TDraftMessage
            {
                NoWebpage = draft.NoWebpage,
                InvertMedia = draft.InvertMedia,
                Message = draft.Message,
                Date = draft.Date,
                Entities = draft.Entities2 != null ? new TVector<IMessageEntity>(draft.Entities2) : null,
                ReplyTo = draft.ReplyTo,
                Effect = draft.Effect,
                Media = draft.Media2
            }
        };

        var updates = new TUpdates
        {
            Updates = [updateDraft],
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        return PushUpdatesToPeerAsync(
            ownerUserId.ToUserPeer(),
            updates,
            excludeAuthKeyId: GetExcludeAuthKeyId(aggregateEvent.RequestInfo));
    }

    public async Task HandleAsync(IDomainEvent<DialogFilterAggregate, DialogFilterId, DialogFilterUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyDialogFilterUpdatedAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.Filter.Id,
            domainEvent.AggregateEvent.Filter);
    }

    public async Task HandleAsync(IDomainEvent<DialogFilterAggregate, DialogFilterId, DialogFilterDeletedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyDialogFilterUpdatedAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.FilterId,
            null);
    }

    private async Task NotifyDialogFilterUpdatedAsync(RequestInfo requestInfo,
        int filterId,
        DialogFilter? dialogFilter)
    {
        IDialogFilter? filter = dialogFilterConverterService.ToDialogFilter(dialogFilter);

        var updates = new TUpdateShort
        {
            Update = new TUpdateDialogFilter
            {
                Filter = filter,
                Id = filterId,
            },
            Date = DateTime.UtcNow.ToTimestamp(),
        };

        await PushMessageToPeerAsync(new Peer(PeerType.User, requestInfo.UserId), updates, requestInfo.AuthKeyId);
    }

    public Task HandleAsync(IDomainEvent<EditPeerFoldersSaga, EditPeerFoldersSagaId, EditPeerFoldersCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        var folderPeers = new TVector<IFolderPeer>(domainEvent.AggregateEvent.FolderPeers.Select(p => new TFolderPeer
        {
            FolderId = p.FolderId,
            Peer = p.Peer.ToPeer()
        }));

        var updateFolderPeers = new TUpdateFolderPeers
        {
            FolderPeers = folderPeers,
            Pts = domainEvent.AggregateEvent.Pts,
            PtsCount = domainEvent.AggregateEvent.PtsCount
        };

        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(updateFolderPeers),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
        };

        return ReplyRpcMessageAndNotifySelfOtherDevicesAsync(
            domainEvent.AggregateEvent.RequestInfo,
            updates,
            pts: domainEvent.AggregateEvent.Pts);
    }
}
