"use client";

import { ClientSearchModal } from "@/components/pdv/client-search/ClientSearchModal";
import type { ClientListRow } from "@/components/pdv/client-search/ClientListItem";
import { useEffect, useMemo, useState } from "react";
import { PackageSearch } from "lucide-react";

export type ProductRow = {
  id: string;
  code: string;
  name: string;
  sku?: string;
  barcode?: string;
  price: number;
  unit?: string;
};

type ProductSearchModalProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSelect: (row: ProductRow) => void;
  initialQuery?: string;
};

export function ProductSearchModal({
  open,
  onOpenChange,
  onSelect,
  initialQuery
}: ProductSearchModalProps) {
  const [rows, setRows] = useState<ProductRow[]>([]);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (!open) return;
    let cancelled = false;

    async function load() {
      setIsLoading(true);
      try {
        const q = (initialQuery ?? "").trim();
        const url = new URL("/api/stock/balances", window.location.origin);
        url.searchParams.set("page", "1");
        url.searchParams.set("pageSize", "50");
        if (q) url.searchParams.set("q", q);

        const res = await fetch(url.toString(), { method: "GET" });
        if (!res.ok) throw new Error("Falha ao buscar produtos");
        const data = (await res.json()) as {
          items?: Array<{
            productId: string;
            productName: string;
            sku?: string;
            barcode?: string;
            price?: number;
          }>;
        };

        const items: ProductRow[] = (data.items ?? []).map((p) => ({
          id: p.productId,
          code: p.sku ?? p.productId,
          name: p.productName,
          sku: p.sku,
          barcode: p.barcode,
          price: p.price ?? 0
        }));

        if (!cancelled) setRows(items);
      } catch {
        if (!cancelled) setRows([]);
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
    return (row: ProductRow, q: string) => {
      const norm = (v?: string) => (v ?? "").toLowerCase();
      const qDigits = q.replace(/\D/g, "");
      const rowDigits = `${row.barcode ?? ""} ${row.code ?? ""}`.replace(/\D/g, "");
      return (
        norm(row.name).includes(q) ||
        norm(row.code).includes(q) ||
        norm(row.sku).includes(q) ||
        norm(row.barcode).includes(q) ||
        (qDigits.length >= 3 && rowDigits.includes(qDigits))
      );
    };
  }, []);

  const uiRows = useMemo((): ClientListRow[] => {
    return rows.map((r) => ({
      id: r.id,
      name: r.name,
      cpf: r.barcode,
      phone: r.sku,
      code: r.code,
      city: r.price.toLocaleString("pt-BR", { style: "currency", currency: "BRL" }),
    }));
  }, [rows]);

  const rowById = useMemo(() => new Map(rows.map((r) => [r.id, r] as const)), [rows]);

  return (
    <ClientSearchModal
      open={open}
      onOpenChange={onOpenChange}
      title="Selecionar produto"
      description="Busque por nome, SKU, código interno ou código de barras"
      placeholder="Digite para buscar produto..."
      rows={uiRows}
      loading={isLoading}
      initialQuery={initialQuery}
      emptyTitle="Nenhum produto encontrado"
      emptyDescription="Tente outro termo de busca"
      emptyIcon={<PackageSearch className="h-5 w-5" />}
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
