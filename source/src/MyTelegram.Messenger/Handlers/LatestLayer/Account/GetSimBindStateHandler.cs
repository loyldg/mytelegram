namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.getSimBindState" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetSimBindStateHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestGetSimBindState, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestGetSimBindState obj)
    {
        throw new NotImplementedException();
    }
}
