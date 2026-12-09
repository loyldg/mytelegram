namespace MyTelegram.Messenger.Handlers.LatestLayer.Bots;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/bots.getProfileWidgetQueryAnswer" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetProfileWidgetQueryAnswerHandler : RpcResultObjectHandler<MyTelegram.Schema.Bots.RequestGetProfileWidgetQueryAnswer, MyTelegram.Schema.Messages.IBotWidgetQueryAnswer>
{
    protected override Task<MyTelegram.Schema.Messages.IBotWidgetQueryAnswer> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Bots.RequestGetProfileWidgetQueryAnswer obj)
    {
        throw new NotImplementedException();
    }
}
