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

import { AlertTriangle, ChevronRight, MessageCircle, Star, ThumbsDown, ThumbsUp, Wand2 } from "lucide-react";

type Segment = "all" | "promoter" | "neutral" | "detractor";

type NpsRow = {
  id: string;
  customerId: string;
  code?: string;
  name: string;
  score: number;
  segment: Exclude<Segment, "all">;
  channel: "WhatsApp" | "Email" | "Loja";
  createdAt: string;
  comment?: string;
};

function segmentLabel(s: Segment) {
  if (s === "promoter") return "Promotor";
  if (s === "neutral") return "Neutro";
  if (s === "detractor") return "Detrator";
  return "Todos";
}

function segmentTone(s: Segment) {
  if (s === "promoter") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (s === "neutral") return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
  if (s === "detractor") return "bg-rose-500/15 text-rose-700 dark:text-rose-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function toPtBrDate(iso: string) {
  return new Date(iso).toLocaleDateString("pt-BR", { day: "2-digit", month: "short" });
}

export default function CrmPesquisaSatisfacaoPage() {
  const [segment, setSegment] = useState<Segment>("all");
  const [followUp, setFollowUp] = useState<Record<string, boolean>>({});

  const rows = useMemo<NpsRow[]>(() => {
    const now = Date.now();
    return mockClientes.slice(0, 24).map((c, idx) => {
      const seed = c.id.split("").reduce((acc, ch) => acc + ch.charCodeAt(0), 0);
      const score = (seed + idx * 3) % 11;
      const segment: NpsRow["segment"] = score >= 9 ? "promoter" : score >= 7 ? "neutral" : "detractor";
      const channel: NpsRow["channel"] = idx % 3 === 0 ? "WhatsApp" : idx % 3 === 1 ? "Email" : "Loja";
      const createdAt = new Date(now - (idx * 86400000) / 2).toISOString();

      const comment =
        segment === "detractor"
          ? "Atendimento ok, mas senti demora e queria mais opções."
          : segment === "neutral"
            ? "Boa experiência, poderia ter mais novidades."
            : "Adorei! Atendimento impecável e me senti bem assistido.";

      return {
        id: `nps-${c.id}`,
        customerId: c.id,
        code: c.data.code,
        name: c.data.name,
        score,
        segment,
        channel,
        createdAt,
        comment
      };
    });
  }, []);

  const filtered = useMemo(() => {
    if (segment === "all") return rows;
    return rows.filter((r) => r.segment === segment);
  }, [rows, segment]);

  const stats = useMemo(() => {
    const total = rows.length;
    const promoters = rows.filter((r) => r.segment === "promoter").length;
    const neutrals = rows.filter((r) => r.segment === "neutral").length;
    const detractors = rows.filter((r) => r.segment === "detractor").length;
    const avg = total ? rows.reduce((acc, r) => acc + r.score, 0) / total : 0;
    const nps = total ? Math.round((promoters / total) * 100 - (detractors / total) * 100) : 0;
    const withComment = rows.filter((r) => (r.comment ?? "").trim().length > 0).length;
    return { total, promoters, neutrals, detractors, avg, nps, withComment };
  }, [rows]);

  const distribution = useMemo(() => {
    const byScore = new Array(11).fill(0) as number[];
    for (const r of rows) byScore[r.score] += 1;
    return byScore;
  }, [rows]);

  const kpis = useMemo<KpiItem[]>(
    () => [
      {
        id: "crm-nps-score",
        label: "NPS",
        value: String(stats.nps),
        delta: stats.nps >= 50 ? "+" + Math.min(8, Math.round(stats.nps / 20)) : "+1",
        trend: "up",
        tone: stats.nps >= 50 ? "success" : stats.nps >= 0 ? "warning" : "danger",
        comparisonLabel: "Meta",
        comparisonValue: "50",
        sparkline: [35, 38, 42, 45, 50, 52, 55].map((v) => v + (stats.nps % 7))
      },
      {
        id: "crm-nps-promoters",
        label: "Promotores (9–10)",
        value: String(stats.promoters),
        delta: "+" + Math.min(5, stats.promoters),
        trend: "up",
        tone: "success",
        comparisonLabel: "Base",
        comparisonValue: String(stats.total),
        sparkline: [4, 4, 5, 6, 6, 7, 8].map((v) => v + (stats.promoters % 2))
      },
      {
        id: "crm-nps-detractors",
        label: "Detratores (0–6)",
        value: String(stats.detractors),
        delta: stats.detractors ? "+" + Math.min(3, stats.detractors) : "0",
        trend: stats.detractors ? "up" : "neutral",
        tone: stats.detractors ? "danger" : undefined,
        comparisonLabel: "Risco",
        comparisonValue: stats.detractors ? "Atenção" : "OK",
        sparkline: [2, 2, 3, 3, 3, 2, 2].map((v) => v + (stats.detractors % 2))
      },
      {
        id: "crm-nps-avg",
        label: "Nota média",
        value: stats.avg ? stats.avg.toFixed(1) : "0.0",
        delta: "+0.2",
        trend: "up",
        tone: "success",
        comparisonLabel: "Últimos 7 dias",
        comparisonValue: (Math.max(0, stats.avg - 0.3)).toFixed(1),
        sparkline: [7.1, 7.3, 7.2, 7.4, 7.6, 7.7, 7.8]
      },
      {
        id: "crm-nps-comments",
        label: "Com feedback",
        value: String(stats.withComment),
        delta: "+0%",
        trend: "neutral",
        comparisonLabel: "Cobertura",
        comparisonValue: stats.total ? `${Math.round((stats.withComment / stats.total) * 100)}%` : "—",
        sparkline: [40, 42, 44, 45, 45, 46, 47]
      }
    ],
    [stats.avg, stats.detractors, stats.nps, stats.promoters, stats.total, stats.withComment]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Pesquisa de satisfação"
          subtitle="NPS, feedback e automações — visão premium com insights e ações rápidas."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Pesquisa de satisfação" }
          ]}
          actions={
            <Button variant="outline">
              <Wand2 className="h-4 w-4" />
              Criar automação
            </Button>
          }
        />
      }
    >
      <div className="space-y-4">
        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(59,130,246,0.11),transparent_55%)]" />
          <div className="relative p-4 md:p-5">
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {kpis.map((item, index) => (
                <KpiCard key={item.id} item={item} index={index} compact />
              ))}
            </div>
          </div>
        </section>

        <section className="grid gap-3 lg:grid-cols-3">
          <button
            type="button"
            onClick={() => setSegment("detractor")}
            className="card-premium rounded-[18px] p-5 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Insight</div>
                <div className="mt-2 text-base font-semibold tracking-tight text-foreground">Detratores para recuperar</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Priorize follow-up em até 24h para reduzir churn.</div>
              </div>
              <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                <AlertTriangle className="h-4 w-4 text-muted-foreground/75" />
              </div>
            </div>
            <div className="mt-4 flex items-center justify-between">
              <Badge className={cn("h-6", segmentTone("detractor"))}>{stats.detractors} detratores</Badge>
              <span className="inline-flex items-center gap-1 text-xs text-muted-foreground">
                Ver lista
                <ChevronRight className="h-3.5 w-3.5" />
              </span>
            </div>
          </button>

          <button
            type="button"
            onClick={() => setSegment("neutral")}
            className="card-premium rounded-[18px] p-5 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Insight</div>
                <div className="mt-2 text-base font-semibold tracking-tight text-foreground">Neutros com potencial</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Ofereça benefício leve para converter em promotor.</div>
              </div>
              <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                <Star className="h-4 w-4 text-muted-foreground/75" />
              </div>
            </div>
            <div className="mt-4 flex items-center justify-between">
              <Badge className={cn("h-6", segmentTone("neutral"))}>{stats.neutrals} neutros</Badge>
              <span className="inline-flex items-center gap-1 text-xs text-muted-foreground">
                Filtrar
                <ChevronRight className="h-3.5 w-3.5" />
              </span>
            </div>
          </button>

          <button
            type="button"
            onClick={() => setSegment("promoter")}
            className="card-premium rounded-[18px] p-5 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Insight</div>
                <div className="mt-2 text-base font-semibold tracking-tight text-foreground">Promotores para indicar</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Convide para avaliação e programa de indicação.</div>
              </div>
              <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                <ThumbsUp className="h-4 w-4 text-muted-foreground/75" />
              </div>
            </div>
            <div className="mt-4 flex items-center justify-between">
              <Badge className={cn("h-6", segmentTone("promoter"))}>{stats.promoters} promotores</Badge>
              <span className="inline-flex items-center gap-1 text-xs text-muted-foreground">
                Filtrar
                <ChevronRight className="h-3.5 w-3.5" />
              </span>
            </div>
          </button>
        </section>

        <section className="grid gap-3 lg:grid-cols-5">
          <div className="card-premium rounded-[18px] p-5 lg:col-span-2">
            <div className="flex items-center justify-between gap-2">
              <div>
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Distribuição 0–10</div>
                <div className="mt-2 text-base font-semibold tracking-tight text-foreground">Como a nota se comporta</div>
              </div>
              <Badge className={cn("h-6", segmentTone(segment))}>{segmentLabel(segment)}</Badge>
            </div>

            <div className="mt-4 grid grid-cols-11 items-end gap-1">
              {distribution.map((count, s) => {
                const pct = stats.total ? Math.round((count / stats.total) * 100) : 0;
                const tone = s >= 9 ? "bg-emerald-500/70" : s >= 7 ? "bg-slate-500/55" : "bg-rose-500/65";
                return (
                  <div key={s} className="flex flex-col items-center gap-2">
                    <div className="h-16 w-full rounded-full bg-black/[0.06] dark:bg-white/[0.08] overflow-hidden">
                      <div className={cn("w-full rounded-full", tone)} style={{ height: `${Math.max(6, pct)}%` }} />
                    </div>
                    <div className="text-[11px] font-medium text-muted-foreground tabular-nums">{s}</div>
                  </div>
                );
              })}
            </div>
          </div>

          <div className="card-premium rounded-[18px] p-5 lg:col-span-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div>
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Respostas</div>
                <div className="mt-2 text-base font-semibold tracking-tight text-foreground">Lista com contexto e ação</div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                {(["all", "promoter", "neutral", "detractor"] as Segment[]).map((s) => (
                  <button
                    key={s}
                    type="button"
                    onClick={() => setSegment(s)}
                    className={cn(
                      "h-8 rounded-full border border-black/[0.06] dark:border-white/[0.08] px-3 text-xs font-medium transition-colors",
                      segment === s
                        ? "bg-primary/10 text-primary"
                        : "bg-white/60 dark:bg-white/[0.03] text-muted-foreground hover:text-foreground"
                    )}
                  >
                    {segmentLabel(s)}
                  </button>
                ))}
              </div>
            </div>

            <div className="mt-4 space-y-2">
              {filtered
                .slice()
                .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
                .map((r) => (
                  <div
                    key={r.id}
                    className="rounded-[16px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4 transition-all duration-200 ease-out hover:-translate-y-px"
                  >
                    <div className="flex flex-wrap items-start justify-between gap-3">
                      <div className="min-w-0">
                        <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                          {r.code ?? r.customerId} · {toPtBrDate(r.createdAt)} · {r.channel}
                        </div>
                        <div className="mt-2 flex flex-wrap items-center gap-2">
                          <div className="text-sm font-semibold text-foreground truncate">{r.name}</div>
                          <Badge className={cn("h-6", segmentTone(r.segment))}>{segmentLabel(r.segment)}</Badge>
                        </div>
                        <div className="mt-2 text-sm text-muted-foreground/85">{r.comment}</div>
                      </div>

                      <div className="flex items-center gap-2">
                        <div
                          className={cn(
                            "grid place-items-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] px-3 py-2",
                            r.segment === "promoter"
                              ? "shadow-[0_0_0_1px_rgba(16,185,129,0.12)]"
                              : r.segment === "detractor"
                                ? "shadow-[0_0_0_1px_rgba(244,63,94,0.12)]"
                                : ""
                          )}
                        >
                          <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">Nota</div>
                          <div className="mt-1 text-lg font-semibold tabular-nums text-foreground">{r.score}</div>
                        </div>
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => setFollowUp((s) => ({ ...s, [r.id]: !s[r.id] }))}
                        >
                          <MessageCircle className="h-4 w-4" />
                          {followUp[r.id] ? "Follow-up criado" : "Criar follow-up"}
                        </Button>
                        <Button size="sm" variant="outline">
                          {r.segment === "detractor" ? <ThumbsDown className="h-4 w-4" /> : <ThumbsUp className="h-4 w-4" />}
                          Ações
                        </Button>
                      </div>
                    </div>
                  </div>
                ))}
            </div>
          </div>
        </section>
      </div>
    </RegistryPageLayout>
  );
}
