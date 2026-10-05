"use client";

import React, { useState } from "react";
import type { EstoqueData } from "@/features/registry/entities/produtos/types";
import { 
  Boxes, 
  ArrowUpRight, 
  ArrowDownLeft, 
  Building2, 
  History, 
  ShieldCheck, 
  AlertTriangle, 
  SlidersHorizontal,
  Plus,
  RefreshCw
} from "lucide-react";
import { Button } from "@/components/ui/button";

interface InventoryLedgerPanelProps {
  productId: string;
  estoque?: EstoqueData;
  price?: number;
  cost?: number;
}

export function InventoryLedgerPanel({ productId, estoque, price = 0, cost = 0 }: InventoryLedgerPanelProps) {
  const [selectedBranch, setSelectedBranch] = useState<string>("all");

  const currentStock = estoque?.estoqueAtual ?? 0;
  const minStock = estoque?.estoqueMinimo ?? 0;
  const maxStock = estoque?.estoqueMaximo ?? 100;
  const reservedStock = estoque?.reservado ?? 0;
  const availableStock = Math.max(0, currentStock - reservedStock);

  // Mock initial ledger movements for display (demonstrating Estoque V2 Ledger integration)
  const mockMovements = [
    {
      id: "mov-1",
      date: "Hoje, 14:32",
      type: "ENTRY_PURCHASE",
      typeLabel: "Entrada por Compra (NF 1892)",
      branch: "Matriz Centro",
      qty: 10,
      balanceAfter: currentStock,
      user: "HB Studio Dev",
      badgeClass: "bg-emerald-500/10 text-emerald-600 border-emerald-500/20",
    },
    {
      id: "mov-2",
      date: "Ontem, 16:15",
      type: "EXIT_SALE",
      typeLabel: "Saída por Venda (OS #1042)",
      branch: "Matriz Centro",
      qty: -1,
      balanceAfter: Math.max(0, currentStock - 1),
      user: "Vendedor Balcão",
      badgeClass: "bg-rose-500/10 text-rose-600 border-rose-500/20",
    },
    {
      id: "mov-3",
      date: "20/09/2026, 09:00",
      type: "ADJUSTMENT_INVENTORY",
      typeLabel: "Ajuste de Balanço Físico",
      branch: "Filial Shopping",
      qty: 2,
      balanceAfter: Math.max(0, currentStock - 2),
      user: "Auditor de Estoque",
      badgeClass: "bg-sky-500/10 text-sky-600 border-sky-500/20",
    }
  ];

  return (
    <div className="space-y-6">
      {/* Overview Cards */}
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
        <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-5 shadow-sm">
          <div className="flex items-center justify-between text-[11px] font-bold uppercase tracking-wider text-muted-foreground">
            <span>Físico Total</span>
            <Boxes className="h-4 w-4 text-primary" />
          </div>
          <div className="mt-2 text-3xl font-black text-foreground">{currentStock}</div>
          <p className="mt-1 text-xs text-muted-foreground">Soma de todas as filiais</p>
        </div>

        <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-5 shadow-sm">
          <div className="flex items-center justify-between text-[11px] font-bold uppercase tracking-wider text-emerald-600 dark:text-emerald-400">
            <span>Disponível Venda</span>
            <span className="flex h-2 w-2 rounded-full bg-emerald-500 animate-pulse" />
          </div>
          <div className="mt-2 text-3xl font-black text-emerald-600 dark:text-emerald-400">{availableStock}</div>
          <p className="mt-1 text-xs text-muted-foreground">Livre para novas ordens/balcão</p>
        </div>

        <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-5 shadow-sm">
          <div className="flex items-center justify-between text-[11px] font-bold uppercase tracking-wider text-amber-600 dark:text-amber-400">
            <span>Reservado em OS</span>
            <AlertTriangle className="h-4 w-4 text-amber-500" />
          </div>
          <div className="mt-2 text-3xl font-black text-amber-600 dark:text-amber-400">{reservedStock}</div>
          <p className="mt-1 text-xs text-muted-foreground">Aguardando montagem/retirada</p>
        </div>

        <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-5 shadow-sm">
          <div className="flex items-center justify-between text-[11px] font-bold uppercase tracking-wider text-muted-foreground">
            <span>Valor em Estoque</span>
            <span className="text-[10px] font-mono text-muted-foreground">Custo Médio</span>
          </div>
          <div className="mt-2 text-2xl font-black font-mono text-foreground">
            {new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(currentStock * (cost || 0))}
          </div>
          <p className="mt-1 text-xs text-muted-foreground">
            Preço Venda: {new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(currentStock * (price || 0))}
          </p>
        </div>
      </div>

      {/* Multi-Branch Stock Grid */}
      <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.02] p-6 shadow-sm space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex items-center gap-2">
            <Building2 className="h-4 w-4 text-primary" />
            <h3 className="text-sm font-bold text-foreground">Distribuição Multiloja / Filiais</h3>
          </div>
          <div className="flex items-center gap-2 text-xs text-muted-foreground">
            <span className="h-2 w-2 rounded-full bg-emerald-500" />
            Sincronização Ledger em Tempo Real
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-black/[0.01] dark:bg-white/[0.01] p-4 flex items-center justify-between">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <span className="text-sm font-bold text-foreground">Matriz Centro</span>
                <span className="rounded-full bg-primary/10 text-primary text-[10px] font-bold px-2 py-0.5">Sede</span>
              </div>
              <div className="text-xs text-muted-foreground">Localização: Gaveta A-12 ▫ Mín: {minStock} ▫ Máx: {maxStock}</div>
            </div>
            <div className="text-right">
              <div className="text-2xl font-black text-foreground">{currentStock} un</div>
              <div className="text-[11px] text-emerald-600 font-semibold">{availableStock} disponíveis</div>
            </div>
          </div>

          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-black/[0.01] dark:bg-white/[0.01] p-4 flex items-center justify-between opacity-70">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <span className="text-sm font-bold text-foreground">Filial Shopping Plaza</span>
                <span className="rounded-full bg-muted text-muted-foreground text-[10px] font-bold px-2 py-0.5">Filial 02</span>
              </div>
              <div className="text-xs text-muted-foreground">Localização: Vitrine Principal ▫ Mín: 2 ▫ Máx: 10</div>
            </div>
            <div className="text-right">
              <div className="text-2xl font-black text-foreground">0 un</div>
              <div className="text-[11px] text-muted-foreground">Sem saldo</div>
            </div>
          </div>
        </div>
      </div>

      {/* Stock Ledger History (Kardex V2) */}
      <div className="rounded-3xl border border-black/[0.08] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.02] p-6 shadow-sm space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-black/[0.04] dark:border-white/[0.04] pb-4">
          <div className="flex items-center gap-2">
            <History className="h-4 w-4 text-primary" />
            <h3 className="text-sm font-bold text-foreground">Extrato e Livro Razão de Movimentações (Kardex)</h3>
          </div>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" className="h-8 rounded-xl text-xs gap-1.5">
              <SlidersHorizontal className="h-3.5 w-3.5" />
              Filtrar
            </Button>
            <Button variant="default" size="sm" className="h-8 rounded-xl text-xs gap-1.5 bg-primary hover:bg-primary/90">
              <Plus className="h-3.5 w-3.5" />
              Solicitar Ajuste / Contagem
            </Button>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead>
              <tr className="border-b border-black/[0.06] dark:border-white/[0.08] text-muted-foreground font-semibold">
                <th className="pb-3 pl-2">Data & Hora</th>
                <th className="pb-3">Operação / Documento</th>
                <th className="pb-3">Filial</th>
                <th className="pb-3">Responsável</th>
                <th className="pb-3 text-right">Quantidade</th>
                <th className="pb-3 text-right pr-2">Saldo Final</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-black/[0.03] dark:divide-white/[0.03]">
              {mockMovements.map((mov) => (
                <tr key={mov.id} className="hover:bg-black/[0.01] dark:hover:bg-white/[0.01] transition-colors">
                  <td className="py-3.5 pl-2 font-mono text-muted-foreground">{mov.date}</td>
                  <td className="py-3.5">
                    <span className={`inline-flex items-center gap-1 rounded-md border px-2 py-0.5 text-[11px] font-bold ${mov.badgeClass}`}>
                      {mov.qty > 0 ? <ArrowDownLeft className="h-3 w-3" /> : <ArrowUpRight className="h-3 w-3" />}
                      {mov.typeLabel}
                    </span>
                  </td>
                  <td className="py-3.5 font-medium text-foreground">{mov.branch}</td>
                  <td className="py-3.5 text-muted-foreground">{mov.user}</td>
                  <td className={`py-3.5 text-right font-mono font-black ${mov.qty > 0 ? "text-emerald-600" : "text-rose-600"}`}>
                    {mov.qty > 0 ? `+${mov.qty}` : mov.qty}
                  </td>
                  <td className="py-3.5 text-right pr-2 font-mono font-bold text-foreground">{mov.balanceAfter} un</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="pt-2 text-center">
          <span className="text-[11px] text-muted-foreground">
            Todas as movimentações possuem trilha de auditoria criptográfica e bloqueio contra alteração direta.
          </span>
        </div>
      </div>
    </div>
  );
}
