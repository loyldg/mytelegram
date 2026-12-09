namespace MyTelegram;

public record QrCodeLoginCacheItem(long UserId, string QrCodeId)
{
    public static string GetCacheKey(long permAuthKeyId, long tempAuthKeyId)
    {
        var keyAuthKeyId = permAuthKeyId != 0 ? permAuthKeyId : tempAuthKeyId;
        return $"{nameof(QrCodeLoginCacheItem)}:{keyAuthKeyId}";
    }
}
