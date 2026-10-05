import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetch, apiFetchList, apiFetchAction, ApiListResult } from "@/lib/apiFetch";

export type StockAdjustmentHistoryRow = {
  id: string;
  createdAt: string;
  branchId: string;
  branchName?: string | null;
  productId: string;
  productName: string;
  sku?: string | null;
  physicalBefore: number;
  physicalAfter: number;
  physicalDelta: number;
  reason: string;
  notes?: string | null;
  createdByName?: string | null;
};

export type StockAdjustmentFilter = {
  page?: number;
  pageSize?: number;
  branchId?: string;
  warehouseId?: string;
  productId?: string;
  reasonCode?: string;
  startDate?: string;
  endDate?: string;
};

export type CreateStockAdjustmentPayload = {
  branchId: string;
  warehouseId: string;
  productId: string;
  productVariantId?: string | null;
  targetPhysicalQuantity: number;
  reasonCode: string;
  notes?: string;
};

export function useStockAdjustments(filters: StockAdjustmentFilter) {
  return useQuery<ApiListResult<StockAdjustmentHistoryRow>>({
    queryKey: ["stock-adjustments", filters],
    queryFn: async () => {
      return apiFetchList<StockAdjustmentHistoryRow>("/api/stock/adjustments", {
        query: filters as Record<string, string | number>
      });
    },
    staleTime: 10_000, // Client side caching as requested
  });
}

export function useCreateStockAdjustment() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (payload: CreateStockAdjustmentPayload) => {
      return apiFetchAction("/api/stock/adjustments", {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-adjustments"] });
    }
  });
}
