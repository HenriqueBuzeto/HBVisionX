import { useMutation } from "@tanstack/react-query";

export type CreateDraftInput = {
  branchId: string;
  cashSessionId: string;
  customerId?: string | null;
  sellerUserId?: string | null;
  type?: string;
  notes?: string;
};

export type AddItemInput = {
  productId: string;
  quantity: number;
  unitPrice: number;
  description?: string;
};

export type AddPaymentInput = {
  method: string;
  amount: number;
  providerRef?: string;
  notes?: string;
};

export function useSale() {
  const createDraft = useMutation({
    mutationFn: async (data: CreateDraftInput) => {
      const res = await fetch("/api/sales/draft", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(data),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao criar rascunho");
      return payload;
    },
  });

  const setPayments = useMutation({
    mutationFn: async ({ saleId, payments }: { saleId: string; payments: AddPaymentInput[] }) => {
      const res = await fetch(`/api/sales/${saleId}/payments/set`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ payments }),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao definir pagamentos");
      return payload;
    },
  });

  const addItem = useMutation({
    mutationFn: async ({ saleId, item }: { saleId: string; item: AddItemInput }) => {
      const res = await fetch(`/api/sales/${saleId}/items`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(item),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao adicionar item");
      return payload;
    },
  });

  const addPayment = useMutation({
    mutationFn: async ({ saleId, payment }: { saleId: string; payment: AddPaymentInput }) => {
      const res = await fetch(`/api/sales/${saleId}/payments`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(payment),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao adicionar pagamento");
      return payload;
    },
  });

  const complete = useMutation({
    mutationFn: async ({ saleId, idempotencyKey }: { saleId: string; idempotencyKey: string }) => {
      const res = await fetch(`/api/sales/${saleId}/complete`, {
        method: "POST",
        headers: {
          "content-type": "application/json",
          "Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify({ idempotencyKey }),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao finalizar venda");
      return payload;
    },
  });

  return { createDraft, addItem, addPayment, setPayments, complete };
}
