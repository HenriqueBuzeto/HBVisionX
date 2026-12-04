"use client";

import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { cn } from "@/lib/utils";
import { ClientSearchInput } from "@/components/pdv/client-search/ClientSearchInput";
import { ClientList } from "@/components/pdv/client-search/ClientList";
import type { ClientListRow } from "@/components/pdv/client-search/ClientListItem";
import { useEffect, useMemo, useRef, useState } from "react";

export function ClientSearchModal({
  open,
  onOpenChange,
  title = "Selecionar cliente",
  description = "Busque por nome, CPF, telefone ou código",
  placeholder = "Digite para buscar cliente...",
  rows,
  loading,
  initialQuery,
  filter,
  onSelect,
  getRowId,
  emptyTitle = "Nenhum cliente encontrado",
  emptyDescription = "Tente outro termo de busca",
  emptyIcon,
  onQueryChange
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title?: string;
  description?: string;
  placeholder?: string;
  rows: ClientListRow[];
  loading: boolean;
  initialQuery?: string;
  filter: (row: ClientListRow, q: string) => boolean;
  onSelect: (row: ClientListRow) => void;
  getRowId?: (row: ClientListRow) => string;
  emptyTitle?: string;
  emptyDescription?: string;
  emptyIcon?: React.ReactNode;
  onQueryChange?: (q: string) => void;
}) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [query, setQuery] = useState(initialQuery ?? "");
  const [debouncedQuery, setDebouncedQuery] = useState(initialQuery ?? "");
  const [activeIdx, setActiveIdx] = useState(0);

  useEffect(() => {
    if (!open) return;
    setQuery(initialQuery ?? "");
    setDebouncedQuery(initialQuery ?? "");
    setActiveIdx(0);
    const id = window.setTimeout(() => inputRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [open, initialQuery]);

  useEffect(() => {
    if (!open) return;
    const t = window.setTimeout(() => {
      setDebouncedQuery(query);
      onQueryChange?.(query);
    }, 250);
    return () => window.clearTimeout(t);
  }, [open, query, onQueryChange]);

  const filtered = useMemo(() => {
    const q = debouncedQuery.trim().toLowerCase();
    if (!q) return rows.slice(0, 50);
    return rows.filter((r) => filter(r, q)).slice(0, 50);
  }, [debouncedQuery, filter, rows]);

  useEffect(() => {
    if (activeIdx >= filtered.length) setActiveIdx(Math.max(0, filtered.length - 1));
  }, [activeIdx, filtered.length]);

  const selectActive = () => {
    const row = filtered[activeIdx];
    if (!row) return;
    onSelect(row);
    onOpenChange(false);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        className={cn(
          "sm:max-w-2xl",
          "rounded-2xl border border-white/10 bg-neutral-900 text-zinc-100 shadow-2xl",
          "p-5",
          "data-open:animate-in data-open:fade-in-0 data-open:zoom-in-95 data-closed:animate-out data-closed:fade-out-0 data-closed:zoom-out-95"
        )}
        onKeyDown={(e) => {
          if (e.key === "Escape") onOpenChange(false);
          if (e.key === "ArrowDown") {
            e.preventDefault();
            setActiveIdx((v) => Math.min(filtered.length - 1, v + 1));
          }
          if (e.key === "ArrowUp") {
            e.preventDefault();
            setActiveIdx((v) => Math.max(0, v - 1));
          }
          if (e.key === "Enter") {
            const tag = (e.target as HTMLElement | null)?.tagName?.toLowerCase();
            if (tag === "input" || tag === "div") {
              e.preventDefault();
              selectActive();
            }
          }
        }}
      >
        <DialogHeader className="gap-1">
          <DialogTitle className="text-base font-semibold tracking-tight text-zinc-100">{title}</DialogTitle>
          <DialogDescription className="text-sm text-zinc-400">{description}</DialogDescription>
        </DialogHeader>

        <ClientSearchInput
          ref={inputRef}
          value={query}
          onChange={(v) => {
            setQuery(v);
            setActiveIdx(0);
          }}
          placeholder={placeholder}
          onClear={() => {
            setQuery("");
            setActiveIdx(0);
          }}
        />

        <div className="mt-3 rounded-2xl border border-white/10 bg-black/20 p-2">
          <ClientList
            rows={filtered}
            query={debouncedQuery}
            loading={loading}
            activeIndex={activeIdx}
            onActiveIndexChange={setActiveIdx}
            onSelect={(row) => {
              onSelect(row);
              onOpenChange(false);
            }}
            emptyTitle={emptyTitle}
            emptyDescription={emptyDescription}
            emptyIcon={emptyIcon}
          />
        </div>

        <div className="mt-3 flex items-center justify-between gap-3 border-t border-white/10 pt-3 text-xs text-zinc-400">
          <span>↑ ↓ navegar · Enter selecionar</span>
          <span>Esc fechar</span>
        </div>
      </DialogContent>
    </Dialog>
  );
}
