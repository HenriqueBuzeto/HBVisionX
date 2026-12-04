import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetchAction, apiFetchList, ApiListResult } from "@/lib/apiFetch";

export type StockTransferItemRow = {
  id: string;
  productId: string;
  productName?: string;
  productSku?: string;
  productVariantId?: string | null;
  requestedQuantity: number;
  approvedQuantity: number;
  dispatchedQuantity: number;
  receivedQuantity: number;
  damagedQuantity: number;
  rejectedQuantity: number;
  unitCost?: number | null;
};

export type StockTransferDiscrepancyRow = {
  id: string;
  stockTransferItemId: string;
  productId: string;
  discrepancyType: "SHORTAGE" | "EXCESS" | "DAMAGED" | string;
  discrepancyQuantity: number;
  expectedQuantity: number;
  receivedQuantity: number;
  reason: string;
  notes?: string;
  status: string;
  reportedAt: string;
};

export type StockTransferRow = {
  id: string;
  createdAt: string;
  transferNumber: string;
  originBranchId: string;
  originBranchName?: string;
  originBranchCnpj?: string;
  originWarehouseId: string;
  originWarehouseName?: string;
  destinationBranchId: string;
  destinationBranchName?: string;
  destinationBranchCnpj?: string;
  destinationWarehouseId: string;
  destinationWarehouseName?: string;
  legalClassification: string;
  status: string;
  fiscalStatus: string;
  fiscalDocumentKey?: string | null;
  fiscalOperationNature?: string | null;
  reason?: string | null;
  notes?: string | null;
  requestedAt?: string | null;
  approvedAt?: string | null;
  dispatchedAt?: string | null;
  receivedAt?: string | null;
  totalItemsCount: number;
  totalDispatchedQuantity: number;
  totalReceivedQuantity: number;
  hasDiscrepancy: boolean;
  discrepanciesCount: number;
  items: StockTransferItemRow[];
  discrepancies: StockTransferDiscrepancyRow[];
};

export type TransferFilter = {
  page?: number;
  pageSize?: number;
  status?: string;
  legalClassification?: string;
  originBranchId?: string;
  destinationBranchId?: string;
  search?: string;
  startDate?: string;
  endDate?: string;
};

export type ClassifyTransferPayload = {
  originBranchId: string;
  originWarehouseId: string;
  destinationBranchId: string;
  destinationWarehouseId: string;
};

export type ClassificationResult = {
  isAllowed: boolean;
  classification: string;
  description: string;
  requiresFiscalDocument: boolean;
  recommendedFiscalOperation: string;
  blockReason?: string;
  originCnpj?: string;
  destinationCnpj?: string;
  originCnpjRoot?: string;
  destinationCnpjRoot?: string;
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
  reason?: string;
  notes?: string;
};

export type ApproveTransferPayload = {
  transferId: string;
  notes?: string;
};

export type CancelTransferPayload = {
  transferId: string;
  reason: string;
};

export type DispatchTransferPayload = {
  transferId: string;
  notes?: string;
};

export type ReceiveTransferItemPayload = {
  transferItemId: string;
  receivedQuantity: number;
  damagedQuantity?: number;
  shortageQuantity?: number;
  excessQuantity?: number;
  notes?: string;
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

export function useClassifyStockTransfer() {
  return useMutation<ClassificationResult, Error, ClassifyTransferPayload>({
    mutationFn: async (payload) => {
      const res = await fetch("/api/stock/transfers/classify", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload)
      });
      if (!res.ok) {
        const error = await res.json().catch(() => ({}));
        throw new Error(error.message || "Falha ao classificar transferência");
      }
      return res.json();
    }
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

export function useApproveStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async ({ transferId, notes }: ApproveTransferPayload) => {
      return apiFetchAction(`/api/stock/transfers/${transferId}/approve`, {
        method: "POST",
        body: { notes }
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
    }
  });
}

export function useCancelStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async ({ transferId, reason }: CancelTransferPayload) => {
      return apiFetchAction(`/api/stock/transfers/${transferId}/cancel`, {
        method: "POST",
        body: { reason }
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
      return apiFetchAction(`/api/stock/transfers/${payload.transferId}/dispatch`, {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
    }
  });
}

export function useReceiveStockTransfer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (payload: ReceiveTransferPayload) => {
      return apiFetchAction(`/api/stock/transfers/${payload.transferId}/receive`, {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["stock-transfers"] });
    }
  });
}
