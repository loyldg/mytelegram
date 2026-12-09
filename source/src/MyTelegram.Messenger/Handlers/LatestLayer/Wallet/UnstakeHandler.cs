namespace MyTelegram.Messenger.Handlers.LatestLayer.Wallet;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/wallet.unstake" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class UnstakeHandler : RpcResultObjectHandler<MyTelegram.Schema.Wallet.RequestUnstake, MyTelegram.Schema.Wallet.IStakingPrepared>
{
    protected override Task<MyTelegram.Schema.Wallet.IStakingPrepared> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Wallet.RequestUnstake obj)
    {
        throw new NotImplementedException();
    }
}
