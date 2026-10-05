"use client";

import React, { useState } from "react";
import { cn } from "@/lib/utils";
import { Filter, Calendar, RotateCcw, Save, Bookmark, HelpCircle } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { DatePeriod, FinancialFilterState } from "./types";

interface FinancialFiltersProps {
  initialState?: Partial<FinancialFilterState>;
  onChange: (state: FinancialFilterState) => void;
  options?: {
    branches?: Array<{ id: string; name: string }>;
    bankAccounts?: Array<{ id: string; name: string }>;
    costCenters?: Array<{ id: string; name: string }>;
    categories?: Array<{ id: string; name: string }>;
    paymentMethods?: Array<{ id: string; name: string }>;
    statuses?: Array<{ id: string; name: string }>;
  };
  searchPlaceholder?: string;
  className?: string;
}

const periods: Array<{ value: DatePeriod; label: string }> = [
  { value: "today", label: "Hoje" },
  { value: "yesterday", label: "Ontem" },
  { value: "7days", label: "Últimos 7 dias" },
  { value: "30days", label: "Últimos 30 dias" },
  { value: "90days", label: "Últimos 90 dias" },
  { value: "year", label: "Este ano" },
  { value: "custom", label: "Personalizado" }
];

export function FinancialFilters({
  initialState,
  onChange,
  options = {},
  searchPlaceholder = "Pesquisa rápida (cliente, documento, categoria, etc.)...",
  className
}: FinancialFiltersProps) {
  const [filter, setFilter] = useState<FinancialFilterState>({
    period: "30days",
    ...initialState
  });
  
  const [showSavedFilters, setShowSavedFilters] = useState(false);
  const [savedFiltersList, setSavedFiltersList] = useState<Array<{ name: string; filter: FinancialFilterState }>>([
    { name: "Filtro Padrão (30 Dias)", filter: { period: "30days" } },
    { name: "Inadimplência Crítica", filter: { period: "90days", status: "overdue" } }
  ]);

  const updateFilter = (updates: Partial<FinancialFilterState>) => {
    const newState = { ...filter, ...updates };
    setFilter(newState);
    onChange(newState);
  };

  const resetFilters = () => {
    const defaultState: FinancialFilterState = {
      period: "30days",
      startDate: undefined,
      endDate: undefined,
      branchId: "all",
      bankAccountId: "all",
      costCenterId: "all",
      categoryId: "all",
      paymentMethod: "all",
      status: "all",
      searchQuery: ""
    };
    setFilter(defaultState);
    onChange(defaultState);
  };

  const saveCurrentFilter = () => {
    const name = prompt("Digite um nome para este filtro:");
    if (name) {
      const newList = [...savedFiltersList, { name, filter }];
      setSavedFiltersList(newList);
      alert("Filtro salvo com sucesso (em sessão)!");
    }
  };

  return (
    <div className={cn("rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-4 shadow-sm", className)}>
      {/* Top Row: Search and Quick Filter toggle */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex-1 min-w-0">
          <Input
            placeholder={searchPlaceholder}
            value={filter.searchQuery || ""}
            onChange={(e) => updateFilter({ searchQuery: e.target.value })}
            className="h-9 rounded-xl text-xs bg-muted/20 dark:bg-white/[0.01] border-border/70 focus-visible:ring-1 focus-visible:ring-primary/45"
          />
        </div>

        <div className="flex items-center gap-2 shrink-0">
          <DropdownSavedFilters
            savedFilters={savedFiltersList}
            onSelect={(selected) => {
              setFilter(selected);
              onChange(selected);
            }}
          />

          <Button
            onClick={saveCurrentFilter}
            variant="outline"
            size="sm"
            className="h-9 gap-1.5 rounded-full text-xs font-semibold px-3.5 border-border dark:border-white/[0.08]"
          >
            <Save className="h-3.5 w-3.5" />
            Salvar Filtro
          </Button>

          <Button
            onClick={resetFilters}
            variant="ghost"
            size="sm"
            className="h-9 gap-1.5 rounded-full text-xs font-semibold px-3.5 hover:bg-muted"
          >
            <RotateCcw className="h-3.5 w-3.5" />
            Limpar
          </Button>
        </div>
      </div>

      {/* Advanced Filter Grid */}
      <div className="grid gap-4 grid-cols-2 md:grid-cols-4 lg:grid-cols-6">
        {/* Period Selector */}
        <div className="space-y-1">
          <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Período</label>
          <Select value={filter.period} onValueChange={(val: DatePeriod) => updateFilter({ period: val })}>
            <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
              <SelectValue placeholder="Selecione o período" />
            </SelectTrigger>
            <SelectContent className="rounded-xl border border-border bg-popover text-xs">
              {periods.map((p) => (
                <SelectItem key={p.value} value={p.value} className="rounded-lg cursor-pointer">
                  {p.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Custom Date Inputs */}
        {filter.period === "custom" && (
          <>
            <div className="space-y-1">
              <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Início</label>
              <input
                type="date"
                value={filter.startDate || ""}
                onChange={(e) => updateFilter({ startDate: e.target.value })}
                className="flex h-9 w-full rounded-xl border border-border/75 bg-muted/10 dark:bg-white/[0.01] px-3 py-1 text-xs shadow-sm transition-colors focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring"
              />
            </div>
            <div className="space-y-1">
              <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Fim</label>
              <input
                type="date"
                value={filter.endDate || ""}
                onChange={(e) => updateFilter({ endDate: e.target.value })}
                className="flex h-9 w-full rounded-xl border border-border/75 bg-muted/10 dark:bg-white/[0.01] px-3 py-1 text-xs shadow-sm transition-colors focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring"
              />
            </div>
          </>
        )}

        {/* Branch Selector */}
        {options.branches && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Filial</label>
            <Select value={filter.branchId || "all"} onValueChange={(val) => updateFilter({ branchId: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todas" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todas</SelectItem>
                {options.branches.map((b) => (
                  <SelectItem key={b.id} value={b.id} className="rounded-lg cursor-pointer">{b.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}

        {/* Bank Account Selector */}
        {options.bankAccounts && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Conta/Banco</label>
            <Select value={filter.bankAccountId || "all"} onValueChange={(val) => updateFilter({ bankAccountId: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todas" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todas</SelectItem>
                {options.bankAccounts.map((a) => (
                  <SelectItem key={a.id} value={a.id} className="rounded-lg cursor-pointer">{a.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}

        {/* Cost Center Selector */}
        {options.costCenters && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Centro de Custo</label>
            <Select value={filter.costCenterId || "all"} onValueChange={(val) => updateFilter({ costCenterId: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todos</SelectItem>
                {options.costCenters.map((cc) => (
                  <SelectItem key={cc.id} value={cc.id} className="rounded-lg cursor-pointer">{cc.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}

        {/* Category Selector */}
        {options.categories && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Categoria</label>
            <Select value={filter.categoryId || "all"} onValueChange={(val) => updateFilter({ categoryId: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todas" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todas</SelectItem>
                {options.categories.map((c) => (
                  <SelectItem key={c.id} value={c.id} className="rounded-lg cursor-pointer">{c.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}

        {/* Payment Method Selector */}
        {options.paymentMethods && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Forma Pagto.</label>
            <Select value={filter.paymentMethod || "all"} onValueChange={(val) => updateFilter({ paymentMethod: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todas" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todas</SelectItem>
                {options.paymentMethods.map((m) => (
                  <SelectItem key={m.id} value={m.id} className="rounded-lg cursor-pointer">{m.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}

        {/* Status Selector */}
        {options.statuses && (
          <div className="space-y-1">
            <label className="text-[10px] font-bold text-muted-foreground/80 uppercase tracking-wider">Situação</label>
            <Select value={filter.status || "all"} onValueChange={(val) => updateFilter({ status: val })}>
              <SelectTrigger className="h-9 rounded-xl text-xs bg-muted/10 dark:bg-white/[0.01] border-border/75">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                <SelectItem value="all" className="rounded-lg cursor-pointer">Todos</SelectItem>
                {options.statuses.map((s) => (
                  <SelectItem key={s.id} value={s.id} className="rounded-lg cursor-pointer">{s.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        )}
      </div>
    </div>
  );
}

// Simple internal helper for dropdown saved filters
function DropdownSavedFilters({
  savedFilters,
  onSelect
}: {
  savedFilters: Array<{ name: string; filter: FinancialFilterState }>;
  onSelect: (filter: FinancialFilterState) => void;
}) {
  const [open, setOpen] = useState(false);

  return (
    <div className="relative">
      <Button
        onClick={() => setOpen(!open)}
        variant="outline"
        size="sm"
        className="h-9 gap-1.5 rounded-full text-xs font-semibold px-3.5 border-border dark:border-white/[0.08] bg-card/50"
      >
        <Bookmark className="h-3.5 w-3.5 text-primary" />
        Filtros Salvos
      </Button>

      {open && (
        <>
          <div className="fixed inset-0 z-30" onClick={() => setOpen(false)} />
          <div className="absolute right-0 mt-1.5 w-56 rounded-xl border border-border bg-popover p-1.5 shadow-2xl z-40 animate-fade-in font-sans text-xs">
            <div className="p-2 border-b border-border/40 font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Seus Filtros Guardados</div>
            <div className="space-y-0.5 mt-1">
              {savedFilters.map((sf, idx) => (
                <button
                  key={idx}
                  onClick={() => {
                    onSelect(sf.filter);
                    setOpen(false);
                  }}
                  className="w-full text-left px-3 py-2 rounded-lg hover:bg-muted text-foreground transition-colors flex items-center justify-between"
                >
                  <span className="truncate pr-2 font-medium">{sf.name}</span>
                </button>
              ))}
            </div>
          </div>
        </>
      )}
    </div>
  );
}
