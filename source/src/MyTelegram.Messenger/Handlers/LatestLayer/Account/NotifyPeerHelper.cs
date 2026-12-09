namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

internal static class NotifyPeerHelper
{
    public static async Task<(PeerNotifyType PeerNotifyType, Peer? ToPeer, int? TopicId)> ResolveAndValidateAsync(
        IRequestInput input,
        IInputNotifyPeer notifyPeer,
        IChannelAppService channelAppService,
        IUserAppService userAppService)
    {
        var peerNotifyType = PeerNotifyType.Unknown;
        Peer? toPeer = null;
        int? topicId = null;

        switch (notifyPeer)
        {
            case TInputNotifyBroadcasts:
                peerNotifyType = PeerNotifyType.Broadcasts;
                break;
            case TInputNotifyChats:
                peerNotifyType = PeerNotifyType.Chats;
                break;
            case TInputNotifyUsers:
                peerNotifyType = PeerNotifyType.Users;
                break;
            case TInputNotifyForumTopic inputNotifyForumTopic:
                peerNotifyType = PeerNotifyType.ForumTopic;
                toPeer = inputNotifyForumTopic.Peer.ToPeer(input.UserId);
                topicId = inputNotifyForumTopic.TopMsgId;
                break;
            case TInputNotifyPeer inputNotifyPeer:
                peerNotifyType = PeerNotifyType.Peer;
                toPeer = inputNotifyPeer.Peer.ToPeer(input.UserId);
                break;
            case TInputNotifyCommunity inputNotifyCommunity:
                peerNotifyType = PeerNotifyType.Community;
                if (inputNotifyCommunity.Community is TInputChannel inputChannel)
                {
                    toPeer = inputChannel.ChannelId.ToChannelPeer();
                }
                break;
        }

        if (peerNotifyType == PeerNotifyType.Unknown)
        {
            RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
        }

        if (peerNotifyType is PeerNotifyType.Peer or PeerNotifyType.ForumTopic or PeerNotifyType.Community)
        {
            if (toPeer == null || toPeer.PeerType == PeerType.Empty || toPeer.PeerId == 0)
            {
                RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
            }

            if (peerNotifyType == PeerNotifyType.ForumTopic && topicId is not > 0)
            {
                RpcErrors.RpcErrors400.MsgIdInvalid.ThrowRpcError();
            }

            switch (toPeer!.PeerType)
            {
                case PeerType.Channel:
                {
                    var channelReadModel = await channelAppService.GetAsync(toPeer.PeerId, false);
                    if (channelReadModel == null!)
                    {
                        RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
                    }

                    await channelAppService.SendRpcErrorIfNotChannelMemberAsync(input, channelReadModel!);
                    break;
                }
                case PeerType.User:
                {
                    var userReadModel = await userAppService.GetAsync(toPeer.PeerId, false);
                    if (userReadModel == null!)
                    {
                        RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
                    }
                    break;
                }
            }
        }

        return (peerNotifyType, toPeer, topicId);
    }

    public static INotifyPeer ToNotifyPeer(PeerNotifyType peerNotifyType, long toPeerId, int? topicId)
    {
        return peerNotifyType switch
        {
            PeerNotifyType.Broadcasts => new TNotifyBroadcasts(),
            PeerNotifyType.Chats => new TNotifyChats(),
            PeerNotifyType.Users => new TNotifyUsers(),
            PeerNotifyType.ForumTopic => new TNotifyForumTopic
            {
                Peer = toPeerId.ToPeer().ToPeer(),
                TopMsgId = topicId ?? 0
            },
            PeerNotifyType.Community => new TNotifyCommunity
            {
                CommunityId = toPeerId
            },
            _ => new TNotifyPeer
            {
                Peer = toPeerId.ToPeer().ToPeer()
            }
        };
    }
}
