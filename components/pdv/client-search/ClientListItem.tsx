"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

export type ClientListRow = {
  id: string;
  name: string;
  cpf?: string;
  phone?: string;
  code?: string;
  city?: string;
  type?: "PF" | "PJ";
  badge?: string;
};

function initials(name: string) {
  const parts = (name ?? "").trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "?";
  const first = parts[0]?.[0] ?? "?";
  const last = parts.length > 1 ? parts[parts.length - 1]?.[0] ?? "" : "";
  return (first + last).toUpperCase();
}

function escapeRegExp(input: string) {
  return input.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

export function HighlightText({ text, query }: { text: string; query: string }) {
  const q = query.trim();
  if (!q) return <>{text}</>;

  const re = new RegExp(`(${escapeRegExp(q)})`, "ig");
  const parts = text.split(re);

  return (
    <>
      {parts.map((p, idx) => {
        const isMatch = p.toLowerCase() === q.toLowerCase();
        return (
          <span
            key={idx}
            className={cn(
              isMatch && "rounded-md bg-orange-500/20 px-1 text-orange-200"
            )}
          >
            {p}
          </span>
        );
      })}
    </>
  );
}

export function ClientListItem({
  row,
  active,
  query,
  onMouseEnter,
  onClick
}: {
  row: ClientListRow;
  active: boolean;
  query: string;
  onMouseEnter: () => void;
  onClick: () => void;
}) {
  const subLeft = row.cpf ?? row.phone ?? "—";
  const subRight = row.code ? `Cód. ${row.code}` : row.city ?? "";

  return (
    <button
      type="button"
      onMouseEnter={onMouseEnter}
      onClick={onClick}
      className={cn(
        "group flex w-full items-center justify-between gap-3 rounded-xl px-4 py-3 text-left transition-all duration-150",
        "hover:bg-white/5",
        active && "bg-orange-500/10 shadow-[inset_2px_0_0_0_#e07b2a]"
      )}
    >
      <span className="flex min-w-0 items-center gap-3">
        <span
          className={cn(
            "flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-xs font-semibold text-zinc-200",
            active && "border-orange-500/30 bg-orange-500/10 text-orange-200"
          )}
        >
          {initials(row.name)}
        </span>

        <span className="min-w-0">
          <span className="block truncate text-sm font-semibold text-zinc-100">
            <HighlightText text={row.name} query={query} />
          </span>
          <span className="mt-0.5 block truncate text-xs text-zinc-400">
            {subLeft}
            {subRight ? ` · ${subRight}` : ""}
          </span>
        </span>
      </span>

      {row.badge ? (
        <Badge className="rounded-xl border border-white/10 bg-white/5 text-[11px] font-semibold text-zinc-200">
          {row.badge}
        </Badge>
      ) : null}
    </button>
  );
}
