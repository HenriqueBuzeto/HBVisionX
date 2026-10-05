"use client";

import React, { useState } from "react";
import {
  Calendar,
  Filter,
  X,
  SlidersHorizontal,
  ChevronDown,
  RotateCcw
} from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
  DropdownMenuSeparator
} from "@/components/ui/dropdown-menu";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
  SheetFooter
} from "@/components/ui/sheet";
import {
  DatePreset,
  PeriodComparison,
  BranchOption,
  SellerOption,
  CustomerOption
} from "./types";

interface GlobalReportFiltersProps {
  startDate: string;
  endDate: string;
  onDateChange: (start: string, end: string, preset: DatePreset) => void;
  preset: DatePreset;
  comparison: PeriodComparison;
  onComparisonChange: (comp: PeriodComparison) => void;
  branchId: string;
  onBranchChange: (branchId: string) => void;
  branches: BranchOption[];
  // Filtros secundários
  sellerUserId?: string;
  onSellerChange?: (id: string) => void;
  sellers?: SellerOption[];
  customerId?: string;
  onCustomerChange?: (id: string) => void;
  customers?: CustomerOption[];
  paymentMethod?: string;
  onPaymentMethodChange?: (method: string) => void;
  status?: string;
  onStatusChange?: (status: string) => void;
  // Ações
  onApply: () => void;
  onClear: () => void;
  loading?: boolean;
}

