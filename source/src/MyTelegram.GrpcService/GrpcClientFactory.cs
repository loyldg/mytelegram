using System.Collections.Concurrent;
using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Configuration;

namespace MyTelegram.GrpcService;

public static class GrpcClientFactory
{
    public static readonly TimeSpan DefaultDeadline = TimeSpan.FromSeconds(10);

    private static readonly ConcurrentDictionary<string, GrpcChannel> Channels = new(StringComparer.OrdinalIgnoreCase);

    public static CallOptions CreateCallOptions(TimeSpan? deadline = null, CancellationToken cancellationToken = default)
    {
        var timeout = deadline ?? DefaultDeadline;
        return new CallOptions(
            deadline: DateTime.UtcNow.Add(timeout),
            cancellationToken: cancellationToken);
    }

    public static IdGeneratorService.IdGeneratorServiceClient CreateIdGeneratorServiceClient(string address,
        bool forceRecreate = false)
    {
        return new IdGeneratorService.IdGeneratorServiceClient(GetOrCreateChannel(address, forceRecreate));
    }

    public static MediaService.MediaServiceClient CreateMediaServiceClient(string address)
    {
        return new MediaService.MediaServiceClient(GetOrCreateChannel(address));
    }

    private static GrpcChannel GetOrCreateChannel(string address, bool forceRecreate = false)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("gRPC service address must not be empty.", nameof(address));
        }

        if (forceRecreate && Channels.TryRemove(address, out var oldChannel))
        {
            // Defer disposal so in-flight RPCs on the old channel can finish gracefully
            _ = DisposeChannelDeferredAsync(oldChannel);
        }

        return Channels.GetOrAdd(address, CreateChannel);
    }

    private static async Task DisposeChannelDeferredAsync(GrpcChannel channel)
    {
        try
        {
            await Task.Delay(DefaultDeadline).ConfigureAwait(false);
            channel.Dispose();
        }
        catch
        {
            // Ignore disposal errors on retired channels
        }
    }

    private static GrpcChannel CreateChannel(string address)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
            EnableMultipleHttp2Connections = true,
            ConnectTimeout = TimeSpan.FromSeconds(5)
        };

        var defaultMethodConfig = new MethodConfig
        {
            Names = { MethodName.Default },
            RetryPolicy = new RetryPolicy
            {
                MaxAttempts = 3,
                InitialBackoff = TimeSpan.FromMilliseconds(200),
                MaxBackoff = TimeSpan.FromSeconds(2),
                BackoffMultiplier = 2,
                RetryableStatusCodes = { StatusCode.Unavailable }
            }
        };

        return GrpcChannel.ForAddress(address, new GrpcChannelOptions
        {
            HttpHandler = handler,
            ServiceConfig = new ServiceConfig { MethodConfigs = { defaultMethodConfig } }
        });
    }
}
