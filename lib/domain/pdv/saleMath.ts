export type SaleLineItemLike = {
  qty: number;
  unitPrice: number;
  discountValue?: number; // R$
  discountPercent?: number; // %
};

export type SaleLine = {
  gross: number;
  subtotal: number;
  discount: number;
  discountByValue: number;
  discountByPercent: number;
  total: number;
};

export type SaleTotals = {
  itemsCount: number;
  qtyTotal: number;
  subtotal: number;
  discountTotal: number;
  total: number;
};

function clampNumber(value: unknown, fallback: number) {
  const n = typeof value === "number" ? value : Number(value);
  return Number.isFinite(n) ? n : fallback;
}

function clampMin(value: number, min: number) {
  return value < min ? min : value;
}

export function computeSaleLine(item: SaleLineItemLike): SaleLine {
  const qty = clampMin(clampNumber(item.qty, 0), 0);
  const unitPrice = clampMin(clampNumber(item.unitPrice, 0), 0);

  const gross = qty * unitPrice;
  const discountByValue = clampMin(clampNumber(item.discountValue ?? 0, 0), 0);
  const percent = clampMin(clampNumber(item.discountPercent ?? 0, 0), 0);
  const discountByPercent = (gross * percent) / 100;

  // Regra: usar apenas um tipo de desconto por vez para evitar desconto duplicado
  // Prioridade: se discountPercent > 0, usa percentual; caso contrário, usa valor fixo
  let discount: number;
  if (percent > 0) {
    discount = discountByPercent;
  } else {
    discount = discountByValue;
  }

  // Regra única: desconto nunca pode ultrapassar o bruto
  discount = Math.min(gross, discount);
  const subtotal = gross;
  const total = gross - discount;

  return { gross, subtotal, discount, discountByValue, discountByPercent, total };
}

export function computeSaleTotals(items: SaleLineItemLike[]): SaleTotals {
  const itemsCount = Array.isArray(items) ? items.length : 0;
  const qtyTotal = (Array.isArray(items) ? items : []).reduce(
    (acc, i) => acc + clampMin(clampNumber(i?.qty, 0), 0),
    0
  );

  return (Array.isArray(items) ? items : []).reduce<SaleTotals>(
    (acc, item) => {
      const line = computeSaleLine(item);
      acc.subtotal += line.subtotal;
      acc.discountTotal += line.discount;
      acc.total += line.total;
      return acc;
    },
    { itemsCount, qtyTotal, subtotal: 0, discountTotal: 0, total: 0 }
  );
}

