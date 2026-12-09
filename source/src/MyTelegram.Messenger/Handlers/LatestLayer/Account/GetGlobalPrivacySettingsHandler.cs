namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;
/// <summary>
/// Get global privacy settings
/// <para><c>See <a href="https://corefork.telegram.org/method/account.getGlobalPrivacySettings"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
internal sealed class GetGlobalPrivacySettingsHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestGetGlobalPrivacySettings, MyTelegram.Schema.IGlobalPrivacySettings>
{
    protected override async Task<MyTelegram.Schema.IGlobalPrivacySettings> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestGetGlobalPrivacySettings obj)
    {
        return new TGlobalPrivacySettings();
    }
}