using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace MyTelegram.GatewayServer.Extensions;

public static partial class LoggerExtensions
{
    [LoggerMessage(
        LogLevel.Debug,
        "Cannot find cached client information, the client has probably disconnected; skipping message sending. ConnectionId: {ConnectionId}",
        EventName = "CachedClientInfoNotFound")]
    public static partial void CachedClientInfoNotFound(this ILogger logger, string connectionId);

    [LoggerMessage(
        LogLevel.Debug,
        "Cannot find cached client information, the client has probably disconnected; skipping message sending. ConnectionId: {ConnectionId}, AuthKeyId: {AuthKeyId}",
        EventName = "CachedClientInfoNotFound2")]
    public static partial void CachedClientInfoNotFound2(this ILogger logger, string connectionId, long authKeyId);

    [LoggerMessage(
        LogLevel.Information,
        "New client connected. ConnectionId: {ConnectionId}, DcId: {DcId}, LocalPort: {LocalPort}, ConnectionType: {ConnectionType}, RemoteEndPoint: {RemoteEndPoint}, ConnectionCount: {ConnectionCount}",
        EventName = "NewClientConnected")]
    public static partial void NewClientConnected(
        this ILogger logger,
        string connectionId,
        int? dcId,
        int? localPort,
        ConnectionType? connectionType,
        EndPoint? remoteEndPoint,
        int connectionCount);

    [LoggerMessage(
        LogLevel.Information,
        "New client connected using proxy protocol v2. ConnectionId: {ConnectionId}, DcId: {DcId}, LocalPort: {LocalPort}, ConnectionType: {ConnectionType}, RemoteEndPoint: {RemoteEndPoint}, ProxyEndPoint: {ProxyEndPoint}, ConnectionCount: {ConnectionCount}",
        EventName = "NewClientConnectedWithProxyProtocol")]
    public static partial void NewClientConnectedUsingProxyProtocolV2(
        this ILogger logger,
        string connectionId,
        int? dcId,
        int? localPort,
        ConnectionType? connectionType,
        EndPoint? remoteEndPoint,
        EndPoint? proxyEndPoint,
        int connectionCount);

    [LoggerMessage(
        LogLevel.Information,
        "Client disconnected. ConnectionId: {ConnectionId}, DcId: {DcId}, RemoteEndPoint: {RemoteEndPoint}, AuthKeyId: {AuthKeyId}",
        EventName = "ClientDisconnected")]
    public static partial void ClientDisconnected(
        this ILogger logger,
        string connectionId,
        int? dcId,
        EndPoint? remoteEndPoint,
        long authKeyId);

    [LoggerMessage(
        LogLevel.Warning,
        "Failed to parse the proxy protocol header. LocalAddress: {LocalAddress}, LocalPort: {LocalPort}, RemoteAddress: {RemoteAddress}, RemotePort: {RemotePort}",
        EventName = "ParseProxyProtocolFailed")]
    public static partial void ParseProxyProtocolFailed(
        this ILogger logger,
        IPAddress? localAddress,
        int? localPort,
        IPAddress? remoteAddress,
        int? remotePort);

    [LoggerMessage(
        LogLevel.Warning,
        "PROXY protocol v2 is enabled on port {Port} without TrustedProxies: every client can send a PROXY header and choose its IP address",
        EventName = "ProxyProtocolTrustsAllConnections")]
    public static partial void ProxyProtocolTrustsAllConnections(this ILogger logger, int port);

    [LoggerMessage(LogLevel.Information, "Request path is not allowed: {Path}", EventName = "RequestPathNotAllowed")] public static partial void RequestPathNotAllowed(this ILogger logger, string path);

}
