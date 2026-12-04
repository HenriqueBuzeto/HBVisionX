"use client";

import React from "react";
import { useRouter } from "next/navigation";
import { useSecurity } from "@/components/providers/SecurityProvider";
import {
  ShoppingBag,
  TrendingUp,
  DollarSign,
  Target,
  Clock,
  CheckCircle2,
  FileText,
  Calendar,
  XCircle,
  Percent,
  ArrowRight
} from "lucide-react";
import { Progress } from "@/components/ui/progress";
import { Button } from "@/components/ui/button";

export type SellerSummaryData = {
  salesTodayCount: number;
  salesTodayRevenue: number;
  averageTicketToday: number;
  canceledTodayCount: number;
  canceledTodayAmount: number;
  monthlyRevenue: number;
  targetAmount: number;
  achievedPercentage: number;
  remainingAmount: number;
  quickActions: {
    readyForPickupCount: number;
    inProductionCount: number;
    openQuotesCount: number;
    pendingAppointmentsCount: number;
  };
};

export function DashboardSellerPerformance({
  data,
  loading
}: {
  data: SellerSummaryData | null;
  loading: boolean;
}) {
  const router = useRouter();
  const { can } = useSecurity();

  if (loading || !data) {
    return (
      <div className="space-y-6 animate-pulse">
        <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
          {[...Array(4)].map((_, i) => (
            <div key={i} className="h-28 rounded-2xl bg-neutral-200/50 dark:bg-neutral-800/50" />
          ))}
        </div>
        <div className="h-32 rounded-2xl bg-neutral-200/50 dark:bg-neutral-800/50" />
      </div>
    );
  }

  const canViewSales = can("sales.view");
  const canViewOS = can("os.view");
  const canViewQuotes = can("quotes.view");
  const canViewGoals = can("sales.goals.view");

  return (
    <div className="space-y-8">
      {/* 1. Minhas Vendas Hoje & Desempenho Pessoal */}
      <div className="space-y-4">
        <div className="flex items-center justify-between">
          <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
            <ShoppingBag className="h-5 w-5 text-orange-500" />
            Minhas Vendas & Atendimento (Hoje)
          </h2>
          {canViewSales && (
            <button
              onClick={() => router.push("/comercial/vendas")}
              className="text-xs text-orange-500 hover:text-orange-600 font-semibold inline-flex items-center gap-1"
            >
              Ver minhas vendas <ArrowRight className="w-3.5 h-3.5" />
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
          {/* Card 1: Vendas Hoje */}
          <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.01] transition-all card-premium-orange">
            <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Minhas Vendas Hoje</div>
            <div className="text-3xl font-bold text-foreground">{data.salesTodayCount}</div>
            <div className="text-[11px] text-muted-foreground mt-1">Concluídas com sucesso</div>
          </div>

          {/* Card 2: Valor Vendido Hoje */}
          <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.01] transition-all card-premium-green">
            <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Faturado por Mim Hoje</div>
            <div className="text-3xl font-bold text-emerald-600 dark:text-emerald-400">
              R$ {data.salesTodayRevenue.toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
            </div>
            <div className="text-[11px] text-muted-foreground mt-1">Total em vendas concluídas</div>
          </div>

          {/* Card 3: Ticket Médio Pessoal */}
          <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.01] transition-all card-premium-blue">
            <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Meu Ticket Médio</div>
            <div className="text-3xl font-bold text-blue-600 dark:text-blue-400">
              R$ {data.averageTicketToday.toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
            </div>
            <div className="text-[11px] text-muted-foreground mt-1">Por venda no dia</div>
          </div>

          {/* Card 4: Cancelamentos / Devoluções */}
          <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.01] transition-all card-premium-red">
            <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Canceladas / Estornos</div>
            <div className="text-3xl font-bold text-red-500">{data.canceledTodayCount}</div>
            <div className="text-[11px] text-red-500/80 mt-1">
              {data.canceledTodayAmount > 0
                ? `R$ ${data.canceledTodayAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })} cancelados`
                : "Nenhum cancelamento hoje"}
            </div>
          </div>
        </div>
      </div>

      {/* 2. Progresso da Minha Meta do Mês */}
      {canViewGoals && (
        <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-6 shadow-sm space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/10 text-primary">
                <Target className="h-5 w-5" />
              </div>
              <div>
                <h3 className="text-base font-semibold text-foreground">Progresso da Minha Meta (Mês Atual)</h3>
                <p className="text-xs text-muted-foreground">
                  Acompanhamento individual de vendas vs objetivo fixado
                </p>
              </div>
            </div>

            <div className="text-right">
              <div className="text-2xl font-bold text-foreground">
                {data.achievedPercentage.toFixed(1)}%
              </div>
              <span className="text-xs text-muted-foreground">
                {data.remainingAmount > 0
                  ? `Faltam R$ ${data.remainingAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`
                  : "Meta mensal atingida! 🎯"}
              </span>
            </div>
          </div>

          <Progress value={Math.min(100, data.achievedPercentage)} className="h-3" />

          <div className="flex flex-wrap justify-between items-center text-xs text-muted-foreground pt-1">
            <span>
              Realizado:{" "}
              <strong className="text-foreground">
                R$ {data.monthlyRevenue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
              </strong>
            </span>
            <span>
              Alvo da Meta:{" "}
              <strong className="text-foreground">
                R$ {data.targetAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
              </strong>
            </span>
          </div>
        </div>
      )}

      {/* 3. Ações Rápidas de Venda & Atendimento */}
      <div className="space-y-4">
        <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
          <Clock className="h-5 w-5 text-orange-500" />
          Ações Rápidas de Venda & Entregas
        </h2>

        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
          {/* Card: Prontos para Retirada */}
          <div
            onClick={() => canViewOS && router.push("/ordens/laboratorio")}
            className={`rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-2 transition-all ${
              canViewOS ? "cursor-pointer hover:scale-[1.02] hover:border-emerald-500/30" : "opacity-75"
            }`}
          >
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-muted-foreground uppercase">Prontos p/ Retirada</span>
              <CheckCircle2 className="h-4 w-4 text-emerald-500" />
            </div>
            <div className="text-2xl font-bold text-foreground">{data.quickActions.readyForPickupCount}</div>
            <div className="text-[11px] text-muted-foreground">Óculos liberados para o cliente retirar</div>
          </div>

          {/* Card: Em Montagem / Lab */}
          <div
            onClick={() => canViewOS && router.push("/ordens/laboratorio")}
            className={`rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-2 transition-all ${
              canViewOS ? "cursor-pointer hover:scale-[1.02] hover:border-amber-500/30" : "opacity-75"
            }`}
          >
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-muted-foreground uppercase">No Laboratório / Montagem</span>
              <Clock className="h-4 w-4 text-amber-500" />
            </div>
            <div className="text-2xl font-bold text-foreground">{data.quickActions.inProductionCount}</div>
            <div className="text-[11px] text-muted-foreground">Ordens em confecção de lentes</div>
          </div>

          {/* Card: Orçamentos em Aberto */}
          <div
            onClick={() => canViewQuotes && router.push("/comercial/orcamentos")}
            className={`rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-2 transition-all ${
              canViewQuotes ? "cursor-pointer hover:scale-[1.02] hover:border-blue-500/30" : "opacity-75"
            }`}
          >
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-muted-foreground uppercase">Orçamentos em Aberto</span>
              <FileText className="h-4 w-4 text-blue-500" />
            </div>
            <div className="text-2xl font-bold text-foreground">{data.quickActions.openQuotesCount}</div>
            <div className="text-[11px] text-muted-foreground">Oportunidades criadas por você</div>
          </div>

          {/* Card: Atendimentos Hoje */}
          <div
            onClick={() => router.push("/dashboard/agenda")}
            className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-2 cursor-pointer hover:scale-[1.02] hover:border-purple-500/30 transition-all"
          >
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-muted-foreground uppercase">Atendimentos do Dia</span>
              <Calendar className="h-4 w-4 text-purple-500" />
            </div>
            <div className="text-2xl font-bold text-foreground">{data.quickActions.pendingAppointmentsCount}</div>
            <div className="text-[11px] text-muted-foreground">Consultas e provas agendadas</div>
          </div>
        </div>
      </div>
    </div>
  );
}

