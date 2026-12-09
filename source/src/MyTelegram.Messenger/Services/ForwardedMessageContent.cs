namespace MyTelegram.Messenger.Services;

/// <summary>
/// The content of a forwarded message that is checked against the rights of the target chat.
/// </summary>
/// <param name="HasText">The forwarded message has text (or a caption that is kept)</param>
public record ForwardedMessageContent(bool HasText, IMessageMedia? Media);
