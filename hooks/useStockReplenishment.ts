import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

export interface BranchAvailability {
  branchId: string;
  branchName: string;
  cnpj: string;
  isSameCompany: boolean;
  availableQuantity: number;
  excessQuantity: number;
}

export interface ReplenishmentItem extends Record<string, unknown> {
  productId: string;
  productName: string;
  productSku?: string;
  brandId?: string;
  brandName?: string;
  categoryId?: string;
  categoryName?: string;
  branchId: string;
  branchName: string;
  warehouseId?: string;
  warehouseName?: string;
  currentPhysical: number;
  reservedQuantity: number;
  blockedQuantity: number;
  quarantineQuantity: number;
  availableQuantity: number;
  inTransitQuantity: number;
  pendingPurchasesQuantity: number;
  committedDemandQuantity: number;
  projectedQuantity: number;
  policyId?: string;
  method: "MANUAL" | "MIN_MAX" | "REORDER_POINT" | "ON_DEMAND";
  minimumStock: number;
  maximumStock: number;
  safetyStock: number;
  reorderPoint: number;
  leadTimeDays: number;
  minLotSize: number;
  multipleLotSize: number;
  averageDailyDemand: number;
  suggestedQuantity: number;
  suggestionType: "BUY" | "TRANSFER" | "NONE";
  stockStatus: "STOCKOUT" | "BELOW_MINIMUM" | "NORMAL" | "EXCESS" | "NO_POLICY";
  calculationReason: string;
  preferredSupplierId?: string;
  preferredSupplierName?: string;
  otherBranchesAvailability: BranchAvailability[];
  policyVersion: number;
}

export interface ReplenishmentKpis {
  totalBelowMinimum: number;
  totalStockout: number;
  totalBuySuggestions: number;
  totalTransferSuggestions: number;
  totalExcess: number;
  totalNoPolicy: number;
  totalCapitalNeeded: number;
}

export interface UpsertPolicyInput {
  branchId: string;
  warehouseId?: string;
  productId: string;
  productVariantId?: string;
  method: string;
  minimumStock: number;
  maximumStock: number;
  safetyStock: number;
  reorderPoint?: number;
  leadTimeDays: number;
  reviewPeriodDays: number;
  minLotSize: number;
  multipleLotSize: number;
  preferredSupplierId?: string;
  notes?: string;
  expectedVersion?: number;
}

export interface ApproveSuggestionInput {
  branchId: string;
  productId: string;
  actionType: "BUY" | "TRANSFER";
  quantity: number;
  preferredSupplierId?: string;
  sourceBranchId?: string;
  notes?: string;
}

export interface IgnoreSuggestionInput {
  branchId: string;
  productId: string;
  reason: string;
}

export function useStockReplenishment(params: {
  branchId?: string;
  brandId?: string;
  categoryId?: string;
  stockStatus?: string;
  search?: string;
}) {
  const queryClient = useQueryClient();

  const queryKey = ["stock", "replenishment", params];
  const kpisQueryKey = ["stock", "replenishment", "kpis", params.branchId];

  const itemsQuery = useQuery<ReplenishmentItem[]>({
    queryKey,
    queryFn: async () => {
      const sp = new URLSearchParams();
      if (params.branchId) sp.set("branchId", params.branchId);
      if (params.brandId) sp.set("brandId", params.brandId);
      if (params.categoryId) sp.set("categoryId", params.categoryId);
      if (params.stockStatus && params.stockStatus !== "ALL") sp.set("stockStatus", params.stockStatus);
      if (params.search) sp.set("search", params.search);

      const res = await fetch(`/api/stock/replenishment?${sp.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar dados de reposição");
      return res.json();
    },
  });

  const kpisQuery = useQuery<ReplenishmentKpis>({
    queryKey: kpisQueryKey,
    queryFn: async () => {
      const sp = new URLSearchParams();
      if (params.branchId) sp.set("branchId", params.branchId);
      const res = await fetch(`/api/stock/replenishment/kpis?${sp.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar KPIs");
      return res.json();
    },
  });

  const upsertPolicyMutation = useMutation({
    mutationFn: async (input: UpsertPolicyInput) => {
      const res = await fetch("/api/stock/replenishment/policies", {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(input),
      });
      if (!res.ok) {
        const error = await res.json().catch(() => ({}));
        throw new Error(error.message || "Erro ao salvar política de reposição");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock", "replenishment"] });
    },
  });

  const approveSuggestionMutation = useMutation({
    mutationFn: async (input: ApproveSuggestionInput) => {
      const res = await fetch("/api/stock/replenishment/approve", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(input),
      });
      if (!res.ok) {
        const error = await res.json().catch(() => ({}));
        throw new Error(error.message || "Erro ao aprovar sugestão");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock", "replenishment"] });
    },
  });

  const ignoreSuggestionMutation = useMutation({
    mutationFn: async (input: IgnoreSuggestionInput) => {
      const res = await fetch("/api/stock/replenishment/ignore", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(input),
      });
      if (!res.ok) {
        const error = await res.json().catch(() => ({}));
        throw new Error(error.message || "Erro ao ignorar sugestão");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock", "replenishment"] });
    },
  });

  return {
    items: itemsQuery.data ?? [],
    kpis: kpisQuery.data,
    isLoading: itemsQuery.isLoading || kpisQuery.isLoading,
    isError: itemsQuery.isError || kpisQuery.isError,
    refetch: () => {
      itemsQuery.refetch();
      kpisQuery.refetch();
    },
    upsertPolicy: upsertPolicyMutation.mutateAsync,
    isUpsertingPolicy: upsertPolicyMutation.isPending,
    approveSuggestion: approveSuggestionMutation.mutateAsync,
    isApprovingSuggestion: approveSuggestionMutation.isPending,
    ignoreSuggestion: ignoreSuggestionMutation.mutateAsync,
    isIgnoringSuggestion: ignoreSuggestionMutation.isPending,
  };
}
