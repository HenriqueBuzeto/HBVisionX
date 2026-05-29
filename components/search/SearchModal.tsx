"use client";

import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { cn } from "@/lib/utils";
import { SearchInput } from "@/components/search/SearchInput";
import { SearchResults, type SearchGroup } from "@/components/search/SearchResults";
import type { SearchResultBase } from "@/components/search/SearchItem";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";

type MockCustomer = { id: string; name: string; cpfCnpj: string; code: string };
type MockProduct = { id: string; name: string; sku: string; category: string };
type MockSale = { id: string; number: string; customer: string; total: number };

const MOCK = {
  customers: [
    { id: "c-1", name: "Maria Souza", cpfCnpj: "123.456.789-09", code: "000123" },
    { id: "c-2", name: "João Pereira", cpfCnpj: "987.654.321-00", code: "000124" },
    { id: "c-3", name: "Ótica Exemplo LTDA", cpfCnpj: "12.345.678/0001-00", code: "000900" },
    { id: "c-4", name: "Camila Rodrigues", cpfCnpj: "321.654.987-00", code: "000531" }
  ] satisfies MockCustomer[],
  products: [
    { id: "p-1", name: "Armação Titanium RX", sku: "ARM-00021", category: "Armações" },
    { id: "p-2", name: "Lente BlueCut 1.67", sku: "LEN-01670", category: "Lentes" },
    { id: "p-3", name: "Óculos Solar Polarizado", sku: "SOL-00410", category: "Solares" }
  ] satisfies MockProduct[],
  sales: [
    { id: "s-1", number: "#10452", customer: "Maria Souza", total: 780.5 },
    { id: "s-2", number: "#10453", customer: "Consumidor Final", total: 129.9 },
    { id: "s-3", number: "#10454", customer: "Ótica Exemplo LTDA", total: 2550 }
  ] satisfies MockSale[]
} as const;

function normalize(v: string) {
  return (v ?? "").toLowerCase().trim();
}

