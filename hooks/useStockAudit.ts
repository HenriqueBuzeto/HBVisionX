import { useQuery } from "@tanstack/react-query";

export interface OperationalAuditItem extends Record<string, unknown> {
  movementId: string;
  date: string;
  operationType: string;
  productId: string;
  productName: string;
  sku?: string;
  variantName?: string;
  branchId: string;
  branchName: string;
  warehouseId?: string;
  warehouseName?: string;
  physicalBefore: number;
  physicalDelta: number;
  physicalAfter: number;
  reservedBefore: number;
  reservedDelta: number;
  reservedAfter: number;
  unitCost?: number;
  valueDelta?: number;
  referenceType?: string;
  referenceId?: string;
  documentNumber?: string;
  userId?: string;
  userName?: string;
  reason?: string;
  notes?: string;
  status: string;
  isReversal: boolean;
  reversalOfMovementId?: string;
}

export interface StockAuditKpis {
  totalEventsInPeriod: number;
  criticalOperationsCount: number;
  approvalsCount: number;
  reversalsCount: number;
  adjustmentsCount: number;
  integrityEventsCount: number;
}

export interface StockIntegrityReconciliation extends Record<string, unknown> {
  productId: string;
  productName: string;
  sku?: string;
  branchId: string;
  branchName: string;
  currentStockBalancePhysical: number;
  reconciledLedgerSumPhysical: number;
  discrepancyPhysical: number;
  currentStockBalanceReserved: number;
  activeReservationsSum: number;
  discrepancyReserved: number;
  hasDiscrepancy: boolean;
  diagnosis: string;
  recommendedAction: string;
}

export interface UseStockAuditParams {
  branchId?: string;
  productId?: string;
  userId?: string;
  operationType?: string;
  startDate?: string;
  endDate?: string;
  search?: string;
  page?: number;
  pageSize?: number;
  onlyDiscrepancies?: boolean;
}

export function useStockAudit(params: UseStockAuditParams = {}) {
  const queryParams = new URLSearchParams();
  if (params.branchId) queryParams.set("branchId", params.branchId);
  if (params.productId) queryParams.set("productId", params.productId);
  if (params.userId) queryParams.set("userId", params.userId);
  if (params.operationType && params.operationType !== "all") queryParams.set("operationType", params.operationType);
  if (params.startDate) queryParams.set("startDate", params.startDate);
  if (params.endDate) queryParams.set("endDate", params.endDate);
  if (params.search) queryParams.set("search", params.search);
  if (params.page) queryParams.set("page", params.page.toString());
  if (params.pageSize) queryParams.set("pageSize", params.pageSize.toString());

  const auditQuery = useQuery<{ items: OperationalAuditItem[]; totalCount: number; page: number; pageSize: number }>({
    queryKey: ["stock", "audit", "operational", params],
    queryFn: async () => {
      const res = await fetch(`/api/stock-audit/operational?${queryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar auditoria operacional de estoque");
      return res.json();
    },
  });

  const kpisQueryParams = new URLSearchParams();
  if (params.branchId) kpisQueryParams.set("branchId", params.branchId);
  if (params.startDate) kpisQueryParams.set("startDate", params.startDate);
  if (params.endDate) kpisQueryParams.set("endDate", params.endDate);

  const kpisQuery = useQuery<StockAuditKpis>({
    queryKey: ["stock", "audit", "kpis", params.branchId, params.startDate, params.endDate],
    queryFn: async () => {
      const res = await fetch(`/api/stock-audit/kpis?${kpisQueryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar KPIs de auditoria");
      return res.json();
    },
  });

  const reconciliationQuery = useQuery<StockIntegrityReconciliation[]>({
    queryKey: ["stock", "audit", "reconciliation", params.branchId, params.productId, params.onlyDiscrepancies],
    queryFn: async () => {
      const q = new URLSearchParams();
      if (params.branchId) q.set("branchId", params.branchId);
      if (params.productId) q.set("productId", params.productId);
      if (params.onlyDiscrepancies) q.set("onlyDiscrepancies", "true");
      const res = await fetch(`/api/stock-audit/reconciliation?${q.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar reconciliação de integridade");
      return res.json();
    },
  });

  const filteredReconciliations = (reconciliationQuery.data || []).filter(item => {
    if (params.onlyDiscrepancies && !item.hasDiscrepancy) return false;
    if (params.search) {
      const s = params.search.toLowerCase();
      return item.productName.toLowerCase().includes(s) || (item.sku && item.sku.toLowerCase().includes(s));
    }
    return true;
  });

  return {
    items: auditQuery.data?.items || [],
    totalCount: auditQuery.data?.totalCount || 0,
    page: auditQuery.data?.page || 1,
    pageSize: auditQuery.data?.pageSize || 20,
    isLoading: auditQuery.isLoading,
    isError: auditQuery.isError,
    refetch: auditQuery.refetch,
    kpis: kpisQuery.data,
    isKpisLoading: kpisQuery.isLoading,
    reconciliations: filteredReconciliations,
    reconciliationTotalCount: filteredReconciliations.length,
    isReconciliationLoading: reconciliationQuery.isLoading,
    refetchReconciliation: reconciliationQuery.refetch,
    refetchAll: () => {
      auditQuery.refetch();
      kpisQuery.refetch();
      reconciliationQuery.refetch();
    }
  };
}
