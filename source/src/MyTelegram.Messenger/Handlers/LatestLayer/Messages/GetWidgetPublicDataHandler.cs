
namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;

/// <summary>
/// <para><c>See <a href="" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ] [Bot ] [Anonymous ]
/// </remarks>
public sealed class GetWidgetPublicDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetWidgetPublicData, MyTelegram.Schema.Messages.IWidgetPublicData>
{
    protected override Task<MyTelegram.Schema.Messages.IWidgetPublicData> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestGetWidgetPublicData obj)
    {
        throw new NotImplementedException();
    }
}

