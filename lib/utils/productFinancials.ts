/**
 * Canonical product pricing and margin calculation utility for ERP Enterprise.
 * 
 * Rules:
 * - If cost is null or undefined: cost is "Não informado", margin/markup/profit are null ("—").
 * - If cost is 0: cost is real 0 (R$ 0,00), margin is 100% (if price > 0), markup is null ("—") to avoid division by zero.
 * - If cost > 0 and price > 0:
 *     profit = price - cost
 *     margin = ((price - cost) / price) * 100
 *     markup = ((price - cost) / cost) * 100
 * - If canViewCost is false: all cost/margin fields return "Sem permissão" (fail-closed).
 */

export interface ProductFinancialsParams {
  price?: number | null;
  cost?: number | null;
  canViewCost?: boolean;
}

export interface ProductFinancials {
  hasCost: boolean;
  cost: number | null;
  costLabel: string;
  price: number;
  profit: number | null;
  margin: number | null;
  markup: number | null;
  costFormatted: string;
  priceFormatted: string;
  profitFormatted: string;
  marginFormatted: string;
  markupFormatted: string;
}

export function formatBrlCurrency(value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return "—";
  }
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function calculateProductFinancials(params: ProductFinancialsParams): ProductFinancials;
export function calculateProductFinancials(
  price: number | null | undefined,
  cost: number | null | undefined,
  canViewCost?: boolean
): ProductFinancials;
export function calculateProductFinancials(
  priceOrParams?: number | null | ProductFinancialsParams,
  costInput?: number | null,
  canViewCostInput?: boolean
): ProductFinancials {
  let priceVal: number | null | undefined;
  let costVal: number | null | undefined;
  let canViewCost = true;

  if (typeof priceOrParams === "object" && priceOrParams !== null && !("toFixed" in priceOrParams)) {
    priceVal = priceOrParams.price;
    costVal = priceOrParams.cost;
    canViewCost = priceOrParams.canViewCost ?? true;
  } else {
    priceVal = priceOrParams as number | null | undefined;
    costVal = costInput;
    canViewCost = canViewCostInput ?? true;
  }

  const price = priceVal !== null && priceVal !== undefined && Number.isFinite(priceVal) && priceVal >= 0
    ? priceVal
    : 0;

  if (!canViewCost) {
    return {
      hasCost: false,
      cost: null,
      costLabel: "Sem permissão",
      price,
      profit: null,
      margin: null,
      markup: null,
      costFormatted: "Sem permissão",
      priceFormatted: formatBrlCurrency(price),
      profitFormatted: "Sem permissão",
      marginFormatted: "Sem permissão",
      markupFormatted: "Sem permissão"
    };
  }

  const hasCost = costVal !== null && costVal !== undefined && Number.isFinite(costVal) && costVal >= 0;
  const cost = hasCost ? costVal! : null;

  let profit: number | null = null;
  let margin: number | null = null;
  let markup: number | null = null;

  if (hasCost && cost !== null) {
    profit = price - cost;
    margin = price > 0 ? ((price - cost) / price) * 100 : 0;
    markup = cost > 0 ? ((price - cost) / cost) * 100 : null;
  }

  const costLabel = hasCost && cost !== null ? formatBrlCurrency(cost) : "Não informado";

  return {
    hasCost,
    cost,
    costLabel,
    price,
    profit,
    margin,
    markup,
    costFormatted: costLabel,
    priceFormatted: formatBrlCurrency(price),
    profitFormatted: profit !== null ? formatBrlCurrency(profit) : "—",
    marginFormatted: margin !== null ? `${margin.toFixed(1).replace(".", ",")}%` : "—",
    markupFormatted: markup !== null ? `${markup.toFixed(1).replace(".", ",")}%` : "—"
  };
}

/**
 * Standard origin codes mapping according to Brazilian Tax Legislation (Tabela A - CST/CSOSN).
 */
export const ORIGEM_MERCADORIA_MAP: Record<number, string> = {
  0: "0 — Nacional",
  1: "1 — Estrangeira - Importação direta",
  2: "2 — Estrangeira - Adquirida no mercado interno",
  3: "3 — Nacional com Conteúdo de Importação > 40%",
  4: "4 — Nacional com produção em conformidade com processos básicos",
  5: "5 — Nacional com Conteúdo de Importação <= 40%",
  6: "6 — Estrangeira - Importação direta sem similar nacional",
  7: "7 — Estrangeira - Mercado interno sem similar nacional",
  8: "8 — Nacional com Conteúdo de Importação > 70%"
};

export function formatOrigemMercadoria(code: number | string | null | undefined): string {
  if (code === null || code === undefined || code === "") return "Não informada";
  const num = typeof code === "string" ? parseInt(code, 10) : code;
  if (Number.isNaN(num)) return String(code);
  return ORIGEM_MERCADORIA_MAP[num] ?? `${num} — Origem ${num}`;
}

/**
 * Sanitiza strings para exibição segura na interface do usuário,
 * removendo sequências de caracteres de interrogação/substituição órfãos (ex: "???", "")
 * resultantes de legados corrompidos ou placeholders incompletos, preservando o restante do texto legível.
 */
export function cleanDisplayString(value: string | null | undefined, fallback: string = "—"): string {
  if (!value || typeof value !== "string") return fallback;
  
  // 1. Tenta recuperar mojibake clássico caso UTF-8 tenha sido decodificado como Windows-1252 ou ISO-8859-1
  let text = value;
  try {
    if (/[\u00C0-\u00FF]/.test(text) && !/[\uFFFD]/.test(text)) {
      const bytes = Uint8Array.from([...text].map(ch => ch.charCodeAt(0) & 0xff));
      const decoded = new TextDecoder("utf-8", { fatal: true }).decode(bytes);
      if (decoded && decoded !== text) {
        text = decoded;
      }
    }
  } catch {
    // Mantém text original se não for mojibake UTF-8 válido
  }

  // 2. Substitui sequências corrompidas comuns de encoding em português (ex: ARMAO -> ARMAÇÃO,  -> ÇÃ)
  text = text
    .replace(/\uFFFD{2,}/g, "ÇÃ")
    .replace(/\uFFFD/g, "")
    .replace(/\?{2,}/g, " ")
    .trim();

  return text.length > 0 ? text : fallback;
}

