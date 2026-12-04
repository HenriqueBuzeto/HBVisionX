"use client";

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

export interface OpticalConditionalSummary extends Record<string, unknown> {
  id: string;
  conditionalNumber: string;
  branchId: string;
  branchName: string;
  customerId: string;
  customerName: string;
  customerPhone?: string;
  status: string;
  fiscalFramework: string;
  fiscalStatus: string;
  dispatchedAt?: string;
  dueDate: string;
  totalItems: number;
  totalDeliveredQuantity: number;
  totalReturnedQuantity: number;
  totalConvertedQuantity: number;
  totalReferenceValue: number;
  createdAt: string;
}

export interface OpticalConditionalDetailItem {
  id: string;
  productId: string;
  productName: string;
  productSku: string;
  productVariantId?: string;
  deliveredQuantity: number;
  returnedQuantity: number;
  convertedQuantity: number;
  damagedQuantity: number;
  pendingQuantity: number;
  referencePrice: number;
  unitCost?: number;
  returnInspectionNotes?: string;
}

export interface OpticalConditionalDetailEvent {
  id: string;
  eventType: string;
  description: string;
  userId: string;
  createdAt: string;
}

export interface OpticalConditionalDetail {
  id: string;
  conditionalNumber: string;
  branchId: string;
  branchName: string;
  warehouseId: string;
  warehouseName: string;
  customerId: string;
  customerName: string;
  customerDocument?: string;
  customerPhone?: string;
  responsibleUserId: string;
  dispatchedAt?: string;
  dueDate: string;
  fiscalDueDate?: string;
  status: string;
  fiscalFramework: string;
  fiscalStatus: string;
  fiscalDocumentId?: string;
  fiscalDocumentKey?: string;
  termAcceptedHash?: string;
  termAcceptedAt?: string;
  notes?: string;
  createdAt: string;
  updatedAt: string;
  items: OpticalConditionalDetailItem[];
  events: OpticalConditionalDetailEvent[];
}

export function useOpticalConditionalDetail(id: string | null) {
  return useQuery({
    queryKey: ["stock-conditional-detail", id],
    queryFn: async () => {
      if (!id) return null;
      const res = await fetch(`/api/stock/conditionals/${id}`);
      if (!res.ok) throw new Error("Erro ao carregar detalhes da condicional.");
      return (await res.json()) as OpticalConditionalDetail;
    },
    enabled: !!id,
  });
}

export function useOpticalConditionals(filters?: { branchId?: string; status?: string; search?: string }) {
  const queryClient = useQueryClient();

  const query = useQuery({
    queryKey: ["stock-conditionals", filters],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (filters?.branchId) params.append("branchId", filters.branchId);
      if (filters?.status) params.append("status", filters.status);
      if (filters?.search) params.append("search", filters.search);

      const res = await fetch(`/api/stock/conditionals?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar condicionais ópticas.");
      return (await res.json()) as OpticalConditionalSummary[];
    },
  });

  const createConditional = useMutation({
    mutationFn: async (payload: any) => {
      const res = await fetch("/api/stock/conditionals", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao criar condicional.");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-conditionals"] });
    },
  });

  const dispatchConditional = useMutation({
    mutationFn: async ({ id, termAcceptedHash }: { id: string; termAcceptedHash?: string }) => {
      const res = await fetch(`/api/stock/conditionals/${id}/dispatch`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ termAcceptedHash }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao despachar condicional.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-conditionals"] });
      queryClient.invalidateQueries({ queryKey: ["stock-conditional-detail", variables.id] });
    },
  });

  const returnConditional = useMutation({
    mutationFn: async ({ id, items }: { id: string; items: any[] }) => {
      const res = await fetch(`/api/stock/conditionals/${id}/return`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ items }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao registrar devolução.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-conditionals"] });
      queryClient.invalidateQueries({ queryKey: ["stock-conditional-detail", variables.id] });
    },
  });

  const convertToSale = useMutation({
    mutationFn: async ({ id, items }: { id: string; items: any[] }) => {
      const res = await fetch(`/api/stock/conditionals/${id}/convert`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ items }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao converter em venda.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-conditionals"] });
      queryClient.invalidateQueries({ queryKey: ["stock-conditional-detail", variables.id] });
    },
  });

  const cancelConditional = useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason?: string }) => {
      const res = await fetch(`/api/stock/conditionals/${id}/cancel`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ reason }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao cancelar condicional.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-conditionals"] });
      queryClient.invalidateQueries({ queryKey: ["stock-conditional-detail", variables.id] });
    },
  });

  return {
    ...query,
    createConditional,
    dispatchConditional,
    returnConditional,
    convertToSale,
    cancelConditional,
  };
}
