namespace MyTelegram.Domain.Sagas.Events;

/// <summary>
/// A source message was read and converted to the message that is sent to the target peer.
/// </summary>
/// <param name="item">The message sent to the target peer, the message id is allocated when all messages are ready</param>
/// <param name="index">The index of the source message in the request</param>
public class ForwardSingleMessageSuccessSagaEvent(SendMessageItem item, int index) : AggregateEvent<ForwardMessageSaga, ForwardMessageSagaId>
{
    public SendMessageItem Item { get; } = item;
    public int Index { get; } = index;
}
