namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.acceptStarGiftOnchainOffer" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class AcceptStarGiftOnchainOfferHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestAcceptStarGiftOnchainOffer, MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestAcceptStarGiftOnchainOffer obj)
    {
        throw new NotImplementedException();
    }
}
