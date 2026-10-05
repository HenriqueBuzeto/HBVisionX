import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetchAction, apiFetchList, ApiListResult } from "@/lib/apiFetch";

export type StockTransferItemRow = {
  id: string;
  productId: string;
  productVariantId?: string | null;
  requestedQuantity: number;
  approvedQuantity: number;
  dispatchedQuantity: number;
  receivedQuantity: number;
  rejectedQuantity: number;
};

export type StockTransferRow = {
  id: string;
  createdAt: string;
  transferNumber: string;
  originBranchId: string;
  originWarehouseId: string;
  destinationBranchId: string;
  destinationWarehouseId: string;
  status: string; 
  notes?: string;
  items: StockTransferItemRow[];
};

export type TransferFilter = {
  page?: number;
  pageSize?: number;
  status?: string;
  originBranchId?: string;
  destinationBranchId?: string;
  search?: string;
  startDate?: string;
  endDate?: string;
};

export type RequestTransferItemPayload = {
  productId: string;
  productVariantId?: string | null;
  requestedQuantity: number;
};

export type RequestTransferPayload = {
  originBranchId: string;
  originWarehouseId: string;
  destinationBranchId: string;
  destinationWarehouseId: string;
  items: RequestTransferItemPayload[];
  notes?: string;
};

export type DispatchTransferPayload = {
  transferId: string;
  notes?: string;
};

export type ReceiveTransferItemPayload = {
  transferItemId: string;
  receivedQuantity: number;
};

export type ReceiveTransferPayload = {
  transferId: string;
  items: ReceiveTransferItemPayload[];
  notes?: string;
};

export function useStockTransfers(filters: TransferFilter) {
  return useQuery<ApiListResult<StockTransferRow>>({
    queryKey: ["stock-transfers", filters],
    queryFn: async () => {
      return apiFetchList<StockTransferRow>("/api/stock/transfers", {
        query: filters as Record<string, string | number>
      });
    },
    staleTime: 10_000,
  });
}

export function useRequestStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (payload: RequestTransferPayload) => {
      return apiFetchAction("/api/stock/transfers", {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
    }
  });
}

export function useDispatchStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (payload: DispatchTransferPayload) => {
      const { transferId, ...body } = payload;
      return apiFetchAction(`/api/stock/transfers/${transferId}/dispatch`, {
        method: "POST",
        body
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
      qc.invalidateQueries({ queryKey: ["stock-balances"] });
      qc.invalidateQueries({ queryKey: ["stock-movements"] });
    }
  });
}

export function useReceiveStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (payload: ReceiveTransferPayload) => {
      const { transferId, ...body } = payload;
      return apiFetchAction(`/api/stock/transfers/${transferId}/receive`, {
        method: "POST",
        body
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
      qc.invalidateQueries({ queryKey: ["stock-balances"] });
      qc.invalidateQueries({ queryKey: ["stock-movements"] });
    }
  });
}
