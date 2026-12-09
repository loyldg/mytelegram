using MyTelegram.Schema;
using System.Diagnostics.CodeAnalysis;

namespace MyTelegram.Services.Extensions;

public static class Extension
{
    public static IPhoneCallProtocol ToPhoneCallProtocol(this PhoneCallProtocol source)
    {
        return new TPhoneCallProtocol
        {
            LibraryVersions = new TVector<string>(source.LibraryVersions),
            MaxLayer = source.MaxLayer,
            MinLayer = source.MinLayer,
            UdpP2p = source.UdpP2P,
            UdpReflector = source.UdpReflector
        };
    }

    public static IInputPeer ToInputPeer(this InputPeer source)
    {
        switch (source.Peer.PeerType)
        {
            case PeerType.Empty:
            case PeerType.Self:
            case PeerType.User:
                return new TInputPeerUser { AccessHash = source.AccessHash, UserId = source.Peer.PeerId };
            case PeerType.Chat:
                return new TInputPeerChat { ChatId = source.Peer.PeerId };
            case PeerType.Channel:
                return new TInputPeerChannel { AccessHash = source.AccessHash, ChannelId = source.Peer.PeerId };
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public static IChatAdminRights? ToChatAdminRights(this ChatAdminRights? source)
    {
        if (source == null)
        {
            return null;
        }

        return new TChatAdminRights
        {
            ChangeInfo = source.ChangeInfo,
            PostMessages = source.PostMessages,
            EditMessages = source.EditMessages,
            DeleteMessages = source.DeleteMessages,
            BanUsers = source.BanUsers,
            InviteUsers = source.InviteUsers,
            PinMessages = source.PinMessages,
            AddAdmins = source.AddAdmins,
            Anonymous = source.Anonymous,
            ManageCall = source.ManageCall,
            Other = source.Other,
            ManageTopics = source.ManageTopics,
            PostStories = source.PostStories,
            EditStories = source.EditStories,
            DeleteStories = source.DeleteStories,
            ManageRanks = source.ManageRanks,
            ManageDirectMessages = source.ManageDirectMessages,
            ManageLinkedPeers = source.ManageLinkedPeers
        };
    }

    public static IChatBannedRights? ToChatBannedRights(this ChatBannedRights? source)
    {
        if (source == null)
        {
            return null;
        }

        return new TChatBannedRights
        {
            ViewMessages = source.ViewMessages,
            SendMessages = source.SendMessages,
            SendMedia = source.SendMedia,
            SendStickers = source.SendStickers,
            SendGifs = source.SendGifs,
            SendGames = source.SendGames,
            SendInline = source.SendInline,
            EmbedLinks = source.EmbedLinks,
            SendPolls = source.SendPolls,
            ChangeInfo = source.ChangeInfo,
            InviteUsers = source.InviteUsers,
            PinMessages = source.PinMessages,
            ManageTopics = source.ManageTopics,
            SendPhotos = source.SendPhotos,
            SendVideos = source.SendVideos,
            SendRoundvideos = source.SendRoundVideos,
            SendAudios = source.SendAudios,
            SendVoices = source.SendVoices,
            SendDocs = source.SendDocs,
            SendPlain = source.SendPlain,
            EditRank = source.EditRank,
            ManageLinkedPeers = source.ManageLinkedPeers,
            UntilDate = source.UntilDate
        };
    }

    public static TRpcError ToRpcError(this RpcError rpcError)
    {
        return new TRpcError
        {
            ErrorCode = rpcError.ErrorCode,
            ErrorMessage = rpcError.Message
        };
    }

    public static TRpcError ToRpcError(this RpcError rpcError, int xToReplace)
    {
        return new TRpcError
        {
            ErrorCode = rpcError.ErrorCode,
            ErrorMessage = string.Format(rpcError.Message, xToReplace)
        };
    }

    public static Peer ToChannelPeer(this IInputChannel channel)
    {
        if (channel is TInputChannel inputChannel)
        {
            return new Peer(PeerType.Channel, inputChannel.ChannelId/*, inputChannel.AccessHash*/);
        }

        RpcErrors.RpcErrors400.ChannelIdInvalid.ThrowRpcError();
        return null!;
    }

    public static IMessageReplyHeader? ToMessageReplyHeader(this IInputReplyTo? inputReplyTo)
    {
        return inputReplyTo switch
        {
            TInputReplyToMessage inputReplyToMessage => new TMessageReplyHeader
            {
                ForumTopic = inputReplyToMessage.TopMsgId.HasValue,
                Quote = !string.IsNullOrEmpty(inputReplyToMessage.QuoteText),
                QuoteEntities = inputReplyToMessage.QuoteEntities,
                QuoteText = inputReplyToMessage.QuoteText,
                ReplyToMsgId = inputReplyToMessage.ReplyToMsgId,
                ReplyToTopId = inputReplyToMessage.TopMsgId,
                ReplyToPeerId = inputReplyToMessage.ReplyToPeerId?.ToPeer().ToPeer(),
                TodoItemId = inputReplyToMessage.TodoItemId,
                PollOption = inputReplyToMessage.PollOption
            },
            TInputReplyToStory inputReplyToStory => new TMessageReplyStoryHeader
            {
                StoryId = inputReplyToStory.StoryId,
                Peer = inputReplyToStory.Peer.ToPeer().ToPeer()
            },
            _ => null
        };
    }

    public static IPeerColor? ToPeerColor(this PeerColor? peerColor)
    {
        if (peerColor == null || (!peerColor.Color.HasValue && !peerColor.BackgroundEmojiId.HasValue))
        {
            return default;
        }

        return new TPeerColor
        {
            Color = peerColor.Color,
            BackgroundEmojiId = peerColor.BackgroundEmojiId
        };
    }
    public static RequestInfo ToRequestInfo(this IRequestInput requestInput)
    {
        return new RequestInfo(
            requestInput.ConnectionId,
            requestInput.SessionId,
            requestInput.ReqMsgId,
            requestInput.UserId,
            requestInput.AccessHashKeyId,
            requestInput.AuthKeyId,
            requestInput.PermAuthKeyId,
            requestInput.RequestId,
            requestInput.Layer,
            requestInput.Date,
            requestInput.DeviceType,
            InvokeAfterMsgId: requestInput.InvokeAfterMsgId,
            RegisterIp: requestInput.ClientIp
            );
    }

    public static TRpcError ToRpcError(this string rpcErrorMessage, int rpcCode = 400)
    {
        return new TRpcError
        {
            ErrorCode = rpcCode,
            ErrorMessage = rpcErrorMessage
        };
    }
}