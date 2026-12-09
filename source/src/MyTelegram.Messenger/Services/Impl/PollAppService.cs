namespace MyTelegram.Messenger.Services.Impl;

public interface IPollAppService
{
    /// <summary>
    /// Gets the poll of a message, <paramref name="ownerPeerId"/> is the owner of the message copy, it is the user id for private chats and the channel id for channels
    /// </summary>
    Task<IPollReadModel> GetPollAsync(long ownerPeerId, long peerId, int msgId);
    Task<IPollReadModel> GetPollAsync(long selfUserId, Peer peer, int msgId);
    Task<TUpdateMessagePoll> GetUpdateMessagePollAsync(long ownerPeerId, long peerId, int msgId);
}

public class PollAppService(IQueryProcessor queryProcessor, IPollConverterService pollConverterService) : IPollAppService, ITransientDependency
{
    public async Task<IPollReadModel> GetPollAsync(long ownerPeerId, long peerId, int msgId)
    {
        var pollId = await queryProcessor.ProcessAsync(new GetPollIdByMessageIdQuery(peerId, msgId, ownerPeerId));
        if (pollId == null)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        var pollReadModel = await queryProcessor.ProcessAsync(new GetPollQuery(pollId!.Value));
        if (pollReadModel == null)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        return pollReadModel!;
    }

    public Task<IPollReadModel> GetPollAsync(long selfUserId, Peer peer, int msgId)
    {
        var ownerPeerId = peer.PeerType == PeerType.Channel ? peer.PeerId : selfUserId;

        return GetPollAsync(ownerPeerId, peer.PeerId, msgId);
    }

    public async Task<TUpdateMessagePoll> GetUpdateMessagePollAsync(long ownerPeerId, long peerId, int msgId)
    {
        var pollReadModel = await GetPollAsync(ownerPeerId, peerId, msgId);
        var pollResults = pollConverterService.ToPollResults(0, pollReadModel, []);
        pollResults.Min = true;

        return new TUpdateMessagePoll
        {
            PollId = pollReadModel.PollId,
            Poll = pollConverterService.ToPoll(pollReadModel),
            Results = pollResults
        };
    }
}
