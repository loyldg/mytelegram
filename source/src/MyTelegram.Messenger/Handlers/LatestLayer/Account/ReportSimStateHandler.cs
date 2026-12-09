namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.reportSimState" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ReportSimStateHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestReportSimState, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestReportSimState obj)
    {
        throw new NotImplementedException();
    }
}
