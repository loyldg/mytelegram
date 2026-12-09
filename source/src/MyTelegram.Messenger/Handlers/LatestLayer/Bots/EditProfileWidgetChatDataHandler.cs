namespace MyTelegram.Messenger.Handlers.LatestLayer.Bots;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/bots.editProfileWidgetChatData" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class EditProfileWidgetChatDataHandler : RpcResultObjectHandler<MyTelegram.Schema.Bots.RequestEditProfileWidgetChatData, IBool>
{
    protected override Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Bots.RequestEditProfileWidgetChatData obj)
    {
        throw new NotImplementedException();
    }
}
