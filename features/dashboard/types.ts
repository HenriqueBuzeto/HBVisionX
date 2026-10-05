export type DashboardRole = "gerente" | "vendedor";

export type KpiTrend = "up" | "down" | "neutral" | "positive" | "negative";

export type KpiItem = {
  id: string;
  label: string;
  value: string;
  delta?: string;
  trend?: KpiTrend;
  tone?: "default" | "success" | "warning" | "danger";
  comparisonLabel?: string;
  comparisonValue?: string;
  sparkline?: number[];
};

export type ChartPoint = {
  label: string;
  value: number;
  value2?: number;
};

export type RecentSale = {
  id: string;
  customer: string;
  seller: string;
  branch: string;
  amount: number;
  paymentMethod: string;
  status: "concluida" | "pendente" | "cancelada";
  createdAt: string;
};

export type AlertItem = {
  id: string;
  title: string;
  subtitle?: string;
  level: "info" | "warning" | "danger" | "success";
};

export type DashboardPayload = {
  role: DashboardRole;
  greeting: string;
  strategicKpis: KpiItem[];
  operationalKpis: KpiItem[];
  salesEvolution: ChartPoint[];
  monthlyComparison: ChartPoint[];
  paymentMix: ChartPoint[];
  topCategories: ChartPoint[];
  goalProgress: {
    label: string;
    current: number;
    target: number;
    unit?: string;
  };
  alerts: AlertItem[];
  recentSales: RecentSale[];
};

