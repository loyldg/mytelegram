namespace MyTelegram.Messenger.Handlers.LatestLayer.Auth;
/// <summary>
/// Generate a login token, for <a href="https://corefork.telegram.org/api/qr-login">login via QR code</a>.<br/>
/// The generated login token should be encoded using base64url, then shown as a <code>tg://login?token=base64encodedtoken</code> <a href="https://corefork.telegram.org/api/links#qr-code-login-links">deep link »</a> in the QR code.For more info, see <a href="https://corefork.telegram.org/api/qr-login">login via QR code</a>.
/// Possible errors
/// Code Type Description
/// 400 API_ID_INVALID API ID invalid.
/// 400 API_ID_PUBLISHED_FLOOD This API id was published somewhere, you can't use it now.
/// <para><c>See <a href="https://corefork.telegram.org/method/auth.exportLoginToken"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✔]
/// </remarks>
public sealed class ExportLoginTokenHandler(
    ICacheManager<QrCodeLoginCacheItem> cacheManager,
    ICommandBus commandBus,
    IRandomHelper randomHelper,
    IOptionsMonitor<MyTelegramMessengerServerOptions> options) : RpcResultObjectHandler<MyTelegram.Schema.Auth.RequestExportLoginToken, MyTelegram.Schema.Auth.ILoginToken>
{
    protected override async Task<ILoginToken> HandleCoreAsync(IRequestInput input, RequestExportLoginToken obj)
    {
        var cacheKey = QrCodeLoginCacheItem.GetCacheKey(input.PermAuthKeyId, input.AuthKeyId);
        var cachedItem = await cacheManager.GetAsync(cacheKey);
        if (cachedItem != null)
        {
            await cacheManager.RemoveAsync(cacheKey);
            var loginCommand = new LoginWithTokenSuccessCommand(
                QrCodeId.With(cachedItem.QrCodeId),
                input.ToRequestInfo());
            await commandBus.PublishAsync(loginCommand);
            return null!;
        }

        var token = new byte[32];
        randomHelper.NextBytes(token);
        var expireSeconds = options.CurrentValue.QrCodeExpireSeconds > 0
            ? options.CurrentValue.QrCodeExpireSeconds
            : MyTelegramConsts.QrCodeExpireSeconds;
        var expireDate = DateTime.UtcNow.AddSeconds(expireSeconds).ToTimestamp();
        var qrCodeId = QrCodeId.Create(BitConverter.ToString(token));
        var command = new ExportLoginTokenCommand(qrCodeId, input.ToRequestInfo(), input.AuthKeyId, input.PermAuthKeyId, token, expireDate, obj.ExceptIds.ToList());
        await commandBus.PublishAsync(command);
        return null!;
    }
}