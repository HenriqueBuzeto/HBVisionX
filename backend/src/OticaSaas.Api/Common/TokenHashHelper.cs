using System.Security.Cryptography;
using System.Text;

namespace OticaSaas.Api.Common;

public static class TokenHashHelper
{
    public static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
