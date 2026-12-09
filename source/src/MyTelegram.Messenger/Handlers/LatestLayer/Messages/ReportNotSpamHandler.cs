namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.reportNotSpam" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ReportNotSpamHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestReportNotSpam, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestReportNotSpam obj)
    {
        throw new NotImplementedException();
    }
}
