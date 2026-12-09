namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.reportSimBindDiagnostics" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ReportSimBindDiagnosticsHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestReportSimBindDiagnostics, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestReportSimBindDiagnostics obj)
    {
        throw new NotImplementedException();
    }
}
