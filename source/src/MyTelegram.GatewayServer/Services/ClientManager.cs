namespace MyTelegram.GatewayServer.Services;

public class ClientManager : IClientManager, ISingletonDependency
{
    public const int MaxAuthKeyIdsPerConnection = ClientData.MaxInboundAuthKeyIdsPerConnection;

    private readonly ConcurrentDictionary<string, ClientData> _clients = [];
    private readonly ConcurrentDictionary<long, string> _authKeyIdToConnectionIds = [];

    public void AddClient(string connectionId,
        ClientData clientData)
    {
        _clients.TryAdd(connectionId, clientData);
    }

    public void UpdateAuthKeyId(ClientData clientData, long authKeyId, string connectionId)
    {
        // Transport errors sent during the handshake carry auth key id 0
        if (authKeyId == 0)
        {
            return;
        }

        if (clientData.AuthKeyId == 0)
        {
            clientData.AuthKeyId = authKeyId;
        }

        if (clientData.AuthKeyIds.ContainsKey(authKeyId))
        {
            return;
        }

        if (clientData.AuthKeyIds.Count >= MaxAuthKeyIdsPerConnection)
        {
            return;
        }

        if (clientData.AuthKeyIds.TryAdd(authKeyId, 0))
        {
            _authKeyIdToConnectionIds[authKeyId] = connectionId;

            // The connection may have been removed while this message was processed: RemoveClient enumerated the
            // auth key ids before this one was added, so the mapping would point to a closed connection forever.
            if (!_clients.ContainsKey(connectionId))
            {
                _authKeyIdToConnectionIds.TryRemove(new KeyValuePair<long, string>(authKeyId, connectionId));
            }
        }
    }

    public void RemoveClient(string connectionId)
    {
        if (_clients.TryRemove(connectionId, out var clientData))
        {
            RemoveAuthKeyMappings(clientData, connectionId);
        }
    }

    private void RemoveAuthKeyMappings(ClientData clientData, string connectionId)
    {
        // Only remove mappings that still point to this connection so a newer connection keeps its mapping.
        if (clientData.AuthKeyId != 0)
        {
            _authKeyIdToConnectionIds.TryRemove(new KeyValuePair<long, string>(clientData.AuthKeyId, connectionId));
        }

        foreach (var authKeyId in clientData.AuthKeyIds.Keys)
        {
            _authKeyIdToConnectionIds.TryRemove(new KeyValuePair<long, string>(authKeyId, connectionId));
        }
    }

    public bool TryGetClientData(string connectionId,
        [NotNullWhen(true)] out ClientData? clientData)
    {
        if (_clients.TryGetValue(connectionId, out var d))
        {
            clientData = d;
            return true;
        }

        clientData = null;

        return false;
    }

    public bool TryGetClientData(long authKeyId, out ClientData? clientData)
    {
        if (_authKeyIdToConnectionIds.TryGetValue(authKeyId, out var connectionId))
        {
            return TryGetClientData(connectionId, out clientData);
        }

        clientData = null;

        return false;
    }

    public bool TryRemoveClient(string connectionId, [NotNullWhen(true)] out ClientData? clientData)
    {
        if (_clients.TryRemove(connectionId, out clientData))
        {
            RemoveAuthKeyMappings(clientData, connectionId);
            return true;
        }

        return false;
    }

    public int GetOnlineCount()
    {
        return _clients.Count;
    }
}