namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.buyStarGiftOnchain" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class BuyStarGiftOnchainHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestBuyStarGiftOnchain, MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestBuyStarGiftOnchain obj)
    {
        throw new NotImplementedException();
    }
}
