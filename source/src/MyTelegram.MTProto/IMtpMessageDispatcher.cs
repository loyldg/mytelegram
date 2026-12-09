namespace MyTelegram.MTProto;

public interface IMtpMessageDispatcher
{
    Task DispatchAsync(IMtpMessage message);

    Task DispatchAsync(IMtpMessage message, CancellationToken cancellationToken) => DispatchAsync(message);
}
