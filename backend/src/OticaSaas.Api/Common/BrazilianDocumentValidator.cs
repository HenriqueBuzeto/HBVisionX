namespace OticaSaas.Api.Common;

public static class BrazilianDocumentValidator
{
    public static string DigitsOnly(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var chars = value.Where(char.IsDigit).ToArray();
        return new string(chars);
    }

    public static bool IsValidCnpj(string cnpjDigits)
    {
        if (string.IsNullOrWhiteSpace(cnpjDigits)) return false;
        if (cnpjDigits.Length != 14) return false;
        if (cnpjDigits.Distinct().Count() == 1) return false;
        if (!cnpjDigits.All(char.IsDigit)) return false;

        var numbers = cnpjDigits.Select(c => c - '0').ToArray();

        int CalcDigit(int[] weights)
        {
            var sum = 0;
            for (var i = 0; i < weights.Length; i++)
            {
                sum += numbers[i] * weights[i];
            }
            var mod = sum % 11;
            return mod < 2 ? 0 : 11 - mod;
        }

        var d1 = CalcDigit([5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        if (numbers[12] != d1) return false;

        var d2 = CalcDigit([6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        return numbers[13] == d2;
    }

    public static bool IsValidCpf(string cpfDigits)
    {
        if (string.IsNullOrWhiteSpace(cpfDigits)) return false;
        if (cpfDigits.Length != 11) return false;
        if (cpfDigits.Distinct().Count() == 1) return false;
        if (!cpfDigits.All(char.IsDigit)) return false;

        var numbers = cpfDigits.Select(c => c - '0').ToArray();

        int Calc(int length)
        {
            var sum = 0;
            for (var i = 0; i < length; i++)
            {
                sum += numbers[i] * ((length + 1) - i);
            }
            var mod = sum % 11;
            return mod < 2 ? 0 : 11 - mod;
        }

        var d1 = Calc(9);
        if (numbers[9] != d1) return false;

        var d2 = Calc(10);
        return numbers[10] == d2;
    }
}
