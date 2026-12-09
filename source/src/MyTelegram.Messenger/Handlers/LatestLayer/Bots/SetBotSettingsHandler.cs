namespace MyTelegram.Messenger.Handlers.LatestLayer.Bots;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/bots.setBotSettings" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetBotSettingsHandler : RpcResultObjectHandler<MyTelegram.Schema.Bots.RequestSetBotSettings, MyTelegram.Schema.IUser>
{
    protected override Task<MyTelegram.Schema.IUser> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Bots.RequestSetBotSettings obj)
    {
        throw new NotImplementedException();
    }
}
