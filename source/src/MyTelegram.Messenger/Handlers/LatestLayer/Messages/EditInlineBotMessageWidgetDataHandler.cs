
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class EditInlineBotMessageWidgetDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestEditInlineBotMessageWidgetData, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestEditInlineBotMessageWidgetData obj)
    {
        throw new NotImplementedException();
    }
}

