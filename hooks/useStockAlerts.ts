import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

export interface StockAlertItem extends Record<string, unknown> {
  id: string;
  tenantId: string;
  branchId: string;
  branchName: string;
  productId?: string;
  productName?: string;
  productSku?: string;
  category: string;
  type: string;
  severity: "CRITICAL" | "HIGH" | "MEDIUM" | "LOW";
  title: string;
  description: string;
  status: "OPEN" | "ACKNOWLEDGED" | "IN_PROGRESS" | "RESOLVED" | "REOPENED";
  recommendedAction: string;
  referenceId?: string;
  referenceType?: string;
  referenceNumber?: string;
  detectedAt: string;
  acknowledgedAt?: string;
  acknowledgedBy?: string;
  acknowledgedByName?: string;
  resolvedAt?: string;
  resolvedBy?: string;
  resolutionNotes?: string;
}

export interface StockAlertsKpis {
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  openCount: number;
  awaitingActionCount: number;
  overdueCount: number;
  resolvedInPeriodCount: number;
  integrityDiscrepanciesCount: number;
  totalAlerts: number;
}

export interface UseStockAlertsParams {
  branchId?: string;
  category?: string;
  severity?: string;
  status?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export function useStockAlerts(params: UseStockAlertsParams = {}) {
  const queryClient = useQueryClient();

  const queryParams = new URLSearchParams();
  if (params.branchId) queryParams.set("branchId", params.branchId);
  if (params.category && params.category !== "all") queryParams.set("category", params.category);
  if (params.severity && params.severity !== "all") queryParams.set("severity", params.severity);
  if (params.status && params.status !== "all") queryParams.set("status", params.status);
  if (params.search) queryParams.set("search", params.search);
  if (params.page) queryParams.set("page", params.page.toString());
  if (params.pageSize) queryParams.set("pageSize", params.pageSize.toString());

  const alertsQuery = useQuery<StockAlertItem[]>({
    queryKey: ["stock", "alerts", params],
    queryFn: async () => {
      const res = await fetch(`/api/stock-alerts?${queryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar alertas de estoque");
      return res.json();
    },
  });

  const kpisQueryParams = new URLSearchParams();
  if (params.branchId) kpisQueryParams.set("branchId", params.branchId);

  const kpisQuery = useQuery<StockAlertsKpis>({
    queryKey: ["stock", "alerts", "kpis", params.branchId],
    queryFn: async () => {
      const res = await fetch(`/api/stock-alerts/kpis?${kpisQueryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar KPIs de alertas");
      return res.json();
    },
  });

  const actionMutation = useMutation({
    mutationFn: async ({ alertId, action, notes }: { alertId: string; action: string; notes?: string }) => {
      const res = await fetch(`/api/stock-alerts/${encodeURIComponent(alertId)}/action`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ action, notes }),
      });
      if (!res.ok) throw new Error("Erro ao atualizar status do alerta");
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock", "alerts"] });
    },
  });

  return {
    alerts: alertsQuery.data || [],
    totalCount: alertsQuery.data?.length || 0,
    isLoading: alertsQuery.isLoading,
    isError: alertsQuery.isError,
    refetch: alertsQuery.refetch,
    kpis: kpisQuery.data,
    isKpisLoading: kpisQuery.isLoading,
    executeAction: actionMutation.mutateAsync,
    isActionLoading: actionMutation.isPending,
  };
}
