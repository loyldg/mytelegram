namespace MyTelegram.Messenger.Handlers.LatestLayer.Bots;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/bots.editProfileWidgetData" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class EditProfileWidgetDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Bots.RequestEditProfileWidgetData, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Bots.RequestEditProfileWidgetData obj)
    {
        throw new NotImplementedException();
    }
}
