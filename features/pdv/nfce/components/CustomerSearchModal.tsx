"use client";

import { ClientSearchModal } from "@/components/pdv/client-search/ClientSearchModal";
import type { ClientListRow } from "@/components/pdv/client-search/ClientListItem";
import { useEffect, useMemo, useState } from "react";

export type CustomerRow = {
  id: string;
  code: string;
  name: string;
  cpf?: string;
  phone?: string;
  city?: string;
  type?: "PF" | "PJ";
};

type RegistryCustomerItem = {
  id: string;
  data?: {
    code?: string;
    name?: string;
    document?: string;
    contact?: { phone?: string };
    address?: { city?: string };
    tipo?: "PF" | "PJ";
  };
  name?: string;
  document?: string;
  code?: string;
  contact?: { phone?: string };
  address?: { city?: string };
  type?: "PF" | "PJ";
};

export function CustomerSearchModal({
  open,
  onOpenChange,
  onSelect,
  initialQuery
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSelect: (row: CustomerRow) => void;
  initialQuery?: string;
}) {
  const [rows, setRows] = useState<CustomerRow[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState(initialQuery ?? "");

  const normalizeDoc = (doc?: string) => (doc ?? "").trim();

  useEffect(() => {
    if (!open) return;
    let cancelled = false;

    const timer = setTimeout(async () => {
      setIsLoading(true);
      try {
        const q = searchQuery.trim();
        const url = new URL("/api/cadastros/clientes", window.location.origin);
        if (q) url.searchParams.set("q", q);
        url.searchParams.set("page", "1");
        url.searchParams.set("pageSize", "50");

        const res = await fetch(url.toString(), { method: "GET" });
        if (!res.ok) throw new Error("Falha ao buscar clientes");
        const data = await res.json();
        const rawItems = Array.isArray(data?.items) ? data.items : [];

        const items = rawItems.map((item: RegistryCustomerItem): CustomerRow => {
          const c = item.data ?? item;
          const cpf = normalizeDoc(c.document);
          return {
            id: item.id ?? (c as any).id,
            code: c.code ?? "—",
            name: c.name ?? "—",
            cpf: cpf || undefined,
            phone: c.contact?.phone,
            city: c.address?.city,
            type: (c as any).tipo ?? (c as any).type
          };
        });

        if (!cancelled) setRows(items);
      } catch {
        if (!cancelled) setRows([]);
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    }, 250);

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [open, searchQuery]);

  const filterFn = useMemo(() => {
    return (row: CustomerRow, q: string) => {
      const norm = (v?: string) => (v ?? "").toLowerCase();
      const qDigits = q.replace(/\D/g, "");
      const rowDigits = `${row.cpf ?? ""} ${row.phone ?? ""}`.replace(/\D/g, "");
      return (
        norm(row.name).includes(q) ||
        norm(row.code).includes(q) ||
        norm(row.cpf).includes(q) ||
        norm(row.phone).includes(q) ||
        norm(row.city).includes(q) ||
        (qDigits.length >= 3 && rowDigits.includes(qDigits))
      );
    };
  }, []);

  const uiRows = useMemo((): ClientListRow[] => {
    return rows.map((r) => ({
      id: r.id,
      name: r.name,
      cpf: r.cpf,
      phone: r.phone,
      code: r.code,
      city: r.city,
      type: r.type
    }));
  }, [rows]);

  const rowById = useMemo(() => {
    return new Map(rows.map((r) => [r.id, r] as const));
  }, [rows]);

  return (
    <ClientSearchModal
      open={open}
      onOpenChange={onOpenChange}
      title="Selecionar cliente"
      description="Busque por nome, CPF, telefone ou código"
      placeholder="Digite para buscar cliente..."
      rows={uiRows}
      loading={isLoading}
      initialQuery={initialQuery}
      filter={(row, q) => {
        setSearchQuery(q);
        const original = rowById.get(row.id);
        if (!original) return true;
        return filterFn(original, q);
      }}
      onSelect={(row) => {
        const original = rowById.get(row.id);
        if (!original) return;
        onSelect(original);
      }}
      getRowId={(r) => r.id}
    />
  );
}

