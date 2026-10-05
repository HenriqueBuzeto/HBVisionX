"use client";

import React from "react";
import { cn } from "@/lib/utils";
import { FinancialSkeleton } from "./FinancialSkeleton";
import { FinancialEmptyState } from "./FinancialEmptyState";

interface FinancialPageLayoutProps {
  children: React.ReactNode;
  sidebarContent?: React.ReactNode; // Executive summary or side panel
  isLoading?: boolean;
  isError?: boolean;
  errorMessage?: string;
  onRetry?: () => void;
  className?: string;
}

export function FinancialPageLayout({
  children,
  sidebarContent,
  isLoading = false,
  isError = false,
  errorMessage = "Não foi possível carregar as informações do módulo.",
  onRetry,
  className
}: FinancialPageLayoutProps) {
  if (isLoading) {
    return (
      <div className="space-y-6 pb-12 animate-pulse-subtle">
        <FinancialSkeleton variant="dashboard" />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="flex min-h-[50vh] items-center justify-center">
        <FinancialEmptyState
          type="error"
          title="Erro de Carregamento"
          description={errorMessage}
          actionLabel="Tentar Novamente"
          onAction={onRetry}
        />
      </div>
    );
  }

  return (
    <div className={cn("flex flex-col lg:flex-row gap-6 pb-12 w-full", className)}>
      <div className="flex-1 space-y-6 min-w-0">
        {children}
      </div>

      {sidebarContent && (
        <aside className="w-full lg:w-80 shrink-0 space-y-6 lg:border-l lg:border-border/40 lg:pl-6 dark:lg:border-white/[0.04]">
          {sidebarContent}
        </aside>
      )}
    </div>
  );
}
