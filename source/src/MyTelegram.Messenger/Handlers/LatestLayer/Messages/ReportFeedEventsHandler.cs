namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.reportFeedEvents" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ReportFeedEventsHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestReportFeedEvents, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestReportFeedEvents obj)
    {
        throw new NotImplementedException();
    }
}
