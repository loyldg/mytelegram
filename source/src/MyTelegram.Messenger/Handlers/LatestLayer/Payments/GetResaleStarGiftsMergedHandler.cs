namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.getResaleStarGiftsMerged" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetResaleStarGiftsMergedHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestGetResaleStarGiftsMerged, MyTelegram.Schema.Payments.IResaleStarGifts>
{
    protected override Task<MyTelegram.Schema.Payments.IResaleStarGifts> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestGetResaleStarGiftsMerged obj)
    {
        throw new NotImplementedException();
    }
}
