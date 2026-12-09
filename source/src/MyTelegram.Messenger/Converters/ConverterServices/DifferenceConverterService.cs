using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Converters.ConverterServices;

public class DifferenceConverterService(
    IChatConverterService chatConverterService,
    IUserConverterService userConverterService,
    IMessageConverterService messageConverterService) : IDifferenceConverterService, ITransientDependency
{
    public async Task<IChannelDifference> ToChannelDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output, bool isChannelMember, IList<IUpdate> updatesList,
        int updatesMaxPts = 0,
        bool resetLeftToFalse = false,
        int timeoutSeconds = 30)
    {
        var timeout = timeoutSeconds;
        if (output.MessageList.Count == 0 && updatesList.Count == 0)
        {
            return new TChannelDifferenceEmpty { Final = true, Pts = output.Pts, Timeout = timeout };
        }

        var maxPts = updatesMaxPts;
        if (output.MessageList.Count > 0)
        {
            var boxMaxPts = output.MessageList.Max(p => p.Pts);
            maxPts = Math.Max(updatesMaxPts, boxMaxPts);
        }

        var messageList = messageConverterService.ToMessageList(output.SelfUserId, output.MessageList, output.PollList, output.ChosenPollOptions);

        var channelList = chatConverterService.ToChannelList(request, output.ChannelList, output.PhotoList,
            output.ChannelMemberList, output.JoinedChannelIdList);
        var userList = await userConverterService.ToUserListAsync(request, output.UserList, output.PhotoList,
            output.ContactList);

        return new TChannelDifference
        {
            Final = output.Pts == maxPts,
            Pts = maxPts,
            Users = [.. userList],
            OtherUpdates = [.. updatesList],
            Timeout = timeout,
            Chats = [.. channelList],
            NewMessages = [.. messageList]
        };
    }

    public async Task<IChannelDifference> ToChannelDifferenceWithStateAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output,
        bool isChannelMember,
        IList<IUpdate> updatesList,
        int pts,
        bool isFinal,
        int timeoutSeconds = 30)
    {
        if (output.MessageList.Count == 0 && updatesList.Count == 0)
        {
            return new TChannelDifferenceEmpty { Final = true, Pts = pts, Timeout = timeoutSeconds };
        }

        var messageList = messageConverterService.ToMessageList(output.SelfUserId, output.MessageList, output.PollList, output.ChosenPollOptions);
        var channelList = chatConverterService.ToChannelList(request, output.ChannelList, output.PhotoList,
            output.ChannelMemberList, output.JoinedChannelIdList);
        var userList = await userConverterService.ToUserListAsync(request, output.UserList, output.PhotoList,
            output.ContactList);

        return new TChannelDifference
        {
            Final = isFinal,
            Pts = pts,
            Users = [.. userList],
            OtherUpdates = [.. updatesList],
            Timeout = timeoutSeconds,
            Chats = [.. channelList],
            NewMessages = [.. messageList]
        };
    }

    public async Task<IDifference> ToDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput peers,
        IReadOnlyList<IMessage> newMessages,
        IReadOnlyList<IUpdate> otherUpdates,
        TState state,
        bool isSlice)
    {
        var (userList, channelList) = await ToPeersAsync(request, peers);

        // Clients (tdlib) require the new messages in ascending order of message id
        var messages = newMessages.OrderBy(p => p.Id).ToList();

        if (isSlice)
        {
            return new TDifferenceSlice
            {
                Chats = [.. channelList],
                NewEncryptedMessages = [],
                NewMessages = [.. messages],
                OtherUpdates = [.. otherUpdates],
                Users = [.. userList],
                IntermediateState = state
            };
        }

        return new TDifference
        {
            Chats = [.. channelList],
            NewEncryptedMessages = [],
            NewMessages = [.. messages],
            OtherUpdates = [.. otherUpdates],
            Users = [.. userList],
            State = state
        };
    }

    public async Task<IChannelDifference> ToChannelDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput peers,
        IReadOnlyList<IMessage> newMessages,
        IReadOnlyList<IUpdate> otherUpdates,
        int pts,
        bool isFinal,
        int timeoutSeconds = 30)
    {
        var (userList, channelList) = await ToPeersAsync(request, peers);

        return new TChannelDifference
        {
            Final = isFinal,
            Pts = pts,
            Users = [.. userList],
            OtherUpdates = [.. otherUpdates],
            Timeout = timeoutSeconds,
            Chats = [.. channelList],
            NewMessages = [.. newMessages.OrderBy(p => p.Id)]
        };
    }

    private async Task<(IList<IUser> Users, IList<IChat> Chats)> ToPeersAsync(IRequestWithAccessHashKeyId request,
        GetMessageOutput peers)
    {
        var channelList = chatConverterService.ToChannelList(request, peers.ChannelList, peers.PhotoList,
            peers.ChannelMemberList, peers.JoinedChannelIdList);
        var userList = await userConverterService.ToUserListAsync(request, peers.UserList, peers.PhotoList,
            peers.ContactList);

        return ([.. userList], [.. channelList]);
    }

    public async Task<IDifference> ToDifferenceWithStateAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output,
        IList<IUpdate> updateList,
        TState state,
        bool isSlice)
    {
        var messageList = messageConverterService.ToMessageList(output.SelfUserId, output.MessageList, output.PollList,
            output.ChosenPollOptions);
        var userList = await userConverterService.ToUserListAsync(request, output.UserList, output.PhotoList,
            output.ContactList);
        var channelList = chatConverterService.ToChannelList(request, output.ChannelList, output.PhotoList,
            output.ChannelMemberList, output.JoinedChannelIdList);
        var newEncryptedMessages = Array.Empty<IEncryptedMessage>();

        if (isSlice)
        {
            return new TDifferenceSlice
            {
                Chats = [.. channelList],
                NewEncryptedMessages = [.. newEncryptedMessages],
                NewMessages = [.. messageList],
                OtherUpdates = [.. updateList],
                Users = [.. userList],
                IntermediateState = state
            };
        }

        return new TDifference
        {
            Chats = [.. channelList],
            NewEncryptedMessages = [.. newEncryptedMessages],
            NewMessages = [.. messageList],
            OtherUpdates = [.. updateList],
            Users = [.. userList],
            State = state
        };
    }
}