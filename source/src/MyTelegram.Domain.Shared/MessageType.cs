// ReSharper disable once CheckNamespace

namespace MyTelegram;

public enum MessageType
{
    Unknown = 0,
    Text = 1,
    Photo = 2,
    Video = 3,
    Document = 4,
    Url = 5,
    Gif = 6,
    Voice = 7,
    Music = 8,
    MyMentions = 10,
    Contacts = 12,
    Game = 13,
    Poll = 14,

    Pinned = 15,
}