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

const MOCK_CUSTOMERS: CustomerRow[] = [
  {
    id: "c-1",
    code: "000123",
    name: "Maria Souza",
    cpf: "123.456.789-09",
    phone: "(11) 99999-1234",
    city: "São Paulo",
    type: "PF"
  },
  {
    id: "c-2",
    code: "000124",
    name: "João Pereira",
    cpf: "987.654.321-00",
    phone: "(11) 98888-4321",
    city: "Guarulhos",
    type: "PF"
  },
  {
    id: "c-3",
    code: "000900",
    name: "Ótica Exemplo LTDA",
    cpf: "12.345.678/0001-00",
    phone: "(11) 4000-1234",
    city: "São Paulo",
    type: "PJ"
  }
];

type ApiCustomer = {
  id: string;
  code?: string;
  name?: string;
  document?: string;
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
  const [rows, setRows] = useState<CustomerRow[]>(MOCK_CUSTOMERS);
  const [isLoading, setIsLoading] = useState(false);

  const normalizeDoc = (doc?: string) => (doc ?? "").trim();

  useEffect(() => {
    if (!open) return;
    let cancelled = false;

    async function load() {
      setIsLoading(true);
      try {
        const q = (initialQuery ?? "").trim();
        const url = new URL("/api/cadastros/clientes", window.location.origin);
        if (q) url.searchParams.set("q", q);
        url.searchParams.set("page", "1");
        url.searchParams.set("pageSize", "20");

        const res = await fetch(url.toString(), { method: "GET" });
        if (!res.ok) throw new Error("Falha ao buscar clientes");
        const data = (await res.json()) as { items?: ApiCustomer[] };
        const items = (data.items ?? []).map((c): CustomerRow => {
          const cpf = normalizeDoc(c.document);
          return {
            id: c.id,
            code: c.code ?? "—",
            name: c.name ?? "—",
            cpf: cpf || undefined,
            phone: c.contact?.phone,
            city: c.address?.city,
            type: c.type
          };
        });

        if (!cancelled && items.length) setRows(items);
        if (!cancelled && items.length === 0) setRows(MOCK_CUSTOMERS);
      } catch {
        if (!cancelled) setRows(MOCK_CUSTOMERS);
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    }

    load();
    return () => {
      cancelled = true;
    };
  }, [open, initialQuery]);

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
        const original = rowById.get(row.id);
        if (!original) return false;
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

