namespace MyTelegram;

public enum UserConfigType
{
    Unknown = 0,
    SendAsPeer = 1,
    PinnedStarGift = 2,
    NoForwards = 3,

    /// <summary>
    ///     The earliest renewal date of the subscriptions when the STARS_SUBSCRIPTION_LOW_BALANCE suggestion was dismissed
    /// </summary>
    DismissedStarsSubscriptionLowBalance = 4,
}
