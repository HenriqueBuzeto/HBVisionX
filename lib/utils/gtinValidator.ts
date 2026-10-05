/**
 * GS1 GTIN (GTIN-8, GTIN-12, GTIN-13, GTIN-14) validator with check digit verification.
 * Aligned 1:1 with backend C# GtinValidator.cs.
 */

export function validateGtinCheckDigit(gtin: string): boolean {
  if (!gtin || gtin.length < 2) return false;
  let sum = 0;
  let multiplier = 3;

  for (let i = gtin.length - 2; i >= 0; i--) {
    const digit = parseInt(gtin[i], 10);
    if (isNaN(digit)) return false;
    sum += digit * multiplier;
    multiplier = multiplier === 3 ? 1 : 3;
  }

  const calculatedCheckDigit = (10 - (sum % 10)) % 10;
  const actualCheckDigit = parseInt(gtin[gtin.length - 1], 10);

  return calculatedCheckDigit === actualCheckDigit;
}

export function validateGtin(gtin?: string | null): { isValid: boolean; normalized?: string; error?: string; type?: string } {
  if (!gtin || !gtin.trim()) {
    return { isValid: false, error: "Código GTIN não pode ser vazio." };
  }

  const trimmed = gtin.trim();
  if (!/^\d+$/.test(trimmed)) {
    return { isValid: false, error: "Código GTIN deve conter apenas dígitos numéricos." };
  }

  const len = trimmed.length;
  if (len !== 8 && len !== 12 && len !== 13 && len !== 14) {
    return { isValid: false, error: `Comprimento de GTIN inválido (${len} dígitos). Válidos: 8, 12, 13 ou 14 dígitos.` };
  }

  if (!validateGtinCheckDigit(trimmed)) {
    return { isValid: false, error: "Dígito verificador do GTIN (GS1) inválido." };
  }

  const type = len === 8 ? "gtin_8" : len === 12 ? "gtin_12" : len === 13 ? "gtin_13" : "gtin_14";

  return { isValid: true, normalized: trimmed, type };
}
