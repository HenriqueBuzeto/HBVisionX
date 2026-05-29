"use client";

import Link from "next/link";
import { Plus, Download, Filter, RefreshCcw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

type CustomersPageHeaderProps = {
  onNew?: () => void;
  onExport?: () => void;
  onRefresh?: () => void;
  onAdvancedFilters?: () => void;
  canCreate?: boolean;
  canExport?: boolean;
};

export function CustomersPageHeader({
  onNew,
  onExport,
  onRefresh,
  onAdvancedFilters,
  canCreate = true,
  canExport = true
}: CustomersPageHeaderProps) {
  return (
    <motion.section
      initial={{ opacity: 0, y: -8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="space-y-6"
    >
      {/* Breadcrumb */}
      <nav aria-label="Breadcrumb" className="text-[13px]">
        <ol className="flex flex-wrap items-center gap-1 text-muted-foreground">
          <li>
            <Link href="/dashboard" className="hover:text-foreground hover:underline transition-colors">
              Dashboard
            </Link>
          </li>
          <li className="after:content-['/'] after:mx-2 after:text-muted-foreground/70">Cadastros</li>
          <li className="font-medium text-foreground">Clientes</li>
        </ol>
      </nav>

      {/* Title + Actions */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-foreground">Clientes</h1>
          <p className="mt-1 text-[14px] text-muted-foreground">
            Gestão da base de clientes, histórico e relacionamento
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {canCreate && onNew && (
            <Button
              onClick={onNew}
              className={cn(
                "h-9 gap-2 rounded-full px-5 font-semibold",
                "bg-[#f97316] text-white",
                "shadow-[0_8px_24px_rgba(249,115,22,0.22)]",
                "hover:-translate-y-[1px] hover:shadow-[0_10px_28px_rgba(249,115,22,0.26)]",
                "active:translate-y-[0.5px] active:scale-[0.995]",
                "relative overflow-hidden",
                "before:absolute before:inset-0 before:bg-[radial-gradient(120px_60px_at_30%_0%,rgba(255,255,255,0.35),transparent_60%)] before:opacity-80"
              )}
            >
              <Plus className="h-4 w-4" />
              Novo cliente
            </Button>
          )}
          {canExport && onExport && (
            <Button
              variant="outline"
              size="sm"
              onClick={onExport}
              className={cn(
                "h-9 gap-2 rounded-full border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] px-4 font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08] transition-all duration-200",
                "active:translate-y-[0.5px] active:scale-[0.998]"
              )}
            >
              <Download className="h-4 w-4" />
              Exportar
            </Button>
          )}
          {onAdvancedFilters && (
            <Button
              variant="outline"
              size="sm"
              onClick={onAdvancedFilters}
              className={cn(
                "h-9 gap-2 rounded-full border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] px-4 font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08] transition-all duration-200",
                "active:translate-y-[0.5px] active:scale-[0.998]"
              )}
            >
              <Filter className="h-4 w-4" />
              Filtros avançados
            </Button>
          )}
          {onRefresh && (
            <Button
              variant="outline"
              size="sm"
              onClick={onRefresh}
              className={cn(
                "h-9 gap-2 rounded-full border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] px-4 font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08] transition-all duration-200",
                "active:translate-y-[0.5px] active:scale-[0.998]"
              )}
            >
              <RefreshCcw className="h-4 w-4" />
              Atualizar
            </Button>
          )}
        </div>
      </div>
    </motion.section>
  );
}
