using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace OticaSaas.Api.Security;

public static class TotpService
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GenerateSecret()
    {
        var bytes = new byte[20];
        RandomNumberGenerator.Fill(bytes);

        var result = new StringBuilder(32);
        int bitBuffer = 0;
        int bitCount = 0;
        foreach (var b in bytes)
        {
            bitBuffer = (bitBuffer << 8) | b;
            bitCount += 8;
            while (bitCount >= 5)
            {
                bitCount -= 5;
                int index = (bitBuffer >> bitCount) & 0x1F;
                result.Append(Base32Alphabet[index]);
            }
        }
        if (bitCount > 0)
        {
            int index = (bitBuffer << (5 - bitCount)) & 0x1F;
            result.Append(Base32Alphabet[index]);
        }
        return result.ToString();
    }

    public static bool VerifyCodeWithTolerance(string secret, string code)
    {
        return MatchStep(secret, code, DateTimeOffset.UtcNow).HasValue;
    }

    public static long? MatchStep(string secret, string code, DateTimeOffset now)
    {
        var step = now.ToUnixTimeSeconds() / 30;
        foreach (var offset in new long[] { 0, -1, 1 })
            if (VerifyCode(secret, code, step + offset)) return step + offset;
        return null;
    }

    private static bool VerifyCode(string secret, string code, long steps)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 6 || code.Any(ch => ch < '0' || ch > '9'))
            return false;

        byte[] key;
        try
        {
            key = Base32Decode(secret);
        }
        catch
        {
            return false;
        }

        if (key.Length < 16) return false;
        byte[] challenge = BitConverter.GetBytes(steps);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(challenge);
        }
        byte[] challenge8Bytes = new byte[8];
        Array.Copy(challenge, 0, challenge8Bytes, challenge8Bytes.Length - challenge.Length, challenge.Length);

        using var hmac = new HMACSHA1(key);
        byte[] hash = hmac.ComputeHash(challenge8Bytes);
        int offset = hash[hash.Length - 1] & 0x0F;
        int binary =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        int otp = binary % 1000000;
        string otpString = otp.ToString().PadLeft(6, '0');
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(otpString), Encoding.ASCII.GetBytes(code));
    }

    private static byte[] Base32Decode(string input)
    {
        input = input.Trim().ToUpperInvariant().Replace("=", "");
        if (string.IsNullOrEmpty(input)) return Array.Empty<byte>();

        var output = new List<byte>();
        var bytes = new byte[input.Length];
        for (int i = 0; i < input.Length; i++)
        {
            var c = input[i];
            var val = Base32Alphabet.IndexOf(c);
            if (val < 0) throw new ArgumentException("Invalid Base32 character");
            bytes[i] = (byte)val;
        }

        int bits = 0;
        int accumulated = 0;
        foreach (var b in bytes)
        {
            accumulated = (accumulated << 5) | b;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                output.Add((byte)((accumulated >> bits) & 0xFF));
            }
        }
        return output.ToArray();
    }
}
