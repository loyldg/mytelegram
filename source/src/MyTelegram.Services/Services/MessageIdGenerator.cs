namespace MyTelegram.Services.Services;

public class MessageIdGenerator : IMessageIdGenerator, ISingletonDependency
{
    private long _lastMessageId;
    //private readonly long _timeDelta;

    public Task<long> GenerateServerMessageIdAsync()
    {
        var unixTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var seconds = unixTimeMs / 1000;
        var milliseconds = unixTimeMs % 1000;
        // Preserve millisecond resolution in the lower 32 bits (with mod 4 == 1 for server responses)
        var baseMessageId = (seconds << 32) | ((milliseconds << 22) & 0xFFFF_FFFCL) | 1L;

        while (true)
        {
            var last = Volatile.Read(ref _lastMessageId);
            var next = baseMessageId > last ? baseMessageId : last + 4;
            if (Interlocked.CompareExchange(ref _lastMessageId, next, last) == last)
            {
                return Task.FromResult(next);
            }
        }
    }
}