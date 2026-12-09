namespace MyTelegram.Messenger.Handlers.LatestLayer.Wallet;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/wallet.getStakingInfo" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetStakingInfoHandler : RpcResultObjectHandler<MyTelegram.Schema.Wallet.RequestGetStakingInfo, MyTelegram.Schema.Wallet.IStakingInfo>
{
    protected override Task<MyTelegram.Schema.Wallet.IStakingInfo> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Wallet.RequestGetStakingInfo obj)
    {
        throw new NotImplementedException();
    }
}
