"use client";

import { RefreshCcw, Download, Bell } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import type { DashboardRole } from "../types";
import type { DashboardFiltersValues } from "../filters-schema";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

type Option = { value: string; label: string };

const periodOptions: Option[] = [
  { value: "today", label: "Hoje" },
  { value: "week", label: "Semana" },
  { value: "month", label: "Mês" },
  { value: "quarter", label: "Trimestre" }
];

const branchOptions: Option[] = [
  { value: "all", label: "Todas filiais" },
  { value: "Matriz", label: "Matriz" },
  { value: "Centro", label: "Centro" },
  { value: "Sul", label: "Sul" }
];

export function DashboardTopbar({
  role,
  onRoleChange,
  title,
  subtitle,
  filters,
  onFilterChange,
  onRefresh,
  onExport
}: {
  role: DashboardRole;
  onRoleChange?: (role: DashboardRole) => void;
  title?: string;
  subtitle?: string;
  filters: DashboardFiltersValues;
  onFilterChange: (key: keyof DashboardFiltersValues, value: string | null) => void;
  onRefresh: () => void;
  onExport: () => void;
}) {
  return (
    <motion.section
      initial={{ opacity: 0, y: -8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="relative rounded-2xl card-premium px-6 py-6 overflow-hidden"
    >
      {/* Assinatura visual sutil */}
      <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-foreground">
            {title ?? (role === "gerente" ? "Visão estratégica" : "Performance comercial")}
          </h1>
          <p className="mt-0.5 text-[13px] text-muted-foreground/90">
            {subtitle ?? "Indicadores principais, vendas e desempenho em tempo real"}
          </p>
        </div>

        <div className="flex items-center gap-2">
          {onRoleChange && (
            <Select value={role} onValueChange={(v) => onRoleChange(v as DashboardRole)}>
              <SelectTrigger className="w-[160px] h-9 rounded-full border-border bg-neutral-100 dark:bg-white/[0.04] dark:border-white/[0.08] text-sm font-medium transition-all duration-200">
                <SelectValue placeholder="Perfil" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="gerente">Gerente</SelectItem>
                <SelectItem value="vendedor">Vendedor</SelectItem>
              </SelectContent>
            </Select>
          )}
          <Button
            variant="outline"
            size="sm"
            onClick={onExport}
            className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
          >
            <Download className="h-4 w-4" />
            Exportar
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={onRefresh}
            className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
          >
            <RefreshCcw className="h-4 w-4" />
            Atualizar
          </Button>
          <Button variant="ghost" size="icon" className="h-9 w-9 rounded-full transition-all duration-200" aria-label="Notificações">
            <Bell className="h-4 w-4" />
          </Button>
        </div>
      </div>

      {/* Filtros pill */}
      <div className="mt-6 flex flex-wrap gap-2">
        <Select value={filters.period} onValueChange={(v) => onFilterChange("period", v)}>
          <SelectTrigger className="h-9 w-[120px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Período" />
          </SelectTrigger>
          <SelectContent>
            {periodOptions.map((o) => (
              <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>
            ))}
          </SelectContent>
        </Select>
        <Select value={filters.branch} onValueChange={(v) => onFilterChange("branch", v)}>
          <SelectTrigger className="h-9 w-[140px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Filial" />
          </SelectTrigger>
          <SelectContent>
            {branchOptions.map((o) => (
              <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>
            ))}
          </SelectContent>
        </Select>
        <Select value={filters.seller} onValueChange={(v) => onFilterChange("seller", v)}>
          <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Vendedor" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos</SelectItem>
            <SelectItem value="Ana">Ana</SelectItem>
            <SelectItem value="Carlos">Carlos</SelectItem>
            <SelectItem value="Julia">Julia</SelectItem>
          </SelectContent>
        </Select>
        <Select value={filters.saleType} onValueChange={(v) => onFilterChange("saleType", v)}>
          <SelectTrigger className="h-9 w-[130px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Tipo" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos tipos</SelectItem>
            <SelectItem value="pdv">PDV</SelectItem>
            <SelectItem value="nfe">NF-e</SelectItem>
            <SelectItem value="nfce">NFC-e</SelectItem>
            <SelectItem value="condicional">Condicional</SelectItem>
          </SelectContent>
        </Select>
        <Select value={filters.status} onValueChange={(v) => onFilterChange("status", v)}>
          <SelectTrigger className="h-9 w-[120px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Status" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos</SelectItem>
            <SelectItem value="open">Abertos</SelectItem>
            <SelectItem value="closed">Fechados</SelectItem>
            <SelectItem value="pending">Pendentes</SelectItem>
          </SelectContent>
        </Select>
        <Select value={filters.paymentMethod} onValueChange={(v) => onFilterChange("paymentMethod", v)}>
          <SelectTrigger className="h-9 w-[140px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
            <SelectValue placeholder="Pagamento" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todas formas</SelectItem>
            <SelectItem value="cartao">Cartão</SelectItem>
            <SelectItem value="pix">PIX</SelectItem>
            <SelectItem value="dinheiro">Dinheiro</SelectItem>
            <SelectItem value="convenio">Convênio</SelectItem>
          </SelectContent>
        </Select>
      </div>
    </motion.section>
  );
}
