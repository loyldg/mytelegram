namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.confirmSimBind" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ConfirmSimBindHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestConfirmSimBind, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestConfirmSimBind obj)
    {
        throw new NotImplementedException();
    }
}
