import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetchAction, apiFetchList, ApiListResult } from "@/lib/apiFetch";

export type StockReservationRow = {
  id: string;
  createdAt: string;
  branchId: string;
  warehouseId: string;
  productId: string;
  productVariantId?: string;
  productName: string;
  sku?: string;
  quantity: number;
  consumedQuantity: number;
  releasedQuantity: number;
  expiresAt?: string;
  status: string; // ACTIVE, CONSUMED, PARTIALLY_CONSUMED, RELEASED, EXPIRED, CANCELED
  referenceType: string;
  referenceId: string;
  reservedBy?: string;
};

export type ReservationFilter = {
  page?: number;
  pageSize?: number;
  status?: string;
  branchId?: string;
  warehouseId?: string;
  productId?: string;
  referenceType?: string;
};

export type CreateReservationPayload = {
  branchId: string;
  warehouseId: string;
  productId: string;
  productVariantId?: string | null;
  quantity: number;
  referenceType: string;
  referenceId: string;
  expiresAt?: string | null;
};

export type ReleaseReservationPayload = {
  reservationId?: string; // used internally by UI
  quantityToRelease: number;
};

export type ConsumeReservationPayload = {
  reservationId?: string; // used internally by UI
  quantityToConsume: number;
  consumerReferenceType: string;
  consumerReferenceId: string;
};

export function useStockReservations(filters: ReservationFilter) {
  return useQuery<ApiListResult<StockReservationRow>>({
    queryKey: ["stock-reservations", filters],
    queryFn: async () => {
      // Proxy or Backend direct
      return apiFetchList<StockReservationRow>("/api/stock/reservations", {
        query: filters as Record<string, string | number>
      });
    },
    staleTime: 10_000,
  });
}

export function useCreateStockReservation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (payload: CreateReservationPayload) => {
      return apiFetchAction("/api/stock/reservations", {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-reservations"] });
    }
  });
}

export function useReleaseStockReservation(id: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (payload: ReleaseReservationPayload) => {
      return apiFetchAction(`/api/stock/reservations/${id}/release`, {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-reservations"] });
    }
  });
}

export function useConsumeStockReservation(id: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (payload: ConsumeReservationPayload) => {
      return apiFetchAction(`/api/stock/reservations/${id}/consume`, {
        method: "POST",
        body: payload
      });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-reservations"] });
    }
  });
}
