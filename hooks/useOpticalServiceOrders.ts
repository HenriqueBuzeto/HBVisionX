import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { 
  OpticalServiceOrderDetailResponse, 
  CreateOpticalServiceOrderRequest,
  UpdateOpticalServiceOrderRequest,
  ServiceOrderStatus,
  InspectionOutcome,
} from "@/types/os";

const OS_KEYS = {
  all: ["os"] as const,
  lists: () => [...OS_KEYS.all, "list"] as const,
  list: (filters: string) => [...OS_KEYS.lists(), { filters }] as const,
  details: () => [...OS_KEYS.all, "detail"] as const,
  detail: (id: string) => [...OS_KEYS.details(), id] as const,
};

export function useOpticalServiceOrders(searchParams: URLSearchParams) {
  return useQuery({
    queryKey: OS_KEYS.list(searchParams.toString()),
    queryFn: async () => {
      const res = await fetch(`/api/commercial/os?${searchParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao buscar ordens de serviço");
      return (await res.json()) as OpticalServiceOrderDetailResponse[]; // Assume unpaginated for now or paginated envelope
    },
  });
}

export function useOpticalServiceOrder(id: string) {
  return useQuery({
    queryKey: OS_KEYS.detail(id),
    queryFn: async () => {
      const res = await fetch(`/api/commercial/os/${id}`);
      if (!res.ok) throw new Error("OS não encontrada");
      return (await res.json()) as OpticalServiceOrderDetailResponse;
    },
    enabled: !!id && id !== "nova",
  });
}

export function useCreateOpticalServiceOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ req, idempotencyKey }: { req: CreateOpticalServiceOrderRequest, idempotencyKey: string }) => {
      const res = await fetch(`/api/commercial/os`, {
        method: "POST",
        headers: { 
          "Content-Type": "application/json",
          "Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify(req),
      });
      if (!res.ok) throw new Error("Erro ao criar OS");
      return (await res.json()) as OpticalServiceOrderDetailResponse;
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: OS_KEYS.lists() });
    },
  });
}

export function useUpdateOpticalServiceOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, req }: { id: string, req: UpdateOpticalServiceOrderRequest }) => {
      const res = await fetch(`/api/commercial/os/${id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(req),
      });
      if (!res.ok) {
        if (res.status === 409) throw new Error("STALE_VERSION");
        throw new Error("Erro ao atualizar OS");
      }
      return (await res.json()) as OpticalServiceOrderDetailResponse;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: OS_KEYS.detail(id) });
      queryClient.invalidateQueries({ queryKey: OS_KEYS.lists() });
    },
  });
}

// Transition Hooks

export function useOSTransition(action: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, version, payload }: { id: string, version: number, payload?: any }) => {
      const res = await fetch(`/api/commercial/os/${id}/transitions/${action}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ version, ...payload }),
      });
      if (!res.ok) {
        if (res.status === 409) throw new Error("STALE_VERSION");
        throw new Error(`Erro ao executar transição ${action}`);
      }
      return true;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: OS_KEYS.detail(id) });
      queryClient.invalidateQueries({ queryKey: OS_KEYS.lists() });
    },
  });
}

export function useOSAddInspection() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, version, outcome }: { id: string, version: number, outcome: InspectionOutcome }) => {
      const res = await fetch(`/api/commercial/os/${id}/inspections`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ version, outcome }),
      });
      if (!res.ok) {
        if (res.status === 409) throw new Error("STALE_VERSION");
        throw new Error("Erro ao registrar conferência");
      }
      return true;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: OS_KEYS.detail(id) });
      queryClient.invalidateQueries({ queryKey: OS_KEYS.lists() });
    },
  });
}

export function useOSAddRemake() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, version, reasonCode, responsibleParty, labSupplierId, additionalCost }: { id: string, version: number, reasonCode: string, responsibleParty: string, labSupplierId?: string, additionalCost?: number }) => {
      const res = await fetch(`/api/commercial/os/${id}/remakes`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ version, reasonCode, responsibleParty, labSupplierId, additionalCost }),
      });
      if (!res.ok) {
        if (res.status === 409) throw new Error("STALE_VERSION");
        throw new Error("Erro ao registrar refação");
      }
      return true;
    },
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: OS_KEYS.detail(id) });
      queryClient.invalidateQueries({ queryKey: OS_KEYS.lists() });
    },
  });
}
