namespace MyTelegram;

public enum ChatInviteImportType
{
    Normal,

    /// <summary>
    ///     Joined after paying for a Telegram Star subscription (payments.sendStarsForm)
    /// </summary>
    SubscriptionPayment,

    /// <summary>
    ///     Re-joined with an active Telegram Star subscription using payments.fulfillStarsSubscription
    /// </summary>
    SubscriptionFulfill,

    /// <summary>
    ///     Re-joined with an active Telegram Star subscription using messages.importChatInvite
    /// </summary>
    SubscriptionRejoin
}
