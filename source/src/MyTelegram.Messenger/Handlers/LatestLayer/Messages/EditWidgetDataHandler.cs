
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class EditWidgetDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestEditWidgetData, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestEditWidgetData obj)
    {
        throw new NotImplementedException();
    }
}

