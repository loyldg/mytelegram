using System.Buffers.Binary;
using System.Text;

namespace MyTelegram.Messenger.Services.Impl;

public class DataEncryptionHelper2(IDataEncryptionHelper dataEncryptionHelper,
    ILogger<DataEncryptionHelper2> logger,
    IOptionsMonitor<MyTelegramMessengerServerOptions> options) : IDataEncryptionHelper2, ITransientDependency
{
    private static readonly Lock InitLock = new();
    private static volatile Dictionary<int, byte[]> _keys = [];
    private static byte[] _firstKey = [];
    private static int _firstKeyId = 1;
    private const int MinCipherLength = 4 + 12 + 16;
    public int Encrypt(long ownerPeerId, string plainText, Span<byte> encryptedData)
    {
        InitKeys();
        return dataEncryptionHelper.Encrypt(_firstKeyId, _firstKey, ownerPeerId, plainText, encryptedData);
    }

    public string DecryptMessage(long ownerPeerId, ReadOnlyMemory<byte>? encryptedData)
    {
        if (encryptedData == null || encryptedData.Value.IsEmpty)
        {
            return string.Empty;
        }

        var tempBytes = ArrayPool<byte>.Shared.Rent(encryptedData.Value.Length);

        try
        {
            var span = tempBytes.AsSpan(0, encryptedData.Value.Length);
            var count = DecryptMessage(ownerPeerId, encryptedData, span);

            return Encoding.UTF8.GetString(span[..count]);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(tempBytes, clearArray: true);
        }
    }

    public int DecryptMessage(long ownerPeerId, ReadOnlyMemory<byte>? encryptedData, Span<byte> decryptedData)
    {
        if (encryptedData == null || encryptedData.Value.Length < MinCipherLength)
        {
            return 0;
        }

        InitKeys();
        var keyId = BinaryPrimitives.ReadInt32LittleEndian(encryptedData.Value.Span);
        if (!_keys.TryGetValue(keyId, out var masterKey))
        {
            logger.MessageEncryptionMasterKeyNotFound(keyId);
            return 0;
        }

        return dataEncryptionHelper.Decrypt(masterKey, ownerPeerId, encryptedData.Value.Span.Slice(4), decryptedData);
    }

    private void InitKeys()
    {
        if (_keys.Count > 0)
        {
            return;
        }

        lock (InitLock)
        {
            if (_keys.Count > 0)
            {
                return;
            }

            var keys = options.CurrentValue.EncryptionConfig.MessageKeys.ToDictionary(k => k.Id,
                v => Encoding.UTF8.GetBytes(v.Key));
            if (keys.Count == 0)
            {
                throw new InvalidOperationException("Message encryption keys not exists.");
            }

            var firstItem = keys.First();
            _firstKeyId = firstItem.Key;
            _firstKey = firstItem.Value;
            _keys = keys;
        }
    }
}