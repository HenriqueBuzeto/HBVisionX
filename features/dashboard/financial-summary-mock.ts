import { startOfDay, isBefore, isSameDay } from "date-fns";
import type {
  FinancialAccountRow,
  FinancialChartPoint,
  FinancialPeriod,
  FinancialSummaryPayload
} from "./financial-summary-types";

function emptyPoints(): FinancialChartPoint[] {
  return [];
}

export function getFinancialSummaryPayload(period: FinancialPeriod, branch: string): FinancialSummaryPayload {
  return {
    kpis: {
      cashOnHand: 0,
      projectedBalance: 0,
      income: 0,
      expense: 0,
      overdueReceivables: 0,
      overduePayables: 0
    },
    cashFlow: emptyPoints(),
    incomeVsExpense: emptyPoints(),
    receivables: [] as FinancialAccountRow[],
    payables: [] as FinancialAccountRow[]
  };
}

export function dueStatusLabel(dueAt: string) {
  const today = startOfDay(new Date());
  const d = startOfDay(new Date(dueAt));
  if (isBefore(d, today)) return "Atrasado";
  if (isSameDay(d, today)) return "Hoje";
  return "No prazo";
}
