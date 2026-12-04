namespace OticaSaas.Domain.Common;

/// <summary>
/// Validador oficial de documentos brasileiros com suporte a CNPJ numérico e alfanumérico (Receita Federal 2026).
/// Conforme IN RFB 2.229/2024 e especificações oficiais vigentes.
/// </summary>
public static class BrazilianDocumentValidator
{
    /// <summary>
    /// Remove pontuação mantendo letras e números em maiúsculo.
    /// </summary>
    public static string CleanAlphanumeric(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var chars = value.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray();
        return new string(chars);
    }

    /// <summary>
    /// Extrai apenas dígitos numéricos.
    /// </summary>
    public static string DigitsOnly(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var chars = value.Where(char.IsDigit).ToArray();
        return new string(chars);
    }

    /// <summary>
    /// Validação de CNPJ suportando formato tradicional (14 dígitos) e formato Alfanumérico (2026).
    /// Regra oficial RFB:
    /// - Posições 1 a 12: Caracteres alfanuméricos (letras A-Z e números 0-9).
    ///   Valor de cada caractere = código ASCII - 48 (assim '0'=0, '9'=9, 'A'=17, 'Z'=42).
    /// - Posições 13 e 14: Dígitos verificadores (estritamente numéricos 0-9) calculados com pesos módulo 11.
    /// - Rejeição de sequências idênticas (ex: "00000000000000" ou "AAAAAAAAAAAAAA").
    /// </summary>
    public static bool IsValidCnpj(string? rawCnpj)
    {
        if (string.IsNullOrWhiteSpace(rawCnpj)) return false;

        var clean = CleanAlphanumeric(rawCnpj);
        if (clean.Length != 14) return false;

        // Não pode ser todos os caracteres idênticos
        if (clean.Distinct().Count() == 1) return false;

        // Posições 13 e 14 (DV) precisam ser estritamente números
        if (!char.IsDigit(clean[12]) || !char.IsDigit(clean[13])) return false;

        // Valores numéricos correspondentes aos caracteres das posições 1 a 12
        var values = new int[14];
        for (int i = 0; i < 12; i++)
        {
            char c = clean[i];
            if (char.IsDigit(c))
            {
                values[i] = c - '0';
            }
            else if (c >= 'A' && c <= 'Z')
            {
                // Regra oficial RFB: ASCII - 48 ('A' tem ASCII 65 => 65 - 48 = 17)
                values[i] = c - 48;
            }
            else
            {
                return false; // Caractere inválido
            }
        }

        values[12] = clean[12] - '0';
        values[13] = clean[13] - '0';

        // Cálculo 1º DV (pesos: 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2)
        int[] weights1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum1 = 0;
        for (int i = 0; i < 12; i++)
        {
            sum1 += values[i] * weights1[i];
        }
        int mod1 = sum1 % 11;
        int dv1 = mod1 < 2 ? 0 : 11 - mod1;

        if (values[12] != dv1) return false;

        // Cálculo 2º DV (pesos: 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2)
        int[] weights2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum2 = 0;
        for (int i = 0; i < 12; i++)
        {
            sum2 += values[i] * weights2[i];
        }
        sum2 += dv1 * weights2[12]; // Posição 13 multiplica peso 2
        int mod2 = sum2 % 11;
        int dv2 = mod2 < 2 ? 0 : 11 - mod2;

        return values[13] == dv2;
    }

    /// <summary>
    /// Validação clássica de CPF (11 dígitos numéricos).
    /// </summary>
    public static bool IsValidCpf(string? rawCpf)
    {
        if (string.IsNullOrWhiteSpace(rawCpf)) return false;
        var digits = DigitsOnly(rawCpf);
        if (digits.Length != 11) return false;
        if (digits.Distinct().Count() == 1) return false;

        var numbers = digits.Select(c => c - '0').ToArray();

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
