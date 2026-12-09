using System.Net.Sockets;
using IPNetwork = System.Net.IPNetwork;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace MyTelegram.GatewayServer.Services;

public class ProxyProtocol
{
    private static readonly IProxyProtocolParser ProxyProtocolParser = new ProxyProtocolParser();
    private static readonly TimeSpan HeaderReadTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Parses the trusted proxy addresses of a server item. Returns <see langword="null"/> when every connection is
    /// trusted.
    /// </summary>
    public static IReadOnlyList<IPNetwork>? ParseTrustedProxies(IEnumerable<string>? trustedProxies, int port, ILogger logger)
    {
        var networks = new List<IPNetwork>();
        foreach (var item in trustedProxies ?? [])
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            var value = item.Trim();
            if (IPNetwork.TryParse(value, out var network))
            {
                networks.Add(network);
            }
            else if (IPAddress.TryParse(value, out var address))
            {
                networks.Add(new IPNetwork(address, address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128));
            }
            else
            {
                throw new ArgumentException($"Invalid trusted proxy address: {value}");
            }
        }

        if (networks.Count == 0)
        {
            logger.ProxyProtocolTrustsAllConnections(port);
            return null;
        }

        return networks;
    }

    public static async Task ProcessAsync(ConnectionContext connection, Func<Task> next, ILogger logger,
        IReadOnlyList<IPNetwork>? trustedProxies = null)
    {
        if (trustedProxies != null && !IsTrustedProxy(connection.RemoteEndPoint, trustedProxies))
        {
            // A direct connection: a PROXY header from it is not parsed, so it can not choose its client IP
            await next();
            return;
        }

        var input = connection.Transport.Input;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(connection.ConnectionClosed);
        timeoutCts.CancelAfter(HeaderReadTimeout);

        while (!timeoutCts.Token.IsCancellationRequested)
        {
            ReadResult result;
            try
            {
                result = await input.ReadAsync(timeoutCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (result.IsCanceled)
            {
                return;
            }

            var buffer = result.Buffer;
            if (buffer.Length == 0)
            {
                input.AdvanceTo(buffer.Start, buffer.End);
                if (result.IsCompleted)
                {
                    return;
                }

                continue;
            }

            // The proxy protocol marker min length is 12
            if (buffer.Length < 12)
            {
                input.AdvanceTo(buffer.Start, buffer.End);
                if (result.IsCompleted)
                {
                    return;
                }

                continue;
            }

            if (!ProxyProtocolParser.IsProxyProtocolV2(buffer))
            {
                timeoutCts.CancelAfter(Timeout.InfiniteTimeSpan);
                input.AdvanceTo(buffer.Start);
                break;
            }

            if (!ProxyProtocolParser.HasEnoughProxyProtocolV2Data(buffer, out _))
            {
                input.AdvanceTo(buffer.Start, buffer.End);
                if (result.IsCompleted)
                {
                    return;
                }

                continue;
            }

            var proxyProtocolFeature = ProxyProtocolParser.Parse(ref buffer);
            if (proxyProtocolFeature != null)
            {
                connection.Features.Set(proxyProtocolFeature);
            }
            else
            {
                var localEndPoint = connection.LocalEndPoint as IPEndPoint;
                var remoteEndPoint = connection.RemoteEndPoint as IPEndPoint;
                logger.ParseProxyProtocolFailed(localEndPoint?.Address, localEndPoint?.Port, remoteEndPoint?.Address, remoteEndPoint?.Port);
            }

            timeoutCts.CancelAfter(Timeout.InfiniteTimeSpan);
            input.AdvanceTo(buffer.Start);
            break;
        }

        if (connection.ConnectionClosed.IsCancellationRequested)
        {
            return;
        }

        await next();
    }

    private static bool IsTrustedProxy(EndPoint? remoteEndPoint, IReadOnlyList<IPNetwork> trustedProxies)
    {
        if (remoteEndPoint is not IPEndPoint ipEndPoint)
        {
            return false;
        }

        var address = ipEndPoint.Address.IsIPv4MappedToIPv6 ? ipEndPoint.Address.MapToIPv4() : ipEndPoint.Address;
        foreach (var network in trustedProxies)
        {
            if (network.Contains(address))
            {
                return true;
            }
        }

        return false;
    }
}