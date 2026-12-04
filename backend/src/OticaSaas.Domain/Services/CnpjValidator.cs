using System;
using System.Text.RegularExpressions;

namespace OticaSaas.Domain.Services;

public static class CnpjValidator
{
    private static readonly Regex CleanRegex = new(@"[^0-9A-Za-z]", RegexOptions.Compiled);

    /// <summary>
    /// Normaliza o CNPJ mantendo apenas caracteres alfanuméricos em caixa alta.
    /// Suporta CNPJ clássico (14 dígitos numéricos) e formato alfanumérico implementado a partir de julho de 2026.
    /// </summary>
    public static string Normalize(string? cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj)) return string.Empty;
        return CleanRegex.Replace(cnpj, "").ToUpperInvariant();
    }

    /// <summary>
    /// Extrai o CNPJ Raiz (primeiros 8 caracteres alfanuméricos).
    /// </summary>
    public static string ExtractRoot(string? cnpj)
    {
        var clean = Normalize(cnpj);
        if (clean.Length < 8) return string.Empty;
        return clean.Substring(0, 8);
    }

    /// <summary>
    /// Valida o formato e os dígitos verificadores do CNPJ.
    /// Regra oficial da Receita Federal (IN RFB):
    /// - 14 posições: 8 caracteres de raiz, 4 de ordem/filial, 2 dígitos verificadores numéricos.
    /// - Cada caractere ASCII tem valor numérico = valor do byte ASCII menos 48.
    /// - Pesos para DV1 (12 posições): 5,4,3,2,9,8,7,6,5,4,3,2
    /// - Pesos para DV2 (13 posições): 6,5,4,3,2,9,8,7,6,5,4,3,2
    /// - Resto = soma % 11. DV = resto < 2 ? 0 : 11 - resto.
    /// </summary>
    public static bool IsValid(string? cnpj)
    {
        var clean = Normalize(cnpj);
        if (clean.Length != 14) return false;

        // Rejeita sequências repetidas clássicas numéricas
        if (clean == "00000000000000" || clean == "11111111111111" ||
            clean == "22222222222222" || clean == "33333333333333" ||
            clean == "44444444444444" || clean == "55555555555555" ||
            clean == "66666666666666" || clean == "77777777777777" ||
            clean == "88888888888888" || clean == "99999999999999")
        {
            return false;
        }

        // Os dois últimos dígitos DEVEM ser numéricos
        if (!char.IsDigit(clean[12]) || !char.IsDigit(clean[13]))
            return false;

        int[] weights1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum1 = 0;
        for (int i = 0; i < 12; i++)
        {
            char c = clean[i];
            int val = c - 48; // Regra oficial alfanumérica da Receita Federal
            sum1 += val * weights1[i];
        }

        int remainder1 = sum1 % 11;
        int dv1 = remainder1 < 2 ? 0 : 11 - remainder1;
        if ((clean[12] - '0') != dv1) return false;

        int[] weights2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int sum2 = 0;
        for (int i = 0; i < 13; i++)
        {
            char c = clean[i];
            int val = c - 48;
            sum2 += val * weights2[i];
        }

        int remainder2 = sum2 % 11;
        int dv2 = remainder2 < 2 ? 0 : 11 - remainder2;
        return (clean[13] - '0') == dv2;
    }
}
