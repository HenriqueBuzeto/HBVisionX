import { computeSaleTotals, type SaleLineItemLike } from "@/lib/domain/pdv/saleMath";

export type NfcePaymentMethod = "cash" | "pix" | "debit" | "credit" | "store_credit" | "other";

export type NfcePayment = {
  id: string;
  method: NfcePaymentMethod;
  amount: number; // R$
  installments?: number; // crédito
  authCode?: string; // cartão
};

export type NfceConsumer = {
  cpfCnpj?: string;
  name?: string;
  email?: string;
};

export type NfceDraft = {
  consumer: NfceConsumer;
  payments: NfcePayment[];
  notes?: string;
};

export type NfceEmissionResult = {
  status: "authorized";
  accessKey: string;
  protocol: string;
  issuedAt: string;
};

export function computeOrderDiscount(params: {
  baseTotal: number;
  discountValue?: number;
  discountPercent?: number;
}) {
  const base = Number.isFinite(params.baseTotal) ? Math.max(0, params.baseTotal) : 0;
  const value = Number.isFinite(params.discountValue) ? Math.max(0, params.discountValue as number) : 0;
  const percent = Number.isFinite(params.discountPercent)
    ? Math.max(0, params.discountPercent as number)
    : 0;
  const byPercent = (base * percent) / 100;
  const discount = Math.min(base, value + byPercent);
  const total = base - discount;
  return { baseTotal: base, discountValue: value, discountPercent: percent, discountByPercent: byPercent, discount, total };
}

export function computePaymentSummary(totalToPay: number, payments: NfcePayment[]) {
  const total = Number.isFinite(totalToPay) ? Math.max(0, totalToPay) : 0;
  const paid = (Array.isArray(payments) ? payments : []).reduce((acc, p) => {
    const v = typeof p?.amount === "number" ? p.amount : Number(p?.amount);
    return acc + (Number.isFinite(v) ? Math.max(0, v) : 0);
  }, 0);

  const remaining = Math.max(0, total - paid);
  const change = paid > total ? paid - total : 0;
  return { paid, remaining, change, isSettled: remaining === 0 };
}

export function validateNfceEmission(input: {
  items: SaleLineItemLike[];
  consumer: NfceConsumer;
  payments: NfcePayment[];
  orderDiscount?: { value?: number; percent?: number };
}) {
  const totals = computeSaleTotals(input.items);
  if (totals.total <= 0) return { ok: false as const, reason: "Nenhum item para emitir." };

  const order = computeOrderDiscount({
    baseTotal: totals.total,
    discountValue: input.orderDiscount?.value ?? 0,
    discountPercent: input.orderDiscount?.percent ?? 0
  });
  const pay = computePaymentSummary(order.total, input.payments);
  if (!pay.isSettled) return { ok: false as const, reason: "Pagamento incompleto." };

  // CPF/CNPJ opcional na NFC-e, mas quando informado deve ter tamanho plausível
  const doc = (input.consumer.cpfCnpj ?? "").replace(/\D/g, "");
  if (doc && !(doc.length === 11 || doc.length === 14)) {
    return { ok: false as const, reason: "CPF/CNPJ inválido." };
  }

  return { ok: true as const, totals, orderDiscount: order, payment: pay };
}

export async function emitNfceMock(payload: {
  items: SaleLineItemLike[];
  consumer: NfceConsumer;
  payments: NfcePayment[];
  context?: Record<string, unknown>;
}): Promise<NfceEmissionResult> {
  // Simula um roundtrip de autorização (SEFAZ)
  await new Promise((r) => setTimeout(r, 900));

  const now = new Date();
  const accessKey = `${now.getFullYear()}${String(now.getMonth() + 1).padStart(2, "0")}${String(
    now.getDate()
  ).padStart(2, "0")}${Math.random().toString().slice(2, 14)}${Math.random()
    .toString()
    .slice(2, 6)}`.slice(0, 44);

  return {
    status: "authorized",
    accessKey,
    protocol: `PROTO-${Math.random().toString(16).slice(2, 10).toUpperCase()}`,
    issuedAt: now.toISOString()
  };
}

