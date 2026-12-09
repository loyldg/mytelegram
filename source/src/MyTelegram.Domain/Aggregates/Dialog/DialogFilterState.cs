namespace MyTelegram.Domain.Aggregates.Dialog;

public class DialogFilterState : AggregateState<DialogFilterAggregate, DialogFilterId, DialogFilterState>,
    IApply<DialogFilterUpdatedEvent>,
    IApply<DialogFilterDeletedEvent>,
    IApply<DialogFolderCreatedEvent>,
    IApply<DialogFolderOrderUpdatedEvent>,
    IApply<ChatlistUpdatesHiddenEvent>
{
    public int FolderId { get; private set; }
    public long OwnerUserId { get; private set; }
    public DialogFilter? Filter { get; private set; }
    public bool IsDeleted => Filter == null;
    public bool IsShareableFolder { get; set; }
    public int Order { get; private set; }
    public void Apply(DialogFilterUpdatedEvent aggregateEvent)
    {
        FolderId = aggregateEvent.Filter.Id;
        OwnerUserId = aggregateEvent.OwnerUserId;
        Filter = aggregateEvent.Filter;
    }

    public void Apply(DialogFilterDeletedEvent aggregateEvent)
    {
        Filter = null;
    }

    public void Apply(DialogFolderCreatedEvent aggregateEvent)
    {
        Filter = aggregateEvent.Filter;
        OwnerUserId = aggregateEvent.OwnerUserId;
        FolderId = aggregateEvent.Filter.Id;
        IsShareableFolder = aggregateEvent.IsShareableFolder;
    }

    public void LoadSnapshot(DialogFolderSnapshot snapshot)
    {
        FolderId = snapshot.FolderId;
        OwnerUserId = snapshot.OwnerUserId;
        Filter = snapshot.Filter;
        IsShareableFolder = snapshot.IsSharedFolder;
        Order = snapshot.Order;
    }

    public void Apply(DialogFolderOrderUpdatedEvent aggregateEvent)
    {
        OwnerUserId = aggregateEvent.OwnerUserId;
        FolderId = aggregateEvent.FolderId;
        Order = aggregateEvent.NewOrder;
    }

    public void Apply(ChatlistUpdatesHiddenEvent aggregateEvent)
    {
    }
}
