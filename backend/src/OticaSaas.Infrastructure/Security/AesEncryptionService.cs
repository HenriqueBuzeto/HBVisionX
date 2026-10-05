using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Security;

public sealed class AesEncryptionService : IEncryptionService
{
    private readonly IConfiguration _configuration;
    private readonly byte[] _key;

    public AesEncryptionService(IConfiguration configuration)
    {
        _configuration = configuration;
        _key = GetEncryptionKey();
    }

    public string? Encrypt(string? plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;
        if (plainText.StartsWith("v1:")) return plainText; // Avoid double encryption

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var ivBase64 = Convert.ToBase64String(aes.IV);
        var cipherBase64 = Convert.ToBase64String(cipherBytes);

        return $"v1:{ivBase64}:{cipherBase64}";
    }

    public string? Decrypt(string? cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;
        if (!cipherText.StartsWith("v1:")) return cipherText; // Fail-safe: return plain text if not encrypted

        try
        {
            var parts = cipherText.Split(':');
            if (parts.Length != 3) return cipherText;

            var iv = Convert.FromBase64String(parts[1]);
            var cipherBytes = Convert.FromBase64String(parts[2]);

            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = iv;

            var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            // Fail-safe: return original cipherText to prevent app crash
            return cipherText;
        }
    }

    public string? HashNormalized(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = Normalize(value);
        if (string.IsNullOrEmpty(normalized)) return null;

        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(normalized));
        var sb = new StringBuilder();
        foreach (var b in bytes)
        {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }

    public string? MaskCpf(string? cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf)) return cpf;
        var plain = cpf.StartsWith("v1:") ? Decrypt(cpf) : cpf;
        if (string.IsNullOrWhiteSpace(plain)) return plain;

        var digits = new string(plain.Where(char.IsDigit).ToArray());
        if (digits.Length == 11)
        {
            return $"***.***.***-{digits.Substring(9, 2)}";
        }
        return "***.***.***-**";
    }

    public string? MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return email;
        var plain = email.StartsWith("v1:") ? Decrypt(email) : email;
        if (string.IsNullOrWhiteSpace(plain)) return plain;

        var idx = plain.IndexOf('@');
        if (idx > 0)
        {
            var local = plain.Substring(0, idx);
            var domain = plain.Substring(idx);
            if (local.Length > 2)
            {
                return $"{local.Substring(0, 2)}***{domain}";
            }
            return $"***{domain}";
        }
        return "***@***.***";
    }

    public string? MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return phone;
        var plain = phone.StartsWith("v1:") ? Decrypt(phone) : phone;
        if (string.IsNullOrWhiteSpace(plain)) return plain;

        var digits = new string(plain.Where(char.IsDigit).ToArray());
        if (digits.Length >= 4)
        {
            var lastFour = digits.Substring(digits.Length - 4);
            return $"(***) ****-{lastFour}";
        }
        return "(***) ****-****";
    }

    private string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        if (value.Contains("@"))
        {
            return value.Trim().ToLowerInvariant();
        }

        var sb = new StringBuilder();
        foreach (var c in value)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }
        return sb.ToString().Trim().ToLowerInvariant();
    }

    private byte[] GetEncryptionKey()
    {
        var keyStr = _configuration["ENCRYPTION_KEY"] ?? Environment.GetEnvironmentVariable("ENCRYPTION_KEY");
        if (string.IsNullOrEmpty(keyStr))
        {
            keyStr = "PLEASE_CHANGE_ME_DEV_ENC_KEY_32CHARS_MIN";
        }

        try
        {
            var bytes = Convert.FromBase64String(keyStr);
            if (bytes.Length == 32) return bytes;
        }
        catch
        {
            // Ignore and fall back to raw bytes
        }

        var rawBytes = Encoding.UTF8.GetBytes(keyStr);
        var keyBytes = new byte[32];
        Array.Copy(rawBytes, keyBytes, Math.Min(rawBytes.Length, 32));
        return keyBytes;
    }
}
