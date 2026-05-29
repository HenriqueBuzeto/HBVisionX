"use client";

import { cn } from "@/lib/utils";
import { UserRound } from "lucide-react";
import { ClientListItem, type ClientListRow } from "@/components/pdv/client-search/ClientListItem";

export function ClientList({
  rows,
  activeIndex,
  query,
  loading,
  onActiveIndexChange,
  onSelect,
  emptyTitle = "Nenhum cliente encontrado",
  emptyDescription = "Tente outro termo de busca",
  emptyIcon
}: {
  rows: ClientListRow[];
  activeIndex: number;
  query: string;
  loading: boolean;
  onActiveIndexChange: (index: number) => void;
  onSelect: (row: ClientListRow) => void;
  emptyTitle?: string;
  emptyDescription?: string;
  emptyIcon?: React.ReactNode;
}) {
  if (loading) {
    return (
      <div className="flex flex-col gap-2">
        {Array.from({ length: 5 }).map((_, i) => (
          <div
            key={i}
            className="h-[60px] w-full animate-pulse rounded-xl border border-white/10 bg-white/5"
          />
        ))}
      </div>
    );
  }

  if (rows.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center gap-2 rounded-xl border border-white/10 bg-white/5 p-8 text-center">
        <span className="flex h-10 w-10 items-center justify-center rounded-2xl border border-white/10 bg-black/20 text-zinc-300">
          {emptyIcon ?? <UserRound className="h-5 w-5" />}
        </span>
        <div className="text-sm font-semibold text-zinc-100">{emptyTitle}</div>
        <div className="text-xs text-zinc-400">{emptyDescription}</div>
      </div>
    );
  }

  return (
    <div
      className={cn(
        "max-h-[420px] overflow-auto pr-1",
        "[scrollbar-width:thin] [scrollbar-color:rgba(255,255,255,0.18)_transparent]",
        "[&::-webkit-scrollbar]:w-2 [&::-webkit-scrollbar-track]:bg-transparent [&::-webkit-scrollbar-thumb]:rounded-full [&::-webkit-scrollbar-thumb]:bg-white/10 [&::-webkit-scrollbar-thumb:hover]:bg-white/20"
      )}
    >
      <div className="flex flex-col gap-1">
        {rows.map((row, idx) => (
          <ClientListItem
            key={row.id}
            row={row}
            active={idx === activeIndex}
            query={query}
            onMouseEnter={() => onActiveIndexChange(idx)}
            onClick={() => onSelect(row)}
          />
        ))}
      </div>
    </div>
  );
}
