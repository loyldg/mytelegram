namespace MyTelegram.Messenger.Handlers.LatestLayer.Payments;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/payments.withdrawStarsRevenueToWallet" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class WithdrawStarsRevenueToWalletHandler : RpcResultObjectHandler<MyTelegram.Schema.Payments.RequestWithdrawStarsRevenueToWallet, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Payments.RequestWithdrawStarsRevenueToWallet obj)
    {
        throw new NotImplementedException();
    }
}
