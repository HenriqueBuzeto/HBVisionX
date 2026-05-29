import type { IndicatorsPayload, IndicatorsRole } from "./indicators-types";

export function getIndicatorsPayload(role: IndicatorsRole): IndicatorsPayload {
  return {
    role,
    title: "Indicadores",
    subtitle: "",
    kpis: [],
    overdueTrend: [],
    serviceOrdersByStage: [],
    overdueAccounts: [],
    serviceOrders: [],
    criticalStock: []
  };
}
