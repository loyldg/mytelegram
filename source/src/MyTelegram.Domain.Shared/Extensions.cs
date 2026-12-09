// ReSharper disable once CheckNamespace

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace MyTelegram;

public static class Extensions
{
    public static Peer ToPeer(this IInputPeer peer,
        long selfUserId = 0)
    {
        PeerType peerType;
        long peerId;
        //long accessHash = 0;

        switch (peer)
        {
            case TInputPeerChannel inputPeerChannel:
                peerType = PeerType.Channel;
                peerId = inputPeerChannel.ChannelId;
                //accessHash = inputPeerChannel.AccessHash;
                //case TInputPeerChannelFromMessage inputPeerChannelFromMessage:
                //    peerType = PeerType.Channel;
                //    peerId = inputPeerChannelFromMessage.ChannelId;

                break;
            case TInputPeerChat inputPeerChat:
                peerType = PeerType.Chat;
                peerId = inputPeerChat.ChatId;
                break;
            case TInputPeerEmpty:
                peerType = PeerType.Empty;
                peerId = selfUserId;
                break;
            case TInputPeerSelf:
                peerType = PeerType.Self;
                peerId = selfUserId;
                break;
            case TInputPeerUser inputPeerUser:
                peerType = PeerType.User;
                peerId = inputPeerUser.UserId;
                //accessHash = inputPeerUser.AccessHash;
                break;
            case TInputPeerUserFromMessage inputPeerUserFromMessage:
                peerType = PeerType.User;
                peerId = inputPeerUserFromMessage.UserId;

                break;
            default:
                throw new NotSupportedException(peer.GetType().Name);
        }

        if (peerType == PeerType.User && peerId == selfUserId)
        {
            peerType = PeerType.Self;
        }

        return new Peer(peerType, peerId/*, accessHash*/);
    }

    public static Peer ToPeer(this IInputUser userPeer,
        long selfUserId)
    {
        var peerId = 0L;
        var peerType = PeerType.User;
        //var accessHash = 0L;
        switch (userPeer)
        {
            case TInputUser inputUser:
                peerId = inputUser.UserId;
                //accessHash = inputUser.AccessHash;
                break;
            case TInputUserEmpty:
                break;
            case TInputUserFromMessage inputUserFromMessage:
                peerId = inputUserFromMessage.UserId;

                break;
            case TInputUserSelf:
                peerType = PeerType.Self;
                peerId = selfUserId;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(userPeer));
        }

        return new Peer(peerType, peerId/*, accessHash*/);
    }

    [return: NotNullIfNotNull("peer")]
    public static IPeer? ToPeer(this Peer? peer)
    {
        if (peer == null)
        {
            return null;
        }

        switch (peer.PeerType)
        {
            case PeerType.User:
            case PeerType.Self:
            case PeerType.Empty:
                return new TPeerUser { UserId = peer.PeerId };

            case PeerType.Chat:
                return new TPeerChat { ChatId = peer.PeerId };

            case PeerType.Channel:
                return new TPeerChannel { ChannelId = peer.PeerId };

            default:
                throw new ArgumentOutOfRangeException($"Peer type is invalid:peerType={peer.PeerType} peerId={peer.PeerId}");
        }
    }

    public static bool IsUserPeer(this long peerId)
    {
        return peerId is >= MyTelegramConsts.UserIdBase and < MyTelegramConsts.ChatIdBase;
    }

    public static bool IsChannelPeer(this long peerId)
    {
        return peerId > MyTelegramConsts.ChannelIdBase;
    }

    public static bool IsBotPeer(this long peerId)
    {
        return peerId is >= MyTelegramConsts.BotUserIdBase and < MyTelegramConsts.ChatIdBase;
    }

    public static Peer ToUserPeer(this long peerId)
    {
        return new Peer(PeerType.User, peerId);
    }

    public static Peer ToChatPeer(this long peerId)
    {
        return new Peer(PeerType.Chat, peerId);
    }

    public static Peer ToPeer(this long peerId)
    {
        var peerType = peerId switch
        {
            < MyTelegramConsts.ChatIdBase => PeerType.User,
            >= MyTelegramConsts.ChatIdBase and < MyTelegramConsts.ChannelIdBase => PeerType.Chat,
            >= MyTelegramConsts.ChannelIdBase => PeerType.Channel
        };

        return new Peer(peerType, peerId);
    }

    public static Peer ToChannelPeer(this long peerId)
    {
        return new Peer(PeerType.Channel, peerId);
    }

    public static Peer ToUserPeer(this int peerId)
    {
        return new Peer(PeerType.User, peerId);
    }

    public static Peer ToChatPeer(this int peerId)
    {
        return new Peer(PeerType.Chat, peerId);
    }

    public static Peer ToChannelPeer(this int peerId)
    {
        return new Peer(PeerType.Channel, peerId);
    }

    public static int ToInt32(this BitArray bitArray)
    {
        return BitConverter.ToInt32(ToByteArray(bitArray));
    }

    public static byte[] ToByteArray(this BitArray bitArray)
    {
        var bytes = new byte[(bitArray.Length - 1) / 8 + 1];
        bitArray.CopyTo(bytes, 0);

        return bytes;
    }

    public static BitArray ToBitArray(this int value)
    {
        return new BitArray(BitConverter.GetBytes(value));
    }
}