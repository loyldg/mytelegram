namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.updateStarGiftOnchainPrice" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class UpdateStarGiftOnchainPriceHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestUpdateStarGiftOnchainPrice, MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload>
{
    protected override Task<MyTelegram.Schema.Payments.IStarGiftOnchainSalePayload> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestUpdateStarGiftOnchainPrice obj)
    {
        throw new NotImplementedException();
    }
}
