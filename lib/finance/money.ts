import type { MoneyCents } from "./types";

export function assertSafeMoneyCents(value: number): MoneyCents {
  if (!Number.isFinite(value) || !Number.isInteger(value)) {
    throw new Error("Valor monetário inválido (centavos)");
  }
  if (Math.abs(value) > 9_000_000_000_00) {
    throw new Error("Valor monetário fora do limite suportado");
  }
  return value as MoneyCents;
}

export function toCentsFromNumber(value: number): MoneyCents {
  if (!Number.isFinite(value)) throw new Error("Valor monetário inválido");
  return assertSafeMoneyCents(Math.round(value * 100));
}

export function toCentsFromPtBr(input: string): MoneyCents {
  const raw = String(input ?? "").trim();
  if (!raw) return 0;

  const cleaned = raw
    .replace(/\s/g, "")
    .replace(/\./g, "")
    .replace(/,/g, ".")
    .replace(/[^0-9.-]/g, "");

  const n = Number(cleaned);
  if (!Number.isFinite(n)) throw new Error("Valor monetário inválido");
  return toCentsFromNumber(n);
}

export function formatBRL(cents: MoneyCents): string {
  const v = (cents ?? 0) / 100;
  return v.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function sumCents(values: Array<MoneyCents | undefined | null>): MoneyCents {
  let acc = 0;
  for (const v of values) acc += Number(v ?? 0);
  return assertSafeMoneyCents(acc);
}

export function clampNonNegative(cents: MoneyCents): MoneyCents {
  return assertSafeMoneyCents(Math.max(0, cents));
}
