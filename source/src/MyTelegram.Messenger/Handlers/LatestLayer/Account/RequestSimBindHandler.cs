namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.requestSimBind" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class RequestSimBindHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestRequestSimBind, MyTelegram.Schema.Auth.ISentCode>
{
    protected override Task<MyTelegram.Schema.Auth.ISentCode> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestRequestSimBind obj)
    {
        throw new NotImplementedException();
    }
}
