namespace MyTelegram.Domain.Aggregates.Dialog;

/// <summary>
/// The owner sent the first message in a private chat, emitted by <see cref="DialogAggregate.UpdateDialog"/>
/// together with <see cref="DialogUpdatedEvent"/>.
/// Declared by hand because the source generator only creates one event per aggregate method.
/// </summary>
public class DialogFirstOutgoingMessageSentEvent(
    long ownerPeerId,
    Peer toPeer)
    : AggregateEvent<DialogAggregate, DialogId>
{
    public long OwnerPeerId { get; } = ownerPeerId;
    public Peer ToPeer { get; } = toPeer;
}
