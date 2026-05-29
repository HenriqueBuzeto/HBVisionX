using System.Text.RegularExpressions;

namespace OticaSaas.Api.Common;

public static partial class CpfHelper
{
    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigitsRegex();

    public static string? Normalize(string? cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
        {
            return null;
        }

        var digitsOnly = NonDigitsRegex().Replace(cpf, "");
        return string.IsNullOrWhiteSpace(digitsOnly) ? null : digitsOnly;
    }

    public static bool IsValidFormat(string? cpf)
    {
        if (cpf is null)
        {
            return true;
        }

        return (cpf.Length == 11 || cpf.Length == 14) && cpf.All(char.IsDigit);
    }
}
