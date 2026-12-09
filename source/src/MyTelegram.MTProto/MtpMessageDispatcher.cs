namespace MyTelegram.MTProto;

public class MtpMessageDispatcher(
    IMessageQueueProcessor<UnencryptedMessage> unencryptedMessageQueueProcessor,
    IMessageQueueProcessor<EncryptedMessage> encryptedMessageQueueProcessor)
    : IMtpMessageDispatcher, ITransientDependency
{
    private const int EncryptedShardCount = 128;
    private const int UnencryptedShardCount = 64;

    public Task DispatchAsync(IMtpMessage message) => DispatchAsync(message, CancellationToken.None);

    public Task DispatchAsync(IMtpMessage message, CancellationToken cancellationToken)
    {
        switch (message)
        {
            case EncryptedMessage encryptedMessage:
                // Map arbitrary unauthenticated AuthKeyId values onto a fixed shard pool to prevent unbounded queue spawning.
                var encryptedShardKey = (long)((ulong)encryptedMessage.AuthKeyId % EncryptedShardCount) + 1;
                return encryptedMessageQueueProcessor.EnqueueAsync(encryptedMessage, encryptedShardKey, cancellationToken).AsTask();
            case UnencryptedMessage unencryptedMessage:
                var unencryptedShardKey = string.IsNullOrEmpty(unencryptedMessage.ConnectionId)
                    ? 1L
                    : (long)((uint)StringComparer.Ordinal.GetHashCode(unencryptedMessage.ConnectionId) % UnencryptedShardCount) + 1;
                return unencryptedMessageQueueProcessor.EnqueueAsync(unencryptedMessage, unencryptedShardKey, cancellationToken).AsTask();
        }

        return Task.CompletedTask;
    }
}
