"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";
import type { LucideIcon } from "lucide-react";

export type SearchEntityType = "customer" | "product" | "sale";

export type SearchResultBase = {
  id: string;
  type: SearchEntityType;
  title: string;
  subtitle?: string;
};

export function SearchItem({
  icon: Icon,
  item,
  active,
  onMouseEnter,
  onClick
}: {
  icon: LucideIcon;
  item: SearchResultBase;
  active: boolean;
  onMouseEnter: () => void;
  onClick: () => void;
}) {
  const badgeLabel = item.type === "customer" ? "Cliente" : item.type === "product" ? "Produto" : "Venda";

  return (
    <button
      type="button"
      onMouseEnter={onMouseEnter}
      onClick={onClick}
      className={cn(
        "group flex w-full items-center gap-3 rounded-2xl border border-transparent px-3 py-2.5 text-left transition-all duration-150",
        "hover:bg-white/5",
        active && "bg-orange-500/10 border-orange-500/30 shadow-[inset_3px_0_0_0_#e07b2a]"
      )}
    >
      <span
        className={cn(
          "flex h-9 w-9 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-zinc-200 transition-all duration-150",
          active && "border-orange-500/30 bg-orange-500/10 text-orange-200"
        )}
      >
        <Icon className="h-4 w-4" />
      </span>

      <span className="min-w-0 flex-1">
        <span className="block truncate text-sm font-semibold text-zinc-100">{item.title}</span>
        <span className="mt-0.5 block truncate text-xs text-zinc-400">{item.subtitle ?? "—"}</span>
      </span>

      <Badge
        className={cn(
          "rounded-xl border border-white/10 bg-white/5 text-[11px] font-semibold text-zinc-200",
          active && "border-orange-500/30 bg-orange-500/10 text-orange-200"
        )}
      >
        {badgeLabel}
      </Badge>
    </button>
  );
}
