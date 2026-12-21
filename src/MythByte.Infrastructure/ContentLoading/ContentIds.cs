using System.Security.Cryptography;
using System.Text;

namespace MythByte.Infrastructure.ContentLoading;

public static class ContentIds
{
    public static Guid For(string kind, string key)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes($"{kind}:{key}"));
        hash[7] = (byte)((hash[7] & 0x0F) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);

        return new Guid(hash);
    }
}
