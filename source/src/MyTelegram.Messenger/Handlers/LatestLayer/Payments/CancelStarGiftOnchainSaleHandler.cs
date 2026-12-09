namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.cancelStarGiftOnchainSale" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class CancelStarGiftOnchainSaleHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestCancelStarGiftOnchainSale, MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestCancelStarGiftOnchainSale obj)
    {
        throw new NotImplementedException();
    }
}