export function GlobalReportFilters({
  startDate,
  endDate,
  onDateChange,
  preset,
  comparison,
  onComparisonChange,
  branchId,
  onBranchChange,
  branches,
  sellerUserId = "",
  onSellerChange,
  sellers = [],
  customerId = "",
  onCustomerChange,
  customers = [],
  paymentMethod = "",
  onPaymentMethodChange,
  status = "",
  onStatusChange,
  onApply,
  onClear,
  loading = false
}: GlobalReportFiltersProps) {
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  // Helper para setar presets de datas
  const applyPreset = (newPreset: DatePreset) => {
    const today = new Date();
    let s = "";
    let e = "";

    const formatYMD = (d: Date) => d.toISOString().split("T")[0];

    switch (newPreset) {
      case "today": {
        s = formatYMD(today);
        e = formatYMD(today);
        break;
      }
      case "yesterday": {
        const y = new Date(today);
        y.setDate(today.getDate() - 1);
        s = formatYMD(y);
        e = formatYMD(y);
        break;
      }
      case "last7days": {
        const past = new Date(today);
        past.setDate(today.getDate() - 7);
        s = formatYMD(past);
        e = formatYMD(today);
        break;
      }
      case "last30days": {
        const past = new Date(today);
        past.setDate(today.getDate() - 30);
        s = formatYMD(past);
        e = formatYMD(today);
        break;
      }
      case "thisMonth": {
        const first = new Date(today.getFullYear(), today.getMonth(), 1);
        s = formatYMD(first);
        e = formatYMD(today);
        break;
      }
      case "lastMonth": {
        const first = new Date(today.getFullYear(), today.getMonth() - 1, 1);
        const last = new Date(today.getFullYear(), today.getMonth(), 0);
        s = formatYMD(first);
        e = formatYMD(last);
        break;
      }
      case "thisYear": {
        const first = new Date(today.getFullYear(), 0, 1);
        s = formatYMD(first);
        e = formatYMD(today);
        break;
      }
      default:
        break;
    }

    if (newPreset !== "custom") {
      onDateChange(s, e, newPreset);
    }
  };

  const presetLabels: Record<DatePreset, string> = {
    today: "Hoje",
    yesterday: "Ontem",
    last7days: "Últimos 7 dias",
    last30days: "Últimos 30 dias",
    thisMonth: "Este mês",
    lastMonth: "Mês anterior",
    thisYear: "Este ano",
    custom: "Personalizado"
  };

  const comparisonLabels: Record<PeriodComparison, string> = {
    none: "Sem comparação",
    previous_period: "Período anterior",
    previous_year: "Mesmo período ano anterior"
  };

  // Contagem de filtros secundários ativos
  const activeSecondaryCount = [
    sellerUserId,
    customerId,
    paymentMethod,
    status
  ].filter(Boolean).length;

  const hasSecondaryFilters = Boolean(
    (onSellerChange && sellers.length > 0) ||
    (onCustomerChange && customers.length > 0) ||
    onPaymentMethodChange ||
    onStatusChange
  );

  return (
    <div className="sticky top-0 z-20 bg-background/95 backdrop-blur-md border border-border/70 rounded-xl p-2.5 shadow-sm space-y-2">
      <div className="flex flex-wrap items-center justify-between gap-2.5">
        {/* Filtros Primários */}
        <div className="flex flex-wrap items-center gap-2">
          {/* Preset Selector */}
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                variant="outline"
                size="sm"
                className="h-8 gap-2 border-border/80 bg-background text-xs font-semibold px-3"
              >
                <Calendar className="h-3.5 w-3.5 text-orange-600 dark:text-orange-400" />
                <span>{presetLabels[preset] || "Período"}</span>
                <ChevronDown className="h-3 w-3 opacity-50" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-48">
              <DropdownMenuItem onClick={() => applyPreset("today")} className="text-xs">Hoje</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("yesterday")} className="text-xs">Ontem</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("last7days")} className="text-xs">Últimos 7 dias</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("last30days")} className="text-xs">Últimos 30 dias</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("thisMonth")} className="text-xs">Este mês</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("lastMonth")} className="text-xs">Mês anterior</DropdownMenuItem>
              <DropdownMenuItem onClick={() => applyPreset("thisYear")} className="text-xs">Este ano</DropdownMenuItem>
              <DropdownMenuSeparator />
              <DropdownMenuItem onClick={() => onDateChange(startDate, endDate, "custom")} className="text-xs">
                Personalizado...
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>

          {/* Date Range Inputs se custom */}
          {preset === "custom" && (
            <div className="flex items-center gap-1.5 bg-muted/40 p-1 rounded-lg border border-border/60">
              <input
                type="date"
                value={startDate}
                onChange={(e) => onDateChange(e.target.value, endDate, "custom")}
                className="h-6 rounded bg-transparent px-1.5 text-xs text-foreground focus:outline-none"
              />
              <span className="text-[11px] text-muted-foreground">até</span>
              <input
                type="date"
                value={endDate}
                onChange={(e) => onDateChange(startDate, e.target.value, "custom")}
                className="h-6 rounded bg-transparent px-1.5 text-xs text-foreground focus:outline-none"
              />
            </div>
          )}

          {/* Comparação Temporal */}
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                variant="outline"
                size="sm"
                className={`h-8 gap-1.5 text-xs font-medium px-2.5 border-border/80 ${
                  comparison !== "none" ? "bg-orange-500/10 text-orange-600 dark:text-orange-400 border-orange-500/30" : "bg-background"
                }`}
              >
                <span>Comparar: {comparison === "none" ? "Nenhum" : comparison === "previous_period" ? "Período anterior" : "Ano anterior"}</span>
                <ChevronDown className="h-3 w-3 opacity-50" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-56">
              <DropdownMenuItem onClick={() => onComparisonChange("none")} className="text-xs">
                Sem comparação
              </DropdownMenuItem>
              <DropdownMenuItem onClick={() => onComparisonChange("previous_period")} className="text-xs">
                Comparar com período anterior
              </DropdownMenuItem>
              <DropdownMenuItem onClick={() => onComparisonChange("previous_year")} className="text-xs">
                Comparar com mesmo período ano anterior
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>

          {/* Filiais Scope */}
          {branches.length > 0 && (
            <div className="flex items-center">
              <select
                value={branchId}
                onChange={(e) => onBranchChange(e.target.value)}
                className="h-8 max-w-[180px] sm:max-w-[220px] truncate rounded-lg border border-border/80 bg-background px-2.5 text-xs font-medium text-foreground focus:outline-none focus:ring-1 focus:ring-orange-500"
              >
                <option value="">Todas as filiais permitidas</option>
                {branches.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </div>
          )}

          {/* Sheet Secundária "Mais Filtros" */}
          {hasSecondaryFilters && (
            <Sheet open={isDrawerOpen} onOpenChange={setIsDrawerOpen}>
              <SheetTrigger asChild>
                <Button
                  variant="outline"
                  size="sm"
                  className={`h-8 gap-1.5 text-xs font-medium px-3 border-border/80 ${
                    activeSecondaryCount > 0 ? "border-orange-500/50 bg-orange-500/10 text-orange-600 dark:text-orange-400 font-semibold" : "bg-background"
                  }`}
                >
                  <SlidersHorizontal className="h-3.5 w-3.5" />
                  <span>Mais filtros</span>
                  {activeSecondaryCount > 0 && (
                    <span className="flex h-4 w-4 items-center justify-center rounded-full bg-orange-600 text-[10px] font-bold text-white">
                      {activeSecondaryCount}
                    </span>
                  )}
                </Button>
              </SheetTrigger>

              <SheetContent side="right" className="w-[340px] sm:w-[420px] flex flex-col justify-between">
                <div className="space-y-5">
                  <SheetHeader>
                    <SheetTitle className="text-base font-bold text-foreground flex items-center gap-2">
                      <Filter className="h-4 w-4 text-orange-600" />
                      Filtros Avançados
                    </SheetTitle>
                  </SheetHeader>

                  <div className="space-y-4 text-xs">
                    {/* Vendedor */}
                    {onSellerChange && sellers.length > 0 && (
                      <div className="space-y-1.5">
                        <label className="font-semibold text-muted-foreground">Vendedor Responsável</label>
                        <select
                          value={sellerUserId}
                          onChange={(e) => onSellerChange(e.target.value)}
                          className="w-full h-8 rounded-lg border border-border bg-background px-2.5 text-xs"
                        >
                          <option value="">Todos os vendedores</option>
                          {sellers.map((s) => (
                            <option key={s.id} value={s.id}>
                              {s.name}
                            </option>
                          ))}
                        </select>
                      </div>
                    )}

                    {/* Cliente */}
                    {onCustomerChange && customers.length > 0 && (
                      <div className="space-y-1.5">
                        <label className="font-semibold text-muted-foreground">Cliente Específico</label>
                        <select
                          value={customerId}
                          onChange={(e) => onCustomerChange(e.target.value)}
                          className="w-full h-8 rounded-lg border border-border bg-background px-2.5 text-xs"
                        >
                          <option value="">Todos os clientes</option>
                          {customers.map((c) => (
                            <option key={c.id} value={c.id}>
                              {c.name}
                            </option>
                          ))}
                        </select>
                      </div>
                    )}

                    {/* Forma de Pagamento */}
                    {onPaymentMethodChange && (
                      <div className="space-y-1.5">
                        <label className="font-semibold text-muted-foreground">Forma de Pagamento</label>
                        <select
                          value={paymentMethod}
                          onChange={(e) => onPaymentMethodChange(e.target.value)}
                          className="w-full h-8 rounded-lg border border-border bg-background px-2.5 text-xs"
                        >
                          <option value="">Todas as formas</option>
                          <option value="cash">Dinheiro</option>
                          <option value="pix">PIX</option>
                          <option value="credit">Cartão de Crédito</option>
                          <option value="debit">Cartão de Débito</option>
                          <option value="store_credit">Crediário Próprio</option>
                        </select>
                      </div>
                    )}

                    {/* Status da Transação */}
                    {onStatusChange && (
                      <div className="space-y-1.5">
                        <label className="font-semibold text-muted-foreground">Status da Venda</label>
                        <select
                          value={status}
                          onChange={(e) => onStatusChange(e.target.value)}
                          className="w-full h-8 rounded-lg border border-border bg-background px-2.5 text-xs"
                        >
                          <option value="">Todos os status</option>
                          <option value="completed">Concluída</option>
                          <option value="cancelled">Cancelada</option>
                          <option value="draft">Rascunho</option>
                          <option value="pending_payment">Aguardando Pagamento</option>
                        </select>
                      </div>
                    )}
                  </div>
                </div>

                <SheetFooter className="flex-row gap-2 border-t pt-4">
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() => {
                      onClear();
                      setIsDrawerOpen(false);
                    }}
                    className="flex-1 h-9 text-xs"
                  >
                    Limpar Todos
                  </Button>
                  <Button
                    size="sm"
                    onClick={() => {
                      onApply();
                      setIsDrawerOpen(false);
                    }}
                    className="flex-1 h-9 bg-orange-600 hover:bg-orange-700 text-white text-xs font-semibold"
                  >
                    Aplicar Filtros
                  </Button>
                </SheetFooter>
              </SheetContent>
            </Sheet>
          )}
        </div>

        {/* Botão Aplicar e Limpar Rápidos */}
        <div className="flex items-center gap-1.5">
          <Button
            size="sm"
            onClick={onApply}
            disabled={loading}
            className="h-8 bg-orange-600 hover:bg-orange-700 text-white px-3 text-xs font-semibold rounded-lg"
          >
            {loading ? "Filtrando..." : "Aplicar"}
          </Button>

          {(branchId || activeSecondaryCount > 0 || preset !== "last30days") && (
            <Button
              variant="ghost"
              size="sm"
              onClick={onClear}
              className="h-8 px-2 text-xs text-muted-foreground hover:text-foreground"
              title="Restaurar filtros padrão"
            >
              <RotateCcw className="h-3.5 w-3.5" />
            </Button>
          )}
        </div>
      </div>

      {/* Chips de Filtros Ativos */}
      {activeSecondaryCount > 0 && (
        <div className="flex flex-wrap items-center gap-1.5 pt-1 text-[11px]">
          <span className="text-muted-foreground font-medium">Ativos:</span>
          {sellerUserId && (
            <span className="inline-flex items-center gap-1 bg-muted px-2 py-0.5 rounded border border-border/80">
              Vendedor: {sellers.find(s => s.id === sellerUserId)?.name || "Selecionado"}
              {onSellerChange && <X className="h-3 w-3 cursor-pointer hover:text-rose-500" onClick={() => { onSellerChange(""); onApply(); }} />}
            </span>
          )}
          {customerId && (
            <span className="inline-flex items-center gap-1 bg-muted px-2 py-0.5 rounded border border-border/80">
              Cliente: {customers.find(c => c.id === customerId)?.name || "Selecionado"}
              {onCustomerChange && <X className="h-3 w-3 cursor-pointer hover:text-rose-500" onClick={() => { onCustomerChange(""); onApply(); }} />}
            </span>
          )}
          {paymentMethod && (
            <span className="inline-flex items-center gap-1 bg-muted px-2 py-0.5 rounded border border-border/80">
              Pagamento: {paymentMethod.toUpperCase()}
              {onPaymentMethodChange && <X className="h-3 w-3 cursor-pointer hover:text-rose-500" onClick={() => { onPaymentMethodChange(""); onApply(); }} />}
            </span>
          )}
          {status && (
            <span className="inline-flex items-center gap-1 bg-muted px-2 py-0.5 rounded border border-border/80">
              Status: {status.toUpperCase()}
              {onStatusChange && <X className="h-3 w-3 cursor-pointer hover:text-rose-500" onClick={() => { onStatusChange(""); onApply(); }} />}
            </span>
          )}
        </div>
      )}
    </div>
  );
}
