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

import { Gift, Medal, Sparkles, Trophy } from "lucide-react";

type Tier = "bronze" | "silver" | "gold";

type LoyaltyRow = {
  id: string;
  code?: string;
  name: string;
  points: number;
  tier: Tier;
  progress: number;
  nextTierPoints: number;
};

function tierLabel(t: Tier) {
  if (t === "gold") return "Ouro";
  if (t === "silver") return "Prata";
  return "Bronze";
}

function tierTone(t: Tier) {
  if (t === "gold") return "bg-orange-500/15 text-[#b45309] dark:text-[#fdba74]";
  if (t === "silver") return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
  return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
}

export default function CrmFidelidadePage() {
  const [selected, setSelected] = useState<string | null>(null);

  const rows = useMemo<LoyaltyRow[]>(() => {
    return mockClientes.slice(0, 18).map((c) => {
      const seed = c.id.split("").reduce((acc, ch) => acc + ch.charCodeAt(0), 0);
      const points = 120 + (seed % 2400);
      const tier: Tier = points >= 2000 ? "gold" : points >= 900 ? "silver" : "bronze";
      const nextTierPoints = tier === "gold" ? 0 : tier === "silver" ? 2000 : 900;
      const progressBase = tier === "gold" ? 1 : tier === "silver" ? (points - 900) / (2000 - 900) : points / 900;
      const progress = Math.max(0, Math.min(1, progressBase));

      return {
        id: c.id,
        code: c.data.code,
        name: c.data.name,
        points,
        tier,
        progress,
        nextTierPoints
      };
    });
  }, []);

  const stats = useMemo(() => {
    const total = rows.length;
    const gold = rows.filter((r) => r.tier === "gold").length;
    const silver = rows.filter((r) => r.tier === "silver").length;
    const bronze = rows.filter((r) => r.tier === "bronze").length;
    const avg = total ? Math.round(rows.reduce((acc, r) => acc + r.points, 0) / total) : 0;
    return { total, gold, silver, bronze, avg };
  }, [rows]);

  const kpis = useMemo<KpiItem[]>(
    () => [
      {
        id: "crm-loy-total",
        label: "Clientes",
        value: String(stats.total),
        delta: "+0%",
        trend: "neutral",
        comparisonLabel: "Programa",
        comparisonValue: "Ativo",
        sparkline: [10, 11, 12, 12, 13, 14, 14].map((v) => v + (stats.total % 2))
      },
      {
        id: "crm-loy-gold",
        label: "Ouro",
        value: String(stats.gold),
        delta: stats.gold ? "+1" : "0",
        trend: stats.gold ? "up" : "neutral",
        tone: stats.gold ? "success" : undefined,
        comparisonLabel: "Benefícios",
        comparisonValue: "VIP",
        sparkline: [1, 1, 1, 2, 2, 2, 3].map((v) => v + (stats.gold % 2))
      },
      {
        id: "crm-loy-silver",
        label: "Prata",
        value: String(stats.silver),
        delta: stats.silver ? "+2" : "0",
        trend: stats.silver ? "up" : "neutral",
        tone: stats.silver ? "warning" : undefined,
        comparisonLabel: "Engajamento",
        comparisonValue: "Médio",
        sparkline: [3, 3, 4, 4, 5, 5, 6].map((v) => v + (stats.silver % 2))
      },
      {
        id: "crm-loy-avg",
        label: "Pontos médios",
        value: String(stats.avg),
        delta: "+1.4%",
        trend: "up",
        tone: "success",
        comparisonLabel: "vs. mês anterior",
        comparisonValue: String(Math.max(0, stats.avg - 30)),
        sparkline: [700, 720, 740, 760, 790, 820, 840].map((v) => v + (stats.avg % 20))
      },
      {
        id: "crm-loy-rewards",
        label: "Recompensas",
        value: "Prontas",
        delta: "→",
        trend: "neutral",
        comparisonLabel: "Ofertas",
        comparisonValue: "Cupom / Cashback",
        sparkline: [1, 1, 1, 1, 1, 1, 1]
      }
    ],
    [stats.avg, stats.gold, stats.silver, stats.total]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Fidelidade"
          subtitle="Pontuação, níveis e progresso do cliente para aumentar recompra."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Fidelidade" }
          ]}
          actions={
            <Button variant="outline">
              <Sparkles className="h-4 w-4" />
              Configurar benefícios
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
            .sort((a, b) => b.points - a.points)
            .map((r, idx) => {
              const next = r.nextTierPoints ? Math.max(0, r.nextTierPoints - r.points) : 0;
              return (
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
                      <div className="mt-2 text-sm text-muted-foreground/85">{r.points} pontos</div>
                    </div>
                    <div className="flex flex-col items-end gap-2">
                      <Badge className={cn("h-6", tierTone(r.tier))}>{tierLabel(r.tier)}</Badge>
                      <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                        {r.tier === "gold" ? <Trophy className="h-4 w-4 text-muted-foreground/75" /> : r.tier === "silver" ? <Medal className="h-4 w-4 text-muted-foreground/75" /> : <Gift className="h-4 w-4 text-muted-foreground/75" />}
                      </div>
                    </div>
                  </div>

                  <div className="mt-4">
                    <div className="flex items-center justify-between text-xs text-muted-foreground">
                      <span>Progresso</span>
                      <span className="tabular-nums">{Math.round(r.progress * 100)}%</span>
                    </div>
                    <div className="mt-2 h-2 overflow-hidden rounded-full bg-black/[0.06] dark:bg-white/[0.08]">
                      <div
                        className={cn(
                          "h-full rounded-full",
                          r.tier === "gold" ? "bg-orange-500/70" : r.tier === "silver" ? "bg-slate-500/70" : "bg-amber-500/70"
                        )}
                        style={{ width: `${Math.round(r.progress * 100)}%` }}
                      />
                    </div>
                    <div className="mt-3 flex items-center justify-between gap-2">
                      <div className="text-xs text-muted-foreground">
                        {r.tier === "gold" ? "Nível máximo" : `Faltam ${next} pontos para ${tierLabel(r.tier === "bronze" ? "silver" : "gold")}`}
                      </div>
                      <Button size="sm" variant="outline" onClick={(e) => e.stopPropagation()}>
                        <Sparkles className="h-4 w-4" />
                        Benefícios
                      </Button>
                    </div>
                  </div>
                </button>
              );
            })}
        </section>
      </div>
    </RegistryPageLayout>
  );
}
