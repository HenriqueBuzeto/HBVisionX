"use client";

import { cn } from "@/lib/utils";
import { Package, ReceiptText, UserRound } from "lucide-react";
import { SearchItem, type SearchResultBase, type SearchEntityType } from "@/components/search/SearchItem";

export type SearchGroup = {
  type: SearchEntityType;
  title: string;
  items: SearchResultBase[];
};

const typeIcon = {
  customer: UserRound,
  product: Package,
  sale: ReceiptText
} as const;

export function SearchResults({
  groups,
  activeIndex,
  onActiveIndexChange,
  onSelect,
  loading,
  emptyMessage
}: {
  groups: SearchGroup[];
  activeIndex: number;
  onActiveIndexChange: (index: number) => void;
  onSelect: (item: SearchResultBase) => void;
  loading: boolean;
  emptyMessage?: string;
}) {
  const flat = groups.flatMap((g) => g.items);

  if (loading) {
    return (
      <div className="flex flex-col gap-3">
        {Array.from({ length: 8 }).map((_, i) => (
          <div
            key={i}
            className="h-[58px] w-full animate-pulse rounded-2xl border border-white/10 bg-white/5"
          />
        ))}
      </div>
    );
  }

  if (flat.length === 0) {
    return (
      <div className="rounded-2xl border border-white/10 bg-white/5 p-6 text-center">
        <div className="text-sm font-semibold text-zinc-100">Nenhum resultado encontrado</div>
        <div className="mt-1 text-xs text-zinc-400">{emptyMessage ?? "Tente buscar por nome, CPF/CNPJ, código ou número da venda."}</div>
      </div>
    );
  }

  let cursor = 0;

  return (
    <div className="flex flex-col gap-5">
      {groups
        .filter((g) => g.items.length)
        .map((group) => {
          const start = cursor;
          cursor += group.items.length;

          return (
            <div key={group.type} className="flex flex-col gap-2">
              <div className="px-1 text-[11px] font-semibold uppercase tracking-wide text-zinc-500">{group.title}</div>
              <div className="flex flex-col gap-1">
                {group.items.map((item, idx) => {
                  const flatIdx = start + idx;
                  const Icon = typeIcon[item.type];

                  return (
                    <SearchItem
                      key={item.id}
                      icon={Icon}
                      item={item}
                      active={flatIdx === activeIndex}
                      onMouseEnter={() => onActiveIndexChange(flatIdx)}
                      onClick={() => onSelect(item)}
                    />
                  );
                })}
              </div>
            </div>
          );
        })}

      <div className={cn("flex items-center justify-between gap-3 border-t border-white/10 pt-4 text-xs text-zinc-400")}> 
        <span>↑ ↓ navegar · Enter selecionar · Esc fechar</span>
        <span className="rounded-xl border border-white/10 bg-white/5 px-2 py-1 text-[11px] font-semibold text-zinc-300">
          Ctrl + K
        </span>
      </div>
    </div>
  );
}
