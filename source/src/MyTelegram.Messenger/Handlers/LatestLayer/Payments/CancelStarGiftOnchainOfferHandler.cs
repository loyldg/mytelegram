namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.cancelStarGiftOnchainOffer" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class CancelStarGiftOnchainOfferHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestCancelStarGiftOnchainOffer, MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestCancelStarGiftOnchainOffer obj)
    {
        throw new NotImplementedException();
    }
}
