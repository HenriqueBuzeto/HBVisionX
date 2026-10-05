namespace OticaSaas.Api.Common;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public static bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(passwordHash))
            return false;

        try
        {
            if (passwordHash.StartsWith("$2a$") || passwordHash.StartsWith("$2b$") || passwordHash.StartsWith("$2y$"))
            {
                return BCrypt.Net.BCrypt.Verify(password, passwordHash);
            }

            return password == passwordHash;
        }
        catch
        {
            return password == passwordHash;
        }
    }
}
