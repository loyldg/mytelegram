using System.Buffers.Text;
using System.Security.Cryptography;

namespace MyTelegram.Domain;

public class ChatInviteLinkHelper : IChatInviteLinkHelper
{
    public string GenerateInviteLink()
    {
        Span<byte> bytes = stackalloc byte[12];
        RandomNumberGenerator.Fill(bytes);

        return Base64Url.EncodeToString(bytes);
    }

    public string GetHashFromLink(string link)
    {
        var index = link.LastIndexOf("/", StringComparison.OrdinalIgnoreCase);

        var newLink = link[(index + 1)..];
        if (newLink.StartsWith("+"))
        {
            return newLink[1..];
        }

        return newLink;
    }

    public string GetChatlistFullLink(string domain, string link)
    {
        return GetFullLinkCore(domain, "addlist/", link);
    }

    public string GetFullBusinessChatLink(string domain, string link)
    {
        return GetFullLinkCore(domain, "m", link);
    }

    public string GetFullLink(string domain, string link)
    {
        return GetFullLinkCore(domain, "+", link);
    }

    private string GetFullLinkCore(string domain, string type, string link)
    {
        var newDomain = domain;
        if (!newDomain.EndsWith("/"))
        {
            newDomain = $"{domain}/";
        }

        if (!type.EndsWith("/") && !type.EndsWith("+"))
        {
            type = $"{type}/";
        }

        return $"{newDomain}{type}{link}";
    }
}