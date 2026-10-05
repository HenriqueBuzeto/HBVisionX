export type PaymentMethod =
  | "dinheiro"
  | "pix"
  | "debito"
  | "credito"
  | "boleto"
  | "transferencia"
  | "outros";

export type FinancialKpi = {
  id: string;
  title: string;
  value: number;
  format: "currency" | "number" | "percent";
  iconName: string;
  changePercent?: number; // e.g. +8.4 or -3.2
  changeLabel?: string;  // e.g. "Últimos 30 dias"
  sparklineData?: number[]; // last 10-30 data points
  tooltip?: string;
};

export type FinancialInsight = {
  id: string;
  type: "info" | "warning" | "error" | "success";
  message: string;
  actionLabel?: string;
  onAction?: () => void;
};

export type FinancialActionCard = {
  id: string;
  label: string;
  description?: string;
  iconName: string;
  onClick: () => void;
  variant?: "default" | "secondary" | "outline" | "cyan";
};

export type DatePeriod = "today" | "yesterday" | "7days" | "30days" | "90days" | "year" | "custom";

export type FinancialFilterState = {
  period: DatePeriod;
  startDate?: string;
  endDate?: string;
  branchId?: string;
  bankAccountId?: string;
  costCenterId?: string;
  categoryId?: string;
  paymentMethod?: string;
  status?: string;
  searchQuery?: string;
};
