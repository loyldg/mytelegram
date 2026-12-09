namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.declineStarGiftOnchainOffer" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class DeclineStarGiftOnchainOfferHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestDeclineStarGiftOnchainOffer, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestDeclineStarGiftOnchainOffer obj)
    {
        throw new NotImplementedException();
    }
}
