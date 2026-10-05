using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace OticaSaas.Domain.Common;

/// <summary>
/// Validador canônico de códigos GTIN (GTIN-8, GTIN-12, GTIN-13, GTIN-14)
/// baseado no cálculo oficial de dígito verificador GS1 Modulo 10.
/// </summary>
public static class GtinValidator
{
    private static readonly Regex NumericOnly = new(@"^\d+$", RegexOptions.Compiled);

    public static bool IsValid(string? barcode, out string normalizedGtin, out string error)
    {
        normalizedGtin = string.Empty;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(barcode))
        {
            error = "Código de barras vazio ou não informado.";
            return false;
        }

        var trimmed = barcode.Trim();

        if (!NumericOnly.IsMatch(trimmed))
        {
            error = "O código GTIN deve conter apenas dígitos numéricos.";
            return false;
        }

        var len = trimmed.Length;
        if (len != 8 && len != 12 && len != 13 && len != 14)
        {
            error = $"Comprimento inválido ({len}). O GTIN deve possuir 8, 12, 13 ou 14 dígitos.";
            return false;
        }

        if (!HasValidCheckDigit(trimmed))
        {
            error = "Dígito verificador do GTIN é inválido conforme cálculo GS1.";
            return false;
        }

        normalizedGtin = trimmed;
        return true;
    }

    private static bool HasValidCheckDigit(string gtin)
    {
        // Cálculo GS1 Check Digit:
        // Da direita para a esquerda (excluindo o dígito verificador),
        // alternar multiplicadores 3 e 1.
        var checkDigit = gtin[^1] - '0';
        var sum = 0;
        var multiplier = 3;

        for (int i = gtin.Length - 2; i >= 0; i--)
        {
            sum += (gtin[i] - '0') * multiplier;
            multiplier = multiplier == 3 ? 1 : 3;
        }

        var calculatedCheckDigit = (10 - (sum % 10)) % 10;
        return checkDigit == calculatedCheckDigit;
    }
}
