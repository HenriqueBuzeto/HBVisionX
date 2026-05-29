"use client";

import { useMemo, useState } from "react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

import { mockClientes } from "@/features/registry/entities/clientes/mocks";

import { Gift, Sparkles, Users } from "lucide-react";

type ReferralRow = {
  id: string;
  code?: string;
  name: string;
  referredCount: number;
  rewards: number;
};

export default function CrmIndicacoesPage() {
  const [selected, setSelected] = useState<string | null>(null);

  const rows = useMemo<ReferralRow[]>(() => {
    return mockClientes.slice(0, 16).map((c) => {
      const seed = c.id.split("").reduce((acc, ch) => acc + ch.charCodeAt(0), 0);
      const referredCount = seed % 7;
      const rewards = referredCount * 25;
      return {
        id: c.id,
        code: c.data.code,
        name: c.data.name,
        referredCount,
        rewards
      };
    });
  }, []);

  const stats = useMemo(() => {
    const totalReferrers = rows.filter((r) => r.referredCount > 0).length;
    const totalReferred = rows.reduce((acc, r) => acc + r.referredCount, 0);
    const totalRewards = rows.reduce((acc, r) => acc + r.rewards, 0);
    const top = rows.slice().sort((a, b) => b.referredCount - a.referredCount)[0];
    return { totalReferrers, totalReferred, totalRewards, top };
  }, [rows]);

  const kpis = useMemo<KpiItem[]>(
    () => [
      {
        id: "crm-ref-total",
        label: "Clientes indicados",
        value: String(stats.totalReferred),
        delta: "+2.1%",
        trend: "up",
        tone: "success",
        comparisonLabel: "Últimos 30 dias",
        comparisonValue: String(Math.max(0, Math.round(stats.totalReferred * 0.34))),
        sparkline: [2, 3, 3, 4, 5, 5, 6].map((v) => v + (stats.totalReferred % 2))
      },
      {
        id: "crm-ref-referrers",
        label: "Indicadores",
        value: String(stats.totalReferrers),
        delta: stats.totalReferrers ? "+1" : "0",
        trend: stats.totalReferrers ? "up" : "neutral",
        tone: stats.totalReferrers ? "success" : undefined,
        comparisonLabel: "Base",
        comparisonValue: String(rows.length),
        sparkline: [1, 1, 2, 2, 3, 3, 4].map((v) => v + (stats.totalReferrers % 2))
      },
      {
        id: "crm-ref-rewards",
        label: "Bônus (R$)",
        value: String(stats.totalRewards),
        delta: "+0.8%",
        trend: "up",
        tone: "success",
        comparisonLabel: "Payout",
        comparisonValue: "Mensal",
        sparkline: [50, 80, 90, 120, 130, 160, 175].map((v) => v + (stats.totalRewards % 10))
      },
      {
        id: "crm-ref-top",
        label: "Top indicador",
        value: stats.top ? `${stats.top.referredCount}` : "—",
        delta: "↑",
        trend: "up",
        tone: "success",
        comparisonLabel: "Cliente",
        comparisonValue: stats.top?.name ?? "—",
        sparkline: [1, 1, 2, 3, 3, 4, 4]
      },
      {
        id: "crm-ref-program",
        label: "Programa",
        value: "Ativo",
        delta: "→",
        trend: "neutral",
        comparisonLabel: "Regra",
        comparisonValue: "R$ 25 por indicação",
        sparkline: [1, 1, 1, 1, 1, 1, 1]
      }
    ],
    [rows.length, stats.totalReferrers, stats.totalReferred, stats.totalRewards, stats.top]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Indicações"
          subtitle="Acompanhe impacto, ranking e bônus para aumentar aquisição orgânica."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Indicações" }
          ]}
          actions={
            <Button variant="outline">
              <Sparkles className="h-4 w-4" />
              Configurar bônus
            </Button>
          }
        />
      }
    >
      <div className="space-y-4">
        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(249,115,22,0.10),transparent_55%)]" />
          <div className="relative p-4 md:p-5">
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {kpis.map((item, index) => (
                <KpiCard key={item.id} item={item} index={index} compact />
              ))}
            </div>
          </div>
        </section>

        <section className="grid gap-3 lg:grid-cols-3">
          {rows
            .slice()
            .sort((a, b) => b.referredCount - a.referredCount)
            .map((r, idx) => (
              <button
                key={r.id}
                type="button"
                onClick={() => setSelected(r.id)}
                className={cn(
                  "card-premium rounded-[18px] p-5 text-left transition-all duration-200 ease-out hover:-translate-y-px",
                  selected === r.id && "ring-2 ring-primary/25"
                )}
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                      {r.code ?? r.id} · Ranking #{idx + 1}
                    </div>
                    <div className="mt-2 text-[1.05rem] font-semibold tracking-tight text-foreground truncate">{r.name}</div>
                    <div className="mt-2 text-sm text-muted-foreground/85">{r.referredCount} indicações</div>
                  </div>
                  <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                    <Users className="h-4 w-4 text-muted-foreground/75" />
                  </div>
                </div>

                <div className="mt-4 grid grid-cols-2 gap-3">
                  <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3">
                    <div className="text-xs text-muted-foreground">Impacto</div>
                    <div className="mt-1 font-semibold text-foreground tabular-nums">{r.referredCount} novos</div>
                  </div>
                  <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3">
                    <div className="text-xs text-muted-foreground">Bônus</div>
                    <div className="mt-1 font-semibold text-foreground tabular-nums">R$ {r.rewards}</div>
                  </div>
                </div>

                <div className="mt-4 flex items-center justify-between gap-2">
                  <Badge className={cn("h-6", r.referredCount ? "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300" : "bg-slate-500/12 text-slate-700 dark:text-slate-300")}>
                    {r.referredCount ? "Ativo" : "Sem indicações"}
                  </Badge>
                  <Button size="sm" variant="outline" onClick={(e) => e.stopPropagation()}>
                    <Gift className="h-4 w-4" />
                    Premiar
                  </Button>
                </div>
              </button>
            ))}
        </section>
      </div>
    </RegistryPageLayout>
  );
}
