namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.sendStarGiftOnchainOffer" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SendStarGiftOnchainOfferHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestSendStarGiftOnchainOffer, MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainOfferTx> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestSendStarGiftOnchainOffer obj)
    {
        throw new NotImplementedException();
    }
}
