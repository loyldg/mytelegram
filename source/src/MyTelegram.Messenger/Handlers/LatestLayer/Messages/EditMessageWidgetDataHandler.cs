
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class EditMessageWidgetDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestEditMessageWidgetData, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestEditMessageWidgetData obj)
    {
        throw new NotImplementedException();
    }
}

