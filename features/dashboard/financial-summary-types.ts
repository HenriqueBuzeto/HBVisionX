export type FinancialPeriod = "today" | "week" | "month" | "quarter";

export type FinancialRowType = "receber" | "pagar";

export type FinancialRowStatus = "vencida" | "vence_hoje" | "futura" | "paga" | "recebida";

export type FinancialAccountRow = {
  id: string;
  type: FinancialRowType;
  title: string;
  party: string;
  branch: string;
  amount: number;
  dueAt: string; // yyyy-MM-dd
  status: FinancialRowStatus;
  source?: string;
  responsible?: string;
};

export type FinancialChartPoint = {
  label: string;
  value: number;
  value2?: number;
};

export type FinancialKpis = {
  cashOnHand: number;
  projectedBalance: number;
  income: number;
  expense: number;
  overdueReceivables: number;
  overduePayables: number;
};

export type FinancialSummaryPayload = {
  kpis: FinancialKpis;
  cashFlow: FinancialChartPoint[];
  incomeVsExpense: FinancialChartPoint[];
  receivables: FinancialAccountRow[];
  payables: FinancialAccountRow[];
};
