export type IndicatorsRole = "gerente" | "vendedor";

export type IndicatorKpi = {
  id: string;
  label: string;
  value: string;
  delta?: string;
  trend?: "up" | "down" | "neutral";
  tone?: "default" | "success" | "warning" | "danger";
};

export type ChartPoint = {
  label: string;
  value: number;
  value2?: number;
};

export type OverdueAccountRow = {
  id: string;
  supplierOrCustomer: string;
  type: "pagar" | "receber";
  amount: number;
  dueDate: string;
  status: "vencida" | "vence_hoje";
};

export type ServiceOrderRow = {
  id: string;
  code: string;
  customer: string;
  lab: string;
  stage: "aberta" | "em_producao" | "em_transporte" | "pronta" | "atrasada";
  promisedAt: string;
  daysLate?: number;
};

export type CriticalStockRow = {
  id: string;
  sku: string;
  product: string;
  location: string;
  onHand: number;
  min: number;
  status: "critico" | "zerado";
};

export type IndicatorsPayload = {
  role: IndicatorsRole;
  title: string;
  subtitle: string;

  kpis: IndicatorKpi[];

  overdueTrend: ChartPoint[];
  serviceOrdersByStage: ChartPoint[];

  overdueAccounts: OverdueAccountRow[];
  serviceOrders: ServiceOrderRow[];
  criticalStock: CriticalStockRow[];
};