function onlyDigits(v: string) {
  return (v ?? "").replace(/\D/g, "");
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function SearchModal({
  open,
  onOpenChange,
  onSelect
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSelect?: (item: SearchResultBase) => void;
}) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [query, setQuery] = useState("");
  const [debouncedQuery, setDebouncedQuery] = useState("");
  const [loading, setLoading] = useState(false);
  const [activeIndex, setActiveIndex] = useState(0);

  useEffect(() => {
    if (!open) return;
    const id = window.setTimeout(() => inputRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [open]);

  useEffect(() => {
    if (!open) return;
    setQuery("");
    setDebouncedQuery("");
    setActiveIndex(0);
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const t = window.setTimeout(() => setDebouncedQuery(query), 300);
    return () => window.clearTimeout(t);
  }, [open, query]);

  useEffect(() => {
    if (!open) return;
    setLoading(true);
    const t = window.setTimeout(() => setLoading(false), 220);
    return () => window.clearTimeout(t);
  }, [open, debouncedQuery]);

  const groups = useMemo((): SearchGroup[] => {
    const q = normalize(debouncedQuery);
    const qDigits = onlyDigits(q);

    const customers = MOCK.customers
      .filter((c) => {
        if (!q) return true;
        const hay = normalize(`${c.name} ${c.code} ${c.cpfCnpj}`);
        const dig = onlyDigits(`${c.cpfCnpj} ${c.code}`);
        return hay.includes(q) || (qDigits.length >= 3 && dig.includes(qDigits));
      })
      .slice(0, 8)
      .map<SearchResultBase>((c) => ({
        id: c.id,
        type: "customer",
        title: c.name,
        subtitle: `${c.cpfCnpj} · Cód. ${c.code}`
      }));

    const products = MOCK.products
      .filter((p) => {
        if (!q) return true;
        const hay = normalize(`${p.name} ${p.sku} ${p.category}`);
        return hay.includes(q);
      })
      .slice(0, 8)
      .map<SearchResultBase>((p) => ({
        id: p.id,
        type: "product",
        title: p.name,
        subtitle: `${p.category} · ${p.sku}`
      }));

    const sales = MOCK.sales
      .filter((s) => {
        if (!q) return true;
        const hay = normalize(`${s.number} ${s.customer} ${s.total}`);
        const dig = onlyDigits(`${s.number}`);
        return hay.includes(q) || (qDigits.length >= 2 && dig.includes(qDigits));
      })
      .slice(0, 8)
      .map<SearchResultBase>((s) => ({
        id: s.id,
        type: "sale",
        title: `${s.number} · ${formatCurrency(s.total)}`,
        subtitle: s.customer
      }));

    return [
      { type: "customer", title: "Clientes", items: customers },
      { type: "product", title: "Produtos", items: products },
      { type: "sale", title: "Vendas", items: sales }
    ];
  }, [debouncedQuery]);

  const flat = useMemo(() => groups.flatMap((g) => g.items), [groups]);

  useEffect(() => {
    if (activeIndex >= flat.length) setActiveIndex(Math.max(0, flat.length - 1));
  }, [activeIndex, flat.length]);

  const handleSelect = useCallback(
    (item: SearchResultBase) => {
      onSelect?.(item);
      onOpenChange(false);
    },
    [onOpenChange, onSelect]
  );

  useEffect(() => {
    if (!open) return;

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        e.preventDefault();
        onOpenChange(false);
        return;
      }

      if (e.key === "ArrowDown") {
        e.preventDefault();
        setActiveIndex((v) => Math.min(Math.max(0, flat.length - 1), v + 1));
        return;
      }

      if (e.key === "ArrowUp") {
        e.preventDefault();
        setActiveIndex((v) => Math.max(0, v - 1));
        return;
      }

      if (e.key === "Enter") {
        const active = flat[activeIndex];
        if (!active) return;
        const tag = (e.target as HTMLElement | null)?.tagName?.toLowerCase();
        if (tag === "input" || tag === "div" || tag === "body") {
          e.preventDefault();
          handleSelect(active);
        }
      }
    };

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [activeIndex, flat, handleSelect, onOpenChange, open]);

  useEffect(() => {
    const onGlobalHotkey = (e: KeyboardEvent) => {
      const isK = e.key.toLowerCase() === "k";
      if (!isK) return;
      if (!(e.ctrlKey || e.metaKey)) return;
      e.preventDefault();
      onOpenChange(true);
    };

    window.addEventListener("keydown", onGlobalHotkey);
    return () => window.removeEventListener("keydown", onGlobalHotkey);
  }, [onOpenChange]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        showCloseButton={false}
        className={cn(
          "sm:max-w-[780px]",
          "rounded-[28px] border border-white/10 bg-neutral-900 p-5 text-zinc-100",
          "shadow-2xl",
          "data-open:zoom-in-95 data-open:fade-in-0"
        )}
      >
        <DialogHeader className="gap-1">
          <DialogTitle className="text-base font-semibold tracking-tight text-zinc-100">Buscar no sistema</DialogTitle>
          <DialogDescription className="text-sm text-zinc-400">Digite para buscar clientes, produtos ou vendas</DialogDescription>
        </DialogHeader>

        <SearchInput
          ref={inputRef}
          value={query}
          onChange={(v) => {
            setQuery(v);
            setActiveIndex(0);
          }}
          placeholder="Buscar cliente, CPF, produto, código, venda..."
          rightHint="Ctrl + K"
        />

        <div className="min-h-0 flex-1 overflow-auto rounded-2xl border border-white/10 bg-black/20 p-4">
          <SearchResults
            groups={groups}
            activeIndex={activeIndex}
            onActiveIndexChange={setActiveIndex}
            onSelect={handleSelect}
            loading={loading}
          />
        </div>

        <div className="flex items-center justify-between text-xs text-zinc-500">
          <span className="truncate">Pressione Ctrl + K para buscar</span>
          <span className="rounded-xl border border-white/10 bg-white/5 px-2 py-1 text-[11px] font-semibold text-zinc-300">
            Esc
          </span>
        </div>
      </DialogContent>
    </Dialog>
  );
}
