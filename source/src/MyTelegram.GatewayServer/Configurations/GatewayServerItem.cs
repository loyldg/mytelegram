namespace MyTelegram.GatewayServer.Configurations;

public class GatewayServerItem
{
    public int Id { get; set; }
    public ServerType ServerType { get; set; }
    public bool Enabled { get; set; }
    public bool Ssl { get; set; }
    public string? Ip { get; set; }
    public int Port { get; set; }
    public bool Ipv6 { get; set; }
    public string CertPemFilePath { get; set; } = string.Empty;
    public string KeyPemFilePath { get; set; } = string.Empty;
    public bool EnableProxyProtocolV2 { get; set; }

    /// <summary>
    /// Addresses or CIDR ranges (e.g. 10.0.0.0/8) of the load balancers that send the PROXY protocol v2 header.
    /// The header is only trusted on connections from these addresses, otherwise any client could choose its IP.
    /// When empty every connection is trusted (a warning is logged at startup).
    /// </summary>
    public List<string>? TrustedProxies { get; set; }
    public bool MediaOnly { get; set; }
}