import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { 
  PurchaseReconciliation,
  PurchaseReconciliationItem,
  PurchaseReconciliationDivergence,
  ResolveDivergenceRequest,
  OverrideDivergenceRequest
} from "../types/purchase-reconciliation";

export const reconciliationKeys = {
  all: ["purchase-reconciliations"] as const,
  lists: () => [...reconciliationKeys.all, "list"] as const,
  list: (filters: Record<string, any>) => [...reconciliationKeys.lists(), filters] as const,
  detail: (id: string) => [...reconciliationKeys.all, "detail", id] as const,
  items: (id: string) => [...reconciliationKeys.detail(id), "items"] as const,
  divergences: (id: string) => [...reconciliationKeys.detail(id), "divergences"] as const,
  history: (id: string) => [...reconciliationKeys.detail(id), "history"] as const,
};

export function usePurchaseReconciliation(id: string) {
  return useQuery<PurchaseReconciliation>({
    queryKey: reconciliationKeys.detail(id),
    queryFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${id}`);
      if (!res.ok) throw new Error("Erro ao carregar conferência.");
      return res.json();
    }
  });
}

export function useResolveDivergence(reconciliationId: string, divergenceId: string) {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: async (data: ResolveDivergenceRequest) => {
      const idempotencyKey = crypto.randomUUID();
      const res = await fetch(`/api/purchase-reconciliations/${reconciliationId}/divergences/${divergenceId}/resolve`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "X-Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify(data)
      });
      
      const payload = await res.json();
      if (!res.ok) {
        throw payload; // Expecting ProblemDetails structure { type, status, detail, code, ... }
      }
      return payload;
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliationId) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.divergences(reconciliationId) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.history(reconciliationId) });
    }
  });
}

export function useOverrideDivergence(reconciliationId: string, divergenceId: string) {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: async (data: OverrideDivergenceRequest) => {
      const idempotencyKey = crypto.randomUUID();
      const res = await fetch(`/api/purchase-reconciliations/${reconciliationId}/divergences/${divergenceId}/override`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "X-Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify(data)
      });
      
      const payload = await res.json();
      if (!res.ok) {
        throw payload;
      }
      return payload;
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliationId) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.divergences(reconciliationId) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.history(reconciliationId) });
    }
  });
}

export function useSubmitForApproval(reconciliationId: string) {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: async (version: number) => {
      const idempotencyKey = crypto.randomUUID();
      const res = await fetch(`/api/purchase-reconciliations/${reconciliationId}/post`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({ expectedVersion: version, idempotencyKey })
      });
      
      if (!res.ok) {
        const payload = await res.json();
        throw payload;
      }
      return null;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliationId) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.lists() });
    }
  });
}
