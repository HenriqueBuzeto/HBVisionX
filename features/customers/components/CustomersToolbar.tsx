"use client";

import { Search, X } from "lucide-react";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

type CustomersToolbarProps = {
  search: string;
  onSearchChange: (v: string) => void;
  statusFilter: string;
  onStatusFilterChange: (v: string) => void;
  branchFilter: string;
  onBranchFilterChange: (v: string) => void;
  tipoFilter: string;
  onTipoFilterChange: (v: string) => void;
  convenioFilter: string;
  onConvenioFilterChange: (v: string) => void;
  onClear: () => void;
  resultCount?: number;
};

export function CustomersToolbar({
  search,
  onSearchChange,
  statusFilter,
  onStatusFilterChange,
  branchFilter,
  onBranchFilterChange,
  tipoFilter,
  onTipoFilterChange,
  convenioFilter,
  onConvenioFilterChange,
  onClear,
  resultCount
}: CustomersToolbarProps) {
  const hasFilters =
    search.trim() ||
    statusFilter !== "all" ||
    branchFilter !== "all" ||
    tipoFilter !== "all" ||
    convenioFilter !== "all";

  return (
    <motion.section
      initial={{ opacity: 0, y: -4 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.3, delay: 0.1, ease: [0.25, 0.46, 0.45, 0.94] }}
      className={cn(
        "relative overflow-hidden",
        "rounded-[18px]",
        "border border-black/[0.05] dark:border-white/[0.06]",
        "bg-white/[0.88] dark:bg-white/[0.04]",
        "shadow-[0_6px_24px_rgba(15,23,42,0.04)] dark:shadow-[0_16px_40px_-16px_rgba(0,0,0,0.55)]",
        "backdrop-blur-[10px]",
        "px-6 py-5"
      )}
    >
      <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />

      <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:gap-3">
        {/* Busca principal */}
        <div className="flex-1 min-w-0">
          <label className="sr-only">Buscar clientes</label>
          <div className="relative">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground/70" />
            <Input
              value={search}
              onChange={(e) => onSearchChange(e.target.value)}
              placeholder="Buscar por nome, documento, telefone ou código"
              className={cn(
                "h-10 pl-10 pr-4 rounded-xl",
                "border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05]",
                "text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "placeholder:text-muted-foreground/65",
                "focus-visible:ring-0 focus-visible:border-primary/40",
                "focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.14)]"
              )}
            />
          </div>
        </div>

        {/* Filtros */}
        <div className="flex flex-wrap items-center gap-2">
          <Select value={statusFilter} onValueChange={onStatusFilterChange}>
            <SelectTrigger
              className={cn(
                "h-10 w-[140px] rounded-xl border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] text-[13px] font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08]",
                "active:translate-y-[0.5px]",
                "focus:ring-0 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.12)]"
              )}
            >
              <SelectValue placeholder="Status" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos os status</SelectItem>
              <SelectItem value="active">Ativo</SelectItem>
              <SelectItem value="inactive">Inativo</SelectItem>
              <SelectItem value="blocked">Bloqueado</SelectItem>
            </SelectContent>
          </Select>

          <Select value={branchFilter} onValueChange={onBranchFilterChange}>
            <SelectTrigger
              className={cn(
                "h-10 w-[140px] rounded-xl border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] text-[13px] font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08]",
                "active:translate-y-[0.5px]",
                "focus:ring-0 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.12)]"
              )}
            >
              <SelectValue placeholder="Filial" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas filiais</SelectItem>
              <SelectItem value="Matriz">Matriz</SelectItem>
              <SelectItem value="Unidade Centro">Unidade Centro</SelectItem>
              <SelectItem value="Unidade Sul">Unidade Sul</SelectItem>
            </SelectContent>
          </Select>

          <Select value={tipoFilter} onValueChange={onTipoFilterChange}>
            <SelectTrigger
              className={cn(
                "h-10 w-[140px] rounded-xl border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] text-[13px] font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08]",
                "active:translate-y-[0.5px]",
                "focus:ring-0 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.12)]"
              )}
            >
              <SelectValue placeholder="Tipo" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos os tipos</SelectItem>
              <SelectItem value="pf">Pessoa Física</SelectItem>
              <SelectItem value="pj">Pessoa Jurídica</SelectItem>
              <SelectItem value="vip">VIP</SelectItem>
            </SelectContent>
          </Select>

          <Select value={convenioFilter} onValueChange={onConvenioFilterChange}>
            <SelectTrigger
              className={cn(
                "h-10 w-[150px] rounded-xl border border-black/[0.08] dark:border-white/[0.08]",
                "bg-white dark:bg-white/[0.05] text-[13px] font-semibold text-zinc-900 dark:text-zinc-100",
                "shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                "hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] dark:hover:bg-white/[0.08]",
                "active:translate-y-[0.5px]",
                "focus:ring-0 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.12)]"
              )}
            >
              <SelectValue placeholder="Convênio" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="Unimed">Unimed</SelectItem>
              <SelectItem value="Amil">Amil</SelectItem>
              <SelectItem value="Bradesco Saúde">Bradesco Saúde</SelectItem>
              <SelectItem value="SulAmérica">SulAmérica</SelectItem>
              <SelectItem value="sem">Sem convênio</SelectItem>
            </SelectContent>
          </Select>

          {hasFilters && (
            <Button
              variant="ghost"
              size="sm"
              onClick={onClear}
              className="h-10 gap-1.5 rounded-xl text-muted-foreground hover:text-foreground"
            >
              <X className="h-4 w-4" />
              Limpar
            </Button>
          )}
        </div>
      </div>

      {resultCount != null && (
        <p className="mt-3 text-[12px] text-muted-foreground">
          {resultCount} {resultCount === 1 ? "resultado encontrado" : "resultados encontrados"}
        </p>
      )}
    </motion.section>
  );
}
