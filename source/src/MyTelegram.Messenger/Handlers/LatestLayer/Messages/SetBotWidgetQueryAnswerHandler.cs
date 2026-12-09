
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class SetBotWidgetQueryAnswerHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestSetBotWidgetQueryAnswer, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestSetBotWidgetQueryAnswer obj)
    {
        throw new NotImplementedException();
    }
}

