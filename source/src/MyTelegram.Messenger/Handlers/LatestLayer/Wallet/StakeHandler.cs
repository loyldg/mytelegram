namespace MyTelegram.Messenger.Handlers.LatestLayer.Wallet;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/wallet.stake" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class StakeHandler : RpcResultObjectHandler<MyTelegram.Schema.Wallet.RequestStake, MyTelegram.Schema.Wallet.IStakingPrepared>
{
    protected override Task<MyTelegram.Schema.Wallet.IStakingPrepared> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Wallet.RequestStake obj)
    {
        throw new NotImplementedException();
    }
}
