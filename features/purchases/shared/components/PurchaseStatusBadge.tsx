import { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { LucideIcon } from "lucide-react";

interface BadgeConfig {
  label: string;
  className: string;
}

export type PurchaseStatus =
  // Pedidos
  | "DRAFT" | "PENDING_APPROVAL" | "APPROVED" | "REJECTED" | "PARTIALLY_FULFILLED" | "FULFILLED" | "CANCELED"
  // Conferências / Reconhecimentos
  | "PENDING_REVIEW" | "PENDING_PHYSICAL_RECEIPT" | "DIVERGENT" | "READY_TO_POST" | "POSTED" | "REVERSED"
  // XML
  | "PENDING_MAPPING" | "MAPPED" | "ERROR"
  // Geral
  | "OPEN" | "CLOSED" | "CONFIRMED" | "CALCULATED" | "INVALIDATED";

export interface PurchaseStatusBadgeProps {
  status: PurchaseStatus | string;
  className?: string;
  icon?: LucideIcon;
}

const statusConfig: Record<string, BadgeConfig> = {
  // Verdes (Sucesso / Concluído)
  APPROVED: { label: "Aprovado", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  FULFILLED: { label: "Atendido", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  READY_TO_POST: { label: "Pronto", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  POSTED: { label: "Efetivado", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  CONFIRMED: { label: "Confirmado", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  MAPPED: { label: "Mapeado", className: "bg-emerald-100 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-400" },
  
  // Amarelos (Pendência / Aguardando)
  PENDING_APPROVAL: { label: "Aguardando Aprovação", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  PENDING_REVIEW: { label: "Aguardando Revisão", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  PENDING_PHYSICAL_RECEIPT: { label: "Aguardando Recebimento", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  PENDING_MAPPING: { label: "Aguardando Mapeamento", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  PARTIALLY_FULFILLED: { label: "Parcial", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  OPEN: { label: "Aberto", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },
  CALCULATED: { label: "Calculado", className: "bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-400" },

  // Vermelhos (Erro / Bloqueio / Crítico)
  REJECTED: { label: "Rejeitado", className: "bg-rose-100 text-rose-800 dark:bg-rose-500/20 dark:text-rose-400" },
  DIVERGENT: { label: "Divergente", className: "bg-rose-100 text-rose-800 dark:bg-rose-500/20 dark:text-rose-400" },
  ERROR: { label: "Erro", className: "bg-rose-100 text-rose-800 dark:bg-rose-500/20 dark:text-rose-400" },
  INVALIDATED: { label: "Invalidado", className: "bg-rose-100 text-rose-800 dark:bg-rose-500/20 dark:text-rose-400" },

  // Azuis / Neutros (Processamento)
  DRAFT: { label: "Rascunho", className: "bg-blue-100 text-blue-800 dark:bg-blue-500/20 dark:text-blue-400" },

  // Cinzas (Inativos / Cancelados)
  CANCELED: { label: "Cancelado", className: "bg-zinc-100 text-zinc-800 dark:bg-zinc-500/20 dark:text-zinc-400" },
  REVERSED: { label: "Revertido", className: "bg-zinc-100 text-zinc-800 dark:bg-zinc-500/20 dark:text-zinc-400" },
  CLOSED: { label: "Fechado", className: "bg-zinc-100 text-zinc-800 dark:bg-zinc-500/20 dark:text-zinc-400" },
};

export function PurchaseStatusBadge({ status, className, icon: Icon }: PurchaseStatusBadgeProps) {
  const normalizedStatus = status?.toString().toUpperCase() || "UNKNOWN";
  const config = statusConfig[normalizedStatus] || {
    label: status?.toString().replace(/_/g, " ") || "Desconhecido",
    className: "bg-zinc-100 text-zinc-800 dark:bg-zinc-800 dark:text-zinc-400"
  };

  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold uppercase tracking-wide border border-transparent",
        config.className,
        className
      )}
    >
      {Icon && <Icon className="w-3.5 h-3.5" />}
      {config.label}
    </span>
  );
}
