export type PendingOrderStage =
  | "confirmacao"
  | "laboratorio"
  | "producao"
  | "transporte"
  | "pronto_retirada";

export type PendingOrderPriority = "low" | "medium" | "high";

export type PendingOrderRow = {
  id: string;
  code: string;
  createdAt: string; // yyyy-MM-dd
  customer: string;
  branch: string;
  responsible: string;
  stage: PendingOrderStage;
  priority: PendingOrderPriority;
  expectedAt: string; // yyyy-MM-dd
  amount?: number;
  notes?: string;
};

export type PendingOrdersKpis = {
  total: number;
  late: number;
  dueToday: number;
  readyPickup: number;
};

export type PendingOrdersPayload = {
  kpis: PendingOrdersKpis;
  byStage: Array<{ label: string; value: number }>;
  orders: PendingOrderRow[];
};
