namespace MyTelegram;

public enum MessageActionType
{
    None = 0,
    Empty = 1,
    ChannelCreate = 3,
    ChatAddUser = 5,
    ChatCreate = 6,
    ChatDeletePhoto = 7,
    ChatDeleteUser = 8,
    ChatEditPhoto = 9,
    ChatEditTitle = 10,
    ChatJoinedByChatInvite = 11,
    ContactSignUp = 13,
    CustomAction = 14,
    HistoryClear = 18,
    InviteToGroupCall = 19,
    PinMessage = 23,
    ScreenShotTaken = 24,
    ChannelAddUser = 28,
    ChatJoinBySelf = 34,
    ChatJoinByRequest = 35,
    NewCreatorPending = 44,
    ChannelCreatorChanged = 45,
    NoForwardsToggle = 46,
    PollAnswerAdded = 47,
    PollAnswerRemoved = 48,
}