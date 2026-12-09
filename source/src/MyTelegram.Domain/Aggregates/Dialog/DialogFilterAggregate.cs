namespace MyTelegram.Domain.Aggregates.Dialog;

[EnableAutoGeneration]
public class DialogFilterAggregate : MyInMemorySnapshotAggregateRoot<DialogFilterAggregate, DialogFilterId, DialogFolderSnapshot>
{
    private readonly DialogFilterState _state = new();
    public DialogFilterAggregate(DialogFilterId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void UpdateDialogFolderOrder(RequestInfo requestInfo, long ownerUserId, int folderId, int newOrder)
    {
        // Read models are updated asynchronously and may receive this event before the previous DialogFilterUpdatedEvent,
        // so the event carries the current filter to keep the read model complete in either order
        var filter = _state.Filter;
        Emit(new DialogFolderOrderUpdatedEvent(requestInfo, ownerUserId, folderId, newOrder, filter));
    }

    public void CreateDialogFolder(RequestInfo requestInfo, long ownerUserId, DialogFilter filter, bool isShareableFolder, string importedFromSlug)
    {
        //Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new DialogFolderCreatedEvent(requestInfo, ownerUserId, filter, isShareableFolder, importedFromSlug));
    }

    public void UpdateDialogFilter(RequestInfo requestInfo, long ownerUserId, DialogFilter filter)
    {
        Emit(new DialogFilterUpdatedEvent(requestInfo, ownerUserId, filter));
    }

    public void DeleteDialogFilter(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.FilterIdInvalid.ThrowRpcError();
        }

        // Events created before FolderId was applied from DialogFilterUpdatedEvent only carry the id in the filter
        var filterId = _state.Filter?.Id ?? _state.FolderId;
        Emit(new DialogFilterDeletedEvent(requestInfo, filterId));
    }

    public void HideChatlistUpdates(RequestInfo requestInfo, List<long> hiddenPeerIds)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.FilterIdInvalid.ThrowRpcError();
        }

        Emit(new ChatlistUpdatesHiddenEvent(requestInfo, hiddenPeerIds));
    }

    protected override Task<DialogFolderSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new DialogFolderSnapshot(_state.FolderId, _state.OwnerUserId, _state.Filter,
            _state.IsShareableFolder, _state.Order));
    }

    protected override Task LoadSnapshotAsync(DialogFolderSnapshot snapshot, ISnapshotMetadata metadata, CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);

        return Task.CompletedTask;
    }
}

public record DialogFolderSnapshot(int FolderId, long OwnerUserId, DialogFilter? Filter, bool IsSharedFolder, int Order) : ISnapshot;