"use client";

import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

export interface ConsignmentAgreementSummary extends Record<string, unknown> {
  id: string;
  agreementNumber: string;
  modality: string;
  branchId: string;
  branchName: string;
  partnerName: string;
  status: string;
  fiscalStatus: string;
  startDate: string;
  endDate?: string;
  totalProducts: number;
  totalQuantity: number;
  totalSoldQuantity: number;
  totalReturnedQuantity: number;
  totalAgreedValue: number;
  createdAt: string;
}

export interface ConsignmentItemDetail {
  id: string;
  productId: string;
  productName: string;
  productSku: string;
  productVariantId?: string;
  agreedQuantity: number;
  receivedOrShippedQuantity: number;
  soldQuantity: number;
  returnedQuantity: number;
  availableQuantity: number;
  unitAgreedPrice: number;
  unitCost?: number;
}

export interface ConsignmentEventDetail {
  id: string;
  eventType: string;
  description: string;
  userId: string;
  metadataJson?: string;
  createdAt: string;
}

export interface ConsignmentAgreementDetail {
  id: string;
  agreementNumber: string;
  modality: string;
  branchId: string;
  branchName: string;
  warehouseId: string;
  warehouseName: string;
  supplierId?: string;
  supplierName?: string;
  supplierDocument?: string;
  partnerBranchId?: string;
  partnerBranchName?: string;
  partnerBranchCnpj?: string;
  startDate: string;
  endDate?: string;
  status: string;
  fiscalStatus: string;
  fiscalDocumentId?: string;
  fiscalDocumentKey?: string;
  commissionPercentage: number;
  settlementTerms?: string;
  notes?: string;
  version: number;
  createdAt: string;
  updatedAt: string;
  items: ConsignmentItemDetail[];
  events: ConsignmentEventDetail[];
}

export function useConsignmentDetail(id?: string) {
  return useQuery({
    queryKey: ["stock-consignment-detail", id],
    queryFn: async () => {
      if (!id) return null;
      const res = await fetch(`/api/stock/consignments/${id}`);
      if (!res.ok) throw new Error("Erro ao carregar detalhes do contrato de consignação.");
      return (await res.json()) as ConsignmentAgreementDetail;
    },
    enabled: !!id,
  });
}

export function useConsignmentAgreements(filters?: { branchId?: string; modality?: string; status?: string; search?: string }) {
  const queryClient = useQueryClient();

  const query = useQuery({
    queryKey: ["stock-consignments", filters],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (filters?.branchId) params.append("branchId", filters.branchId);
      if (filters?.modality) params.append("modality", filters.modality);
      if (filters?.status) params.append("status", filters.status);
      if (filters?.search) params.append("search", filters.search);

      const res = await fetch(`/api/stock/consignments?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar contratos de consignação.");
      return (await res.json()) as ConsignmentAgreementSummary[];
    },
  });

  const createConsignment = useMutation({
    mutationFn: async (payload: any) => {
      const res = await fetch("/api/stock/consignments", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao criar consignação.");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
    },
  });

  const activateConsignment = useMutation({
    mutationFn: async ({ id, fiscalDocumentKey }: { id: string; fiscalDocumentKey?: string }) => {
      const res = await fetch(`/api/stock/consignments/${id}/activate`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ fiscalDocumentKey }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao ativar consignação.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
      queryClient.invalidateQueries({ queryKey: ["stock-consignment-detail", variables.id] });
    },
  });

  const recordSale = useMutation({
    mutationFn: async ({ id, items }: { id: string; items: any[] }) => {
      const res = await fetch(`/api/stock/consignments/${id}/sales`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ items }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao registrar venda consignada.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
      queryClient.invalidateQueries({ queryKey: ["stock-consignment-detail", variables.id] });
    },
  });

  const recordReturn = useMutation({
    mutationFn: async ({ id, items }: { id: string; items: any[] }) => {
      const res = await fetch(`/api/stock/consignments/${id}/returns`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ items }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao registrar devolução consignada.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
      queryClient.invalidateQueries({ queryKey: ["stock-consignment-detail", variables.id] });
    },
  });

  const settleConsignment = useMutation({
    mutationFn: async ({ id, fiscalDocumentKey, notes }: { id: string; fiscalDocumentKey?: string; notes?: string }) => {
      const res = await fetch(`/api/stock/consignments/${id}/settle`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ fiscalDocumentKey, notes }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao liquidar acerto consignado.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
      queryClient.invalidateQueries({ queryKey: ["stock-consignment-detail", variables.id] });
    },
  });

  const cancelConsignment = useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason?: string }) => {
      const res = await fetch(`/api/stock/consignments/${id}/cancel`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ reason }),
      });
      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.errorMessage || err.message || "Erro ao cancelar contrato de consignação.");
      }
      return res.json();
    },
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["stock-consignments"] });
      queryClient.invalidateQueries({ queryKey: ["stock-consignment-detail", variables.id] });
    },
  });

  return {
    ...query,
    createConsignment,
    activateConsignment,
    recordSale,
    recordReturn,
    settleConsignment,
    cancelConsignment,
  };
}
