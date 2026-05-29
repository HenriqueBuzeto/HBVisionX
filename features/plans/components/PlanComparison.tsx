"use client";

import * as React from "react";

import type { Plan, PlanFeatureGroup, PlanId } from "@/features/plans/types";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";
import { planQuickMatrix } from "@/features/plans/pricingPlans";
import {
  Activity,
  BarChart3,
  Bot,
  Cpu,
  Headset,
  Shield,
  type LucideIcon
} from "lucide-react";

const planOrder: PlanId[] = ["start", "pro", "plus"];

function findPlan(plans: Plan[], planId: PlanId) {
  const found = plans.find((p) => p.id === planId);
  if (!found) throw new Error(`Plan not found: ${planId}`);
  return found;
}

const groupIcons: Record<string, LucideIcon> = {
  "daily-ops": Activity,
  dashboards: BarChart3,
  automation: Bot,
  crm: Cpu,
  team: Shield,
  "scale-support": Headset
};

export function PlanComparison({ plans, groups }: { plans: Plan[]; groups: PlanFeatureGroup[] }) {
  const groupAnchors = React.useMemo(() => groups.map((g) => `grupo-${g.id}`), [groups]);
  const [activeAnchor, setActiveAnchor] = React.useState<string>(groupAnchors[0] ?? "");

  React.useEffect(() => {
    if (!groupAnchors.length) return;

    const els = groupAnchors
      .map((id) => document.getElementById(id))
      .filter((el): el is HTMLElement => Boolean(el));

    if (!els.length) return;

    const observer = new IntersectionObserver(
      (entries) => {
        const visible = entries
          .filter((e) => e.isIntersecting)
          .sort((a, b) => (b.intersectionRatio ?? 0) - (a.intersectionRatio ?? 0));

        const top = visible[0];
        if (!top?.target) return;
        setActiveAnchor((top.target as HTMLElement).id);
      },
      {
        root: null,
        threshold: [0.22, 0.3, 0.4, 0.55],
        rootMargin: "-20% 0px -65% 0px"
      }
    );

    els.forEach((el) => observer.observe(el));
    return () => observer.disconnect();
  }, [groupAnchors]);

  return (
    <div className="space-y-6">
      <div className="mx-auto max-w-3xl space-y-2 text-center">
        <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Comparativo com lógica de produto</h2>
        <p className="text-sm text-zinc-300/70 md:text-base">
          Todos os planos incluem a plataforma completa. Aqui você enxerga o que muda na prática: profundidade,
          automações, governança, escala e suporte.
        </p>
      </div>

      <div className="mx-auto flex w-full max-w-6xl flex-wrap justify-center gap-2">
        {groups.map((g) => (
          <a
            key={g.id}
            href={`#grupo-${g.id}`}
            className={cn(
              "rounded-full border border-white/10 bg-white/5 px-3 py-1 text-xs font-medium text-zinc-200 transition-all hover:bg-white/10 hover:border-white/15",
              activeAnchor === `grupo-${g.id}` &&
                "border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.12)] text-[#ffb347] shadow-[0_0_0_1px_rgba(255,140,0,0.18)]"
            )}
          >
            {g.title}
          </a>
        ))}
      </div>

      <div className="grid gap-4">
        {groups.map((g) => {
          const Icon = groupIcons[g.id];

          return (
            <Card
              key={g.id}
              id={`grupo-${g.id}`}
              aria-label={g.title}
              className="scroll-mt-28 border border-white/10 bg-[rgba(15,23,42,0.75)] text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md"
            >
              <CardHeader className="gap-1">
                <CardTitle className="flex items-center gap-2 text-base font-semibold text-zinc-50">
                  {Icon ? <Icon className="h-4 w-4 text-primary" /> : null}
                  {g.title}
                </CardTitle>
                <div className="text-sm text-zinc-300/70">{g.subtitle}</div>
              </CardHeader>
              <CardContent>
                <div className="grid gap-3 md:grid-cols-3">
                  {planOrder.map((planId) => {
                    const plan = findPlan(plans, planId);
                    const tier = g.tiers.find((t) => t.planId === planId);
                    if (!tier) return null;

                    return (
                      <div
                        key={planId}
                        className={cn(
                          "rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-5 transition-all duration-200",
                          "hover:-translate-y-0.5 hover:shadow-[0_18px_44px_rgba(0,0,0,0.45)]",
                          planId === "pro" &&
                            "border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.06)] shadow-[0_0_30px_rgba(255,140,0,0.12)]",
                          planId === "plus" && "border-white/15 bg-gradient-to-b from-[rgba(26,31,46,0.65)] to-[rgba(10,12,20,0.75)]"
                        )}
                      >
                        <div className="flex items-center justify-between">
                          <div className="text-sm font-semibold text-zinc-50">{plan.name}</div>
                          <div className="text-xs text-zinc-300/70">{plan.priceLabel}/mês</div>
                        </div>
                        <div className="mt-3 text-sm font-medium text-zinc-100/90">{tier.label}</div>
                        <div className="mt-1 text-sm text-zinc-300/70">{tier.detail}</div>
                      </div>
                    );
                  })}
                </div>
              </CardContent>
            </Card>
          );
        })}
      </div>

      <Card className="border border-white/10 bg-[rgba(15,23,42,0.75)] text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md">
        <CardHeader className="gap-1">
          <CardTitle className="text-base font-semibold text-zinc-50">Diferenciais rápidos</CardTitle>
          <div className="text-sm text-zinc-300/70">
            Uma leitura objetiva do que muda por nível de inteligência — sem limitar o sistema por módulo.
          </div>
        </CardHeader>
        <CardContent>
          <div className="grid gap-2">
            <div className="grid grid-cols-[minmax(0,1fr)_88px_88px_88px] gap-2 text-xs font-semibold uppercase tracking-wide text-zinc-300/70">
              <div>Recurso</div>
              <div className="text-center">Start</div>
              <div className="text-center">Pro</div>
              <div className="text-center">Plus</div>
            </div>

            <div className="h-px w-full bg-white/10" />

            {planQuickMatrix.map((row) => (
              <div
                key={row.id}
                className="grid grid-cols-[minmax(0,1fr)_88px_88px_88px] items-center gap-2 rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-4"
              >
                <div className="text-sm font-medium text-zinc-100/90">{row.label}</div>

                {(["start", "pro", "plus"] as const).map((planId) => {
                  const value = row.values.find((v) => v.planId === planId);
                  const included = value?.included ?? false;
                  const note = value?.note;

                  return (
                    <div key={planId} className="text-center">
                      <div
                        className={cn(
                          "mx-auto grid size-7 place-items-center rounded-lg ring-1",
                          included
                            ? planId === "plus"
                              ? "bg-[rgba(255,140,0,0.18)] text-[#ffb347] ring-[rgba(255,140,0,0.25)]"
                              : planId === "pro"
                                ? "bg-[rgba(255,140,0,0.14)] text-[#ffb347] ring-[rgba(255,140,0,0.22)]"
                                : "bg-emerald-500/15 text-emerald-400 ring-emerald-500/20"
                            : "bg-white/5 text-zinc-400/70 ring-white/10"
                        )}
                        aria-label={included ? "Incluído" : "Não incluído"}
                      >
                        {included ? "✓" : "—"}
                      </div>
                      {note ? <div className="mt-1 text-[11px] text-zinc-300/70">{note}</div> : null}
                    </div>
                  );
                })}
              </div>
            ))}
          </div>

          <div className="mt-4 text-xs text-zinc-300/70">
            Observação: o sistema é completo em todos os planos. O que muda é a profundidade: automações, inteligência,
            governança e suporte.
          </div>
        </CardContent>
      </Card>

      <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.65)] p-8 text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md">
        <div className="text-sm font-semibold text-zinc-50">Leitura rápida</div>
        <div className="mt-2 grid gap-3 md:grid-cols-3">
          <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-5">
            <div className="text-sm font-semibold text-zinc-50">Start</div>
            <div className="mt-2 text-sm text-zinc-300/70">
              Controle e organização com o sistema completo — menos automações e visão mais essencial.
            </div>
          </div>
          <div className="rounded-2xl border border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.06)] p-5 shadow-[0_0_30px_rgba(255,140,0,0.12)]">
            <div className="text-sm font-semibold text-zinc-50">Pro</div>
            <div className="mt-2 text-sm text-zinc-300/70">
              Produtividade, automações e visão gerencial — o ponto ideal para crescer com controle.
            </div>
          </div>
          <div className="rounded-2xl border border-white/15 bg-gradient-to-b from-[rgba(26,31,46,0.65)] to-[rgba(10,12,20,0.75)] p-5">
            <div className="text-sm font-semibold text-zinc-50">Plus</div>
            <div className="mt-2 text-sm text-zinc-300/70">
              Governança, multiunidade e leitura executiva — para máxima performance e escala.
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
