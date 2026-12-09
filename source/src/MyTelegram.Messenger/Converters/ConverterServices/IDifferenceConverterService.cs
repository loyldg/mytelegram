using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IDifferenceConverterService
{
    Task<IChannelDifference> ToChannelDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output,
        bool isChannelMember,
        IList<IUpdate> updatesList,
        int updatesMaxPts = 0,
        bool resetLeftToFalse = false,
        int timeoutSeconds = 30
    );

    /// <summary>
    /// Builds updates.difference/updates.differenceSlice with a state computed by the caller
    /// </summary>
    Task<IDifference> ToDifferenceWithStateAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output,
        IList<IUpdate> updateList,
        TState state,
        bool isSlice);

    /// <summary>
    /// Builds updates.difference/updates.differenceSlice from messages taken from the update log,
    /// <paramref name="peers"/> provides the users and chats.
    /// </summary>
    Task<IDifference> ToDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput peers,
        IReadOnlyList<IMessage> newMessages,
        IReadOnlyList<IUpdate> otherUpdates,
        TState state,
        bool isSlice);

    /// <summary>
    /// Builds updates.channelDifference from messages taken from the update log,
    /// <paramref name="peers"/> provides the users and chats.
    /// </summary>
    Task<IChannelDifference> ToChannelDifferenceAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput peers,
        IReadOnlyList<IMessage> newMessages,
        IReadOnlyList<IUpdate> otherUpdates,
        int pts,
        bool isFinal,
        int timeoutSeconds = 30);

    /// <summary>
    /// Builds updates.channelDifference/updates.channelDifferenceEmpty with the pts and final flag computed by the caller
    /// </summary>
    Task<IChannelDifference> ToChannelDifferenceWithStateAsync(
        IRequestWithAccessHashKeyId request,
        GetMessageOutput output,
        bool isChannelMember,
        IList<IUpdate> updatesList,
        int pts,
        bool isFinal,
        int timeoutSeconds = 30);
}