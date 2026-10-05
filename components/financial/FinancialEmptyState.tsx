"use client";

import React from "react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import {
  FolderOpen,
  Search,
  AlertTriangle,
  Lock,
  WifiOff,
  CloudOff,
  Sparkles,
  ArrowRight
} from "lucide-react";

export type EmptyStateVariant =
  | "empty"        // Sem dados
  | "search"       // Sem resultados
  | "error"        // Erro
  | "permission"   // Sem permissão
  | "offline"      // Offline
  | "api_down"     // API indisponível
  | "first_access"; // Primeiro acesso

interface FinancialEmptyStateProps {
  type: EmptyStateVariant;
  title?: string;
  description?: string;
  actionLabel?: string;
  onAction?: () => void;
  className?: string;
}

export const FinancialEmptyState = React.memo(function FinancialEmptyState({
  type,
  title,
  description,
  actionLabel,
  onAction,
  className
}: FinancialEmptyStateProps) {
  const getMeta = () => {
    switch (type) {
      case "search":
        return {
          icon: Search,
          color: "text-muted-foreground/60",
          title: title || "Nenhum resultado encontrado",
          description: description || "Refine seus termos de busca ou filtros aplicados e tente novamente."
        };
      case "error":
        return {
          icon: AlertTriangle,
          color: "text-rose-500",
          title: title || "Falha ao carregar informações",
          description: description || "Ocorreu um erro ao recuperar os dados. Se persistir, contate o administrador."
        };
      case "permission":
        return {
          icon: Lock,
          color: "text-amber-500",
          title: title || "Acesso restrito",
          description: description || "Você não possui as permissões necessárias para visualizar este conteúdo."
        };
      case "offline":
        return {
          icon: WifiOff,
          color: "text-muted-foreground",
          title: title || "Conectividade perdida",
          description: description || "Parece que você está offline. Verifique sua conexão de rede."
        };
      case "api_down":
        return {
          icon: CloudOff,
          color: "text-rose-400",
          title: title || "API Indisponível",
          description: description || "Não conseguimos conectar com o servidor financeiro. Tente em instantes."
        };
      case "first_access":
        return {
          icon: Sparkles,
          color: "text-cyan-500",
          title: title || "Bem-vindo ao Financeiro!",
          description: description || "Comece configurando sua primeira conta ou registrando uma movimentação operacional."
        };
      case "empty":
      default:
        return {
          icon: FolderOpen,
          color: "text-muted-foreground/50",
          title: title || "Sem dados para exibição",
          description: description || "Nenhum registro de transação foi localizado sob as condições informadas."
        };
    }
  };

  const meta = getMeta();
  const Icon = meta.icon;

  return (
    <div
      role="status"
      aria-live="polite"
      className={cn(
        "flex flex-col items-center justify-center p-8 text-center rounded-2xl border border-border/40 dark:border-white/[0.03] bg-card/40 select-none min-h-[220px]",
        className
      )}
    >
      <div className={cn("p-4 rounded-full bg-muted/30 dark:bg-white/[0.01] mb-3.5", meta.color)}>
        <Icon className="h-7 w-7" aria-hidden="true" />
      </div>
      
      <h3 className="text-xs font-bold text-foreground uppercase tracking-widest leading-none">{meta.title}</h3>
      <p className="text-[11px] text-muted-foreground mt-2 max-w-sm leading-relaxed">{meta.description}</p>

      {actionLabel && onAction && (
        <Button
          onClick={onAction}
          size="sm"
          className="mt-4.5 rounded-full text-xs font-semibold px-4.5 gap-1.5 focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none"
        >
          {actionLabel}
          <ArrowRight className="h-3.5 w-3.5" />
        </Button>
      )}
    </div>
  );
});
