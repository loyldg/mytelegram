namespace MyTelegram.Messenger.Services;

public class GetDialogOutput(
    long selfUserId,
    IReadOnlyCollection<IDialogReadModel> dialogList,
    IReadOnlyCollection<IMessageReadModel> messageList,
    IReadOnlyCollection<IUserReadModel> userList,
    IReadOnlyCollection<IPhotoReadModel> photoList,
    IReadOnlyCollection<IChannelReadModel> channelList,
    IReadOnlyCollection<IContactReadModel> contactList,
    IReadOnlyCollection<IChannelMemberReadModel> channelMemberList,
    IReadOnlyCollection<IPollReadModel>? pollList,
    IReadOnlyCollection<IPollAnswerVoterReadModel>? chosenPollOptions,
    int limit,
    int totalCount
    )
{
    public int CachedPts { get; set; }
    public IReadOnlyCollection<IChannelReadModel> ChannelList { get; set; } = channelList;
    public IReadOnlyCollection<IChannelMemberReadModel> ChannelMemberList { get; set; } = channelMemberList;
    public IReadOnlyCollection<IPollReadModel>? PollList { get; } = pollList;
    public IReadOnlyCollection<IPollAnswerVoterReadModel>? ChosenPollOptions { get; } = chosenPollOptions;
    public int Limit { get; } = limit;
    public int TotalCount { get; } = totalCount;
    public IReadOnlyCollection<IContactReadModel> ContactList { get; } = contactList;

    public IReadOnlyCollection<IDialogReadModel> DialogList { get; set; } = dialogList;
    public IReadOnlyCollection<IMessageReadModel> MessageList { get; set; } = messageList;
    public long SelfUserId { get; set; } = selfUserId;

    public IReadOnlyCollection<IUserReadModel> UserList { get; set; } = userList;

    public IReadOnlyCollection<IPhotoReadModel> PhotoList { get; set; } = photoList;
}