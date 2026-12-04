import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import type { SalesOrder, SalesOrderDetails, SalesOrderFilters } from "./types";
import { toast } from "sonner";

export function useSalesOrders(filters: SalesOrderFilters) {
  return useQuery({
    queryKey: ["sales-orders", filters],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (filters.page !== undefined) params.append("page", filters.page.toString());
      if (filters.pageSize) params.append("pageSize", filters.pageSize.toString());
      if (filters.search) params.append("search", filters.search);
      if (filters.status && filters.status !== "all") params.append("status", filters.status);
      if (filters.sellerId && filters.sellerId !== "all") params.append("sellerId", filters.sellerId);
      if (filters.sortKey) {
        params.append("sortKey", filters.sortKey);
        params.append("sortOrder", filters.sortOrder || "desc");
      }

      const res = (await apiFetch(`/api/sales-orders?${params.toString()}`)) as any;
      if (!res.ok) throw new Error("Erro ao buscar pedidos");
      return res.json() as Promise<{ items: SalesOrder[]; totalCount: number }>;
    },
    // fallback para frontend sem backend
    initialData: { items: [], totalCount: 0 }
  });
}

export function useSalesOrder(id: string) {
  return useQuery({
    queryKey: ["sales-orders", id],
    queryFn: async () => {
      const res = (await apiFetch(`/api/sales-orders/${id}`)) as any;
      if (!res.ok) throw new Error("Pedido não encontrado");
      return res.json() as Promise<SalesOrderDetails>;
    },
    enabled: !!id && id !== "novo"
  });
}

export function useCreateSalesOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (payload: any) => {
      const res = (await apiFetch("/api/sales-orders", {
        method: "POST",
        body: JSON.stringify(payload)
      })) as any;
      if (!res.ok) throw new Error("Erro ao criar pedido");
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["sales-orders"] });
      toast.success("Pedido criado com sucesso!");
    },
    onError: (err: any) => {
      toast.error(err.message || "Erro ao criar pedido.");
    }
  });
}

export function useUpdateSalesOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, payload }: { id: string; payload: any }) => {
      const res = (await apiFetch(`/api/sales-orders/${id}`, {
        method: "PUT",
        body: JSON.stringify(payload)
      })) as any;
      if (res.status === 409) {
        throw new Error("Conflito de versão (OCC). O pedido foi alterado por outro usuário.");
      }
      if (!res.ok) throw new Error("Erro ao atualizar pedido");
      return res;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: ["sales-orders"] });
      queryClient.invalidateQueries({ queryKey: ["sales-orders", id] });
      toast.success("Pedido atualizado com sucesso!");
    },
    onError: (err: any) => {
      toast.error(err.message || "Erro ao atualizar pedido.");
    }
  });
}

export function useConvertSalesOrderToSale() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, version, idempotencyKey }: { id: string; version?: number; idempotencyKey?: string }) => {
      const key = idempotencyKey || crypto.randomUUID();
      const url = version !== undefined 
        ? `/api/sales-orders/${id}/convert-to-sale?version=${version}`
        : `/api/sales-orders/${id}/convert-to-sale`;

      const res = (await apiFetch(url, {
        method: "POST",
        headers: {
          "Idempotency-Key": key
        }
      })) as any;

      if (!res.ok) {
        if (res.status === 409) {
          throw new Error("Conflito de concorrência ou pedido já convertido.");
        }
        throw new Error("Erro ao converter para venda");
      }
      return res.json();
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: ["sales-orders"] });
      queryClient.invalidateQueries({ queryKey: ["sales-orders", id] });
      toast.success("Pedido convertido para venda!");
    },
    onError: (err: any) => {
      toast.error(err.message || "Erro ao converter pedido.");
    }
  });
}

export function useCancelSalesOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) => {
      const res = (await apiFetch(`/api/sales-orders/${id}/cancel`, {
        method: "POST",
        body: JSON.stringify({ reason })
      })) as any;
      if (!res.ok) throw new Error("Erro ao cancelar pedido");
      return res;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: ["sales-orders"] });
      queryClient.invalidateQueries({ queryKey: ["sales-orders", id] });
      toast.success("Pedido cancelado com sucesso!");
    },
    onError: (err: any) => {
      toast.error(err.message || "Erro ao cancelar pedido.");
    }
  });
}
