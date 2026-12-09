
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class GetBotWidgetQueryAnswerHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetBotWidgetQueryAnswer, MyTelegram.Schema.Messages.IBotWidgetQueryAnswer>
{
    protected override Task<MyTelegram.Schema.Messages.IBotWidgetQueryAnswer> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestGetBotWidgetQueryAnswer obj)
    {
        throw new NotImplementedException();
    }
}

