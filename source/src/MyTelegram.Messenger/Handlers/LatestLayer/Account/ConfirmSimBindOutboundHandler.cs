namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.confirmSimBindOutbound" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ConfirmSimBindOutboundHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestConfirmSimBindOutbound, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestConfirmSimBindOutbound obj)
    {
        throw new NotImplementedException();
    }
}
