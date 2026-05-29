"use client";

import { useMemo, useState } from "react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

import { mockCrmTasks } from "@/features/crm/mocks";

import { CheckCircle2, Clock, MessageCircle, Sparkles } from "lucide-react";

type StageId = "sale" | "d15" | "d30" | "m6" | "y1";

type UiTask = {
  id: string;
  customerId: string;
  title: string;
  dueDate: string;
  status: "open" | "done";
  priority: "low" | "medium" | "high";
  sourceRuleId?: string;
};

function stageForTaskTitle(title: string): StageId {
  const t = title.toLowerCase();
  if (t.includes("15")) return "d15";
  if (t.includes("30")) return "d30";
  if (t.includes("6")) return "m6";
  if (t.includes("1") && (t.includes("ano") || t.includes("a"))) return "y1";
  return "d15";
}

function stageMeta(id: StageId) {
  if (id === "sale") return { label: "Venda realizada", tone: "bg-slate-500/12 text-slate-700 dark:text-slate-300" };
  if (id === "d15") return { label: "15 dias", tone: "bg-orange-500/15 text-[#b45309] dark:text-[#fdba74]" };
  if (id === "d30") return { label: "30 dias", tone: "bg-amber-500/15 text-amber-700 dark:text-amber-300" };
  if (id === "m6") return { label: "6 meses", tone: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300" };
  return { label: "1 ano", tone: "bg-sky-500/15 text-sky-700 dark:text-sky-300" };
}

function isOverdue(dueDateIso: string) {
  return new Date(dueDateIso).getTime() < Date.now();
}

function priorityTone(p: UiTask["priority"]) {
  if (p === "high") return "bg-rose-500/12 text-rose-700 dark:text-rose-300";
  if (p === "medium") return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

export default function CrmPosVendaPage() {
  const [doneIds, setDoneIds] = useState<Record<string, boolean>>({});

  const base = useMemo<UiTask[]>(
    () =>
      (mockCrmTasks as any)
        .filter((t: UiTask) => t.title.toLowerCase().includes("pós-venda") || t.title.toLowerCase().includes("pos-venda"))
        .map((t: UiTask) => ({ ...t })),
    []
  );

  const items = useMemo(() => {
    return base.map((t) => ({ ...t, status: doneIds[t.id] ? "done" : t.status }));
  }, [base, doneIds]);

  const stages = useMemo(() => {
    const stageIds: StageId[] = ["sale", "d15", "d30", "m6", "y1"];
    const byStage: Record<StageId, UiTask[]> = {
      sale: [],
      d15: [],
      d30: [],
      m6: [],
      y1: []
    };

    for (const t of items) {
      const s = stageForTaskTitle(t.title);
      byStage[s].push(t);
    }

    for (const s of stageIds) {
      byStage[s] = byStage[s]
        .slice()
        .sort((a, b) => new Date(a.dueDate).getTime() - new Date(b.dueDate).getTime());
    }

    return { stageIds, byStage };
  }, [items]);

  const kpis = useMemo<KpiItem[]>(() => {
    const total = items.length;
    const pending = items.filter((t) => t.status !== "done" && !isOverdue(t.dueDate)).length;
    const overdue = items.filter((t) => t.status !== "done" && isOverdue(t.dueDate)).length;
    const done = items.filter((t) => t.status === "done").length;
    return [
      {
        id: "crm-pos-total",
        label: "Etapas",
        value: String(total),
        delta: total ? "+0%" : "0%",
        trend: "neutral",
        comparisonLabel: "Fluxo",
        comparisonValue: "15d / 30d / 6m / 1a",
        sparkline: [3, 4, 4, 5, 6, 6, 7].map((v) => v + (total % 2))
      },
      {
        id: "crm-pos-pending",
        label: "Pendentes",
        value: String(pending),
        delta: pending ? "+" + Math.min(3, pending) : "0",
        trend: pending ? "up" : "neutral",
        tone: pending ? "warning" : "success",
        comparisonLabel: "Hoje",
        comparisonValue: String(Math.max(0, Math.round(pending * 0.3))),
        sparkline: [2, 3, 3, 4, 4, 5, 5].map((v) => v + (pending % 2))
      },
      {
        id: "crm-pos-overdue",
        label: "Atrasados",
        value: String(overdue),
        delta: overdue ? "+" + Math.min(2, overdue) : "0",
        trend: overdue ? "up" : "neutral",
        tone: overdue ? "danger" : "success",
        comparisonLabel: "SLA",
        comparisonValue: overdue ? "88%" : "98%",
        sparkline: overdue ? [98, 96, 94, 92, 90, 89, 88] : [94, 95, 96, 97, 98, 98, 98]
      },
      {
        id: "crm-pos-done",
        label: "Concluídos",
        value: String(done),
        delta: done ? "+" + Math.min(5, done) : "0",
        trend: done ? "up" : "neutral",
        tone: done ? "success" : undefined,
        comparisonLabel: "Semana",
        comparisonValue: String(Math.max(0, Math.round(done * 0.6))),
        sparkline: [1, 2, 2, 3, 3, 4, 4].map((v) => v + (done % 2))
      },
      {
        id: "crm-pos-auto",
        label: "Automação",
        value: "Mock",
        delta: "→",
        trend: "neutral",
        comparisonLabel: "Modelo",
        comparisonValue: "Pós-venda inteligente",
        sparkline: [1, 1, 1, 1, 1, 1, 1]
      }
    ];
  }, [items]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Pós-venda"
          subtitle="Fluxo visual com etapas claras, status e ações rápidas para aumentar retenção."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Pós-venda" }
          ]}
          actions={
            <Button variant="outline">
              <Sparkles className="h-4 w-4" />
              Ajustar fluxo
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

        <section className="-mx-1 overflow-x-auto px-1 pb-2">
          <div className="flex gap-3 min-w-full">
            {stages.stageIds.map((stageId) => {
              const meta = stageMeta(stageId);
              const list = stages.byStage[stageId];

              return (
                <div key={stageId} className="w-[320px] shrink-0">
                  <div className="mb-3 flex items-center justify-between gap-2">
                    <Badge className={cn("h-6", meta.tone)}>{meta.label}</Badge>
                    <Badge variant="outline" className="h-6">
                      {list.length}
                    </Badge>
                  </div>
                  <div className="space-y-2">
                    {list.map((t) => {
                      const overdue = t.status !== "done" && isOverdue(t.dueDate);
                      return (
                        <div
                          key={t.id}
                          className={cn(
                            "card-premium rounded-[16px] p-4 transition-all duration-200 ease-out hover:-translate-y-px",
                            overdue && "ring-1 ring-rose-500/15",
                            t.status === "done" && "opacity-80"
                          )}
                        >
                          <div className="flex items-start justify-between gap-3">
                            <div className="min-w-0">
                              <div className="text-sm font-semibold text-foreground truncate">{t.title}</div>
                              <div className="mt-1 text-xs text-muted-foreground">
                                {overdue ? "Vencido" : "Vence"} em {new Date(t.dueDate).toLocaleDateString("pt-BR")} · Cliente {t.customerId}
                              </div>
                            </div>
                            <Badge className={cn("h-6", priorityTone(t.priority))}>{t.priority}</Badge>
                          </div>

                          <div className="mt-3 flex items-center justify-between gap-2">
                            <div className="inline-flex items-center gap-2 text-xs text-muted-foreground min-w-0">
                              <Clock className="h-3.5 w-3.5 shrink-0" />
                              <span className="truncate">{t.sourceRuleId ?? "manual"}</span>
                            </div>
                            <div className="flex items-center gap-2">
                              <Button size="sm" variant="outline">
                                <MessageCircle className="h-4 w-4" />
                                Registrar
                              </Button>
                              <Button
                                size="sm"
                                onClick={() => setDoneIds((s) => ({ ...s, [t.id]: true }))}
                                disabled={t.status === "done"}
                              >
                                <CheckCircle2 className="h-4 w-4" />
                                Feito
                              </Button>
                            </div>
                          </div>
                        </div>
                      );
                    })}

                    {!list.length ? (
                      <div className="rounded-[16px] border border-dashed border-border/60 bg-card/40 p-8 text-center text-sm text-muted-foreground">
                        Sem itens nesta etapa.
                      </div>
                    ) : null}
                  </div>
                </div>
              );
            })}
          </div>
        </section>
      </div>
    </RegistryPageLayout>
  );
}
