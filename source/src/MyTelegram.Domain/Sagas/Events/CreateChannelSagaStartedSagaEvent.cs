namespace MyTelegram.Domain.Sagas.Events;

public class CreateChannelSagaStartedSagaEvent(
    RequestInfo requestInfo,
    long channelId,
    string title,
    bool broadcast,
    long randomId,
    bool autoCreateFromChat,
    List<long> memberUserIds
    )
    : AggregateEvent<CreateChannelSaga, CreateChannelSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long ChannelId { get; } = channelId;
    public string Title { get; } = title;
    public bool Broadcast { get; } = broadcast;
    public long RandomId { get; } = randomId;
    public bool AutoCreateFromChat { get; } = autoCreateFromChat;
    public List<long> MemberUserIds { get; } = memberUserIds;
}