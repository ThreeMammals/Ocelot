using System.Security.Cryptography;

namespace Ocelot.Cache;

// TODO: Consider moving to Infrastructure
public static class MD5Helper
{
    public static string GenerateMd5(byte[] contentBytes)
    {
        var hash = MD5.HashData(contentBytes);
        var sb = new StringBuilder();
        for (var i = 0; i < hash.Length; i++)
        {
            sb.Append(hash[i].ToString("X2"));
        }

        return sb.ToString();
    }

    public static string GenerateMd5(string contentString)
    {
        var contentBytes = Encoding.Unicode.GetBytes(contentString);
        return GenerateMd5(contentBytes);
    }
}
