"use client";

import { cn } from "@/lib/utils";

type StatusType = "active" | "inactive" | "blocked" | "vip" | "new";

const statusConfig: Record<
  StatusType,
  { label: string; className: string }
> = {
  active: {
    label: "Ativo",
    className:
      "bg-[rgba(34,197,94,0.12)] text-[#166534] border-[rgba(34,197,94,0.14)] dark:bg-emerald-500/12 dark:text-emerald-300 dark:border-emerald-500/25"
  },
  inactive: {
    label: "Inativo",
    className:
      "bg-amber-500/12 text-amber-700 border-amber-500/18 dark:text-amber-300 dark:border-amber-500/25"
  },
  blocked: {
    label: "Bloqueado",
    className:
      "bg-red-500/12 text-red-700 border-red-500/18 dark:text-red-300 dark:border-red-500/25"
  },
  vip: {
    label: "VIP",
    className:
      "bg-[rgba(249,115,22,0.12)] text-[#c2410c] border-[rgba(249,115,22,0.14)] dark:bg-orange-500/15 dark:text-orange-300 dark:border-orange-500/30"
  },
  new: {
    label: "Novo",
    className:
      "bg-blue-500/12 text-blue-700 border-blue-500/18 dark:text-blue-300 dark:border-blue-500/25"
  }
};

type CustomerStatusBadgeProps = {
  status: StatusType;
  label?: string;
  className?: string;
};

export function CustomerStatusBadge({
  status,
  label,
  className
}: CustomerStatusBadgeProps) {
  const config = statusConfig[status] ?? statusConfig.active;
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-3 py-1 text-[12px] font-semibold leading-none",
        "shadow-[inset_0_1px_0_rgba(255,255,255,0.55)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.08)]",
        config.className,
        className
      )}
    >
      {label ?? config.label}
    </span>
  );
}

type CustomerTipoBadgeProps = {
  tipo?: "pf" | "pj" | "vip" | null;
  className?: string;
};

const tipoConfig: Record<string, { label: string; className: string }> = {
  pf: {
    label: "PF",
    className:
      "bg-zinc-500/10 text-zinc-600 dark:text-zinc-400 border-zinc-500/15"
  },
  pj: {
    label: "PJ",
    className:
      "bg-zinc-500/10 text-zinc-600 dark:text-zinc-400 border-zinc-500/15"
  },
  vip: {
    label: "VIP",
    className:
      "bg-orange-500/12 text-orange-600 dark:text-orange-400 border-orange-500/20"
  }
};

export function CustomerTipoBadge({ tipo, className }: CustomerTipoBadgeProps) {
  if (!tipo) return null;
  const config = tipoConfig[tipo];
  if (!config) return null;
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-2.5 py-1 text-[11px] font-semibold leading-none",
        "shadow-[inset_0_1px_0_rgba(255,255,255,0.55)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.08)]",
        config.className,
        className
      )}
    >
      {config.label}
    </span>
  );
}

type CustomerConvenioChipProps = {
  convenio: string | null | undefined;
  className?: string;
};

export function CustomerConvenioChip({
  convenio,
  className
}: CustomerConvenioChipProps) {
  if (!convenio || convenio.trim() === "") return null;
  return (
    <span
      className={cn(
        "inline-flex max-w-full min-w-0 items-center overflow-hidden text-ellipsis whitespace-nowrap rounded-full bg-primary/10 text-slate-700 dark:text-orange-200 px-3 py-1 text-[11px] font-semibold leading-none",
        "border border-primary/15 dark:border-primary/20",
        "shadow-[inset_0_1px_0_rgba(255,255,255,0.55)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.08)]",
        className
      )}
    >
      {convenio}
    </span>
  );
}
