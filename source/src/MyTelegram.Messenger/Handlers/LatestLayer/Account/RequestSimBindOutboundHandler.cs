namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.requestSimBindOutbound" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class RequestSimBindOutboundHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestRequestSimBindOutbound, MyTelegram.Schema.Account.ISimBindChallenge>
{
    protected override Task<MyTelegram.Schema.Account.ISimBindChallenge> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestRequestSimBindOutbound obj)
    {
        throw new NotImplementedException();
    }
}
