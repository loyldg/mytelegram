namespace MyTelegram.Messenger.Handlers.LatestLayer.Bots;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/bots.getProfileWidgetPublicData" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetProfileWidgetPublicDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Bots.RequestGetProfileWidgetPublicData, MyTelegram.Schema.Messages.IWidgetPublicData>
{
    protected override Task<MyTelegram.Schema.Messages.IWidgetPublicData> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Bots.RequestGetProfileWidgetPublicData obj)
    {
        throw new NotImplementedException();
    }
}
