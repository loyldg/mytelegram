namespace MyTelegram.Messenger.Handlers.LatestLayer.Account;
/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/account.initPasskeyRegistration"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
internal sealed class InitPasskeyRegistrationHandler : RpcResultObjectHandler<MyTelegram.Schema.Account.RequestInitPasskeyRegistration, MyTelegram.Schema.Account.IPasskeyRegistrationOptions>, IObjectHandler
{
    protected override async Task<MyTelegram.Schema.Account.IPasskeyRegistrationOptions> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Account.RequestInitPasskeyRegistration obj)
    {
        // Passkeys are not supported in the free edition. Return a 4xx error so the client does not retry a 500 error forever.
        RpcErrors.RpcErrors400.MethodInvalid.ThrowRpcError();
        return null!;
    }
}