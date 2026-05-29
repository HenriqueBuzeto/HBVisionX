import Link from "next/link";

import { pricingPlans, planFeatureGroups } from "@/features/plans/pricingPlans";
import { PlanCard } from "@/features/plans/components/PlanCard";
import { PlanComparison } from "@/features/plans/components/PlanComparison";
import { PlanCTA } from "@/features/plans/components/PlanCTA";
import { PlusScaleHighlight } from "@/features/plans/components/PlusScaleHighlight";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Sparkles } from "lucide-react";

export default function UpgradePlanoPage() {
  return (
    <div className="relative overflow-hidden px-6 pb-10 pt-3 md:px-10 md:pb-16 md:pt-0">
      <div
        className="pointer-events-none absolute inset-0"
        style={{ background: "radial-gradient(circle at top, #0f172a, #020617)" }}
        aria-hidden
      />
      <div
        className="pointer-events-none absolute inset-0 opacity-30"
        style={{
          backgroundImage:
            "linear-gradient(to right, rgba(255,255,255,0.06) 1px, transparent 1px), linear-gradient(to bottom, rgba(255,255,255,0.06) 1px, transparent 1px)",
          backgroundSize: "72px 72px"
        }}
        aria-hidden
      />

      <div className="relative z-10 mx-auto w-full max-w-6xl space-y-8">
        <div className="fixed left-6 top-6 z-20 md:left-10 md:top-8">
          <Button
            asChild
            variant="outline"
            className="border-white/15 bg-white/5 text-zinc-50 hover:bg-white/10"
          >
            <Link href="/dashboard">Voltar ao Dashboard</Link>
          </Button>
        </div>

      <section className="relative pt-8 pb-10 animate-in fade-in slide-in-from-bottom-2 duration-700 md:pt-8 md:pb-14">
        <div
          className="pointer-events-none absolute -top-24 left-1/2 h-80 w-80 -translate-x-1/2 rounded-full blur-3xl"
          style={{ background: "radial-gradient(circle, rgba(255,140,0,0.18) 0%, transparent 60%)" }}
          aria-hidden
        />

        <div className="mx-auto flex max-w-4xl flex-col items-center gap-4 text-center">
          <Badge
            variant="outline"
            className="border-white/10 bg-[rgba(2,6,23,0.35)] text-zinc-300/80 backdrop-blur-md"
          >
            Planos flexíveis • Sem limitações artificiais
          </Badge>

          <div className="space-y-3">
            <h1 className="text-balance text-4xl font-extrabold tracking-tight leading-[1.02] text-zinc-50 md:text-7xl">
              Escolha o nível ideal de{" "}
              <span className="bg-gradient-to-r from-[#ffb347] via-[#ff7a00] to-[#ffd29a] bg-clip-text text-transparent">
                gestão
              </span>{" "}
              para sua ótica
            </h1>
            <p className="text-pretty text-sm text-zinc-300/70 md:text-base md:leading-relaxed">
              Todos os planos incluem o sistema completo. O que muda é o nível de{" "}
              <span className="font-semibold text-zinc-50/90">inteligência</span>,{" "}
              <span className="font-semibold text-zinc-50/90">automação</span> e{" "}
              <span className="font-semibold text-zinc-50/90">controle</span> da sua operação.
            </p>
          </div>

          <div className="text-sm text-zinc-200/80">
            Start: operação organizada. Pro: gestão inteligente. Plus: inteligência + escala + decisão.
          </div>
        </div>
      </section>

      <section className="space-y-16 animate-in fade-in slide-in-from-bottom-2 duration-700 delay-100">
        <div className="mx-auto max-w-3xl space-y-2 text-center">
          <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Planos</h2>
          <p className="text-sm text-zinc-300/70 md:text-base">
            O Start já resolve de verdade. O Pro é o ponto ideal para a maioria. O Plus entrega governança e escala.
          </p>
        </div>

        <div className="grid gap-8 pt-8 lg:grid-cols-3">
          {pricingPlans.map((plan) => (
            <PlanCard key={plan.id} plan={plan} highlighted={plan.id === "pro"} />
          ))}
        </div>

        <div className="rounded-2xl border border-white/10 bg-slate-950/35 p-8 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md mb-4">
          <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
            <div className="space-y-2">
              <div className="flex items-center gap-2 text-sm font-semibold text-zinc-50">
                <span className="grid size-8 place-items-center rounded-xl border border-white/10 bg-white/5">
                  <Sparkles className="h-4 w-4 text-[#ffb347]" />
                </span>
                Transparência de produto
              </div>
              <p className="text-sm text-zinc-300/70">
                A diferença entre planos não é “ter ou não ter módulo”. É a profundidade de uso: automações, governança, escala e um
                nível de suporte alinhado à sua operação.
              </p>
            </div>

            <div className="grid gap-2 rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-4 text-xs text-zinc-300/70 md:w-[320px]">
              <div className="font-semibold text-zinc-200">Como decidir mais rápido</div>
              <div>Start: rotina profissional.</div>
              <div>Pro: produtividade + automação.</div>
              <div>Plus: governança + escala.</div>
            </div>
          </div>
        </div>
      </section>

      <section className="animate-in fade-in slide-in-from-bottom-2 duration-700 delay-150">
        <PlusScaleHighlight />
      </section>

      <section id="comparativo" className="scroll-mt-24 animate-in fade-in slide-in-from-bottom-2 duration-700 delay-200">
        <PlanComparison plans={pricingPlans} groups={planFeatureGroups} />
      </section>

      <section className="animate-in fade-in slide-in-from-bottom-2 duration-700 delay-300">
        <div className="space-y-6">
          <div className="mx-auto max-w-3xl space-y-2 text-center">
            <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Qual plano é ideal para você?</h2>
            <p className="text-sm text-zinc-300/70 md:text-base">
              Uma orientação direta para decidir com segurança — sem confusão e sem limitações artificiais.
            </p>
          </div>

          <div className="grid gap-6 md:grid-cols-3">
            <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.75)] p-6 text-zinc-50 shadow-[0_18px_50px_rgba(0,0,0,0.40)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_22px_60px_rgba(0,0,0,0.50)]">
              <div className="flex items-center justify-between gap-3">
                <div className="text-sm font-semibold">Start</div>
              </div>
              <div className="mt-2 text-sm font-medium text-zinc-200/90">Para quem está estruturando a operação.</div>
              <div className="mt-3 text-sm text-zinc-300/70 leading-relaxed">
                Quando você quer organização, controle e uma rotina profissional — com o sistema completo.
              </div>
            </div>

            <div className="rounded-2xl border border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.06)] p-6 text-zinc-50 shadow-[0_0_30px_rgba(255,140,0,0.12),0_22px_60px_rgba(0,0,0,0.45)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_0_40px_rgba(255,140,0,0.18),0_26px_70px_rgba(0,0,0,0.55)]">
              <div className="flex items-center justify-between gap-3">
                <div className="text-sm font-semibold">Pro</div>
                <Badge className="border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.12)] text-[#ffb347] hover:bg-[rgba(255,140,0,0.12)]" variant="outline">
                  Mais escolhido
                </Badge>
              </div>
              <div className="mt-2 text-sm font-medium text-zinc-200/90">Para quem quer crescer com controle.</div>
              <div className="mt-3 text-sm text-zinc-300/70 leading-relaxed">
                Quando você precisa de produtividade, automações e visão gerencial para vender mais com eficiência.
              </div>
            </div>

            <div className="rounded-2xl border border-white/15 bg-gradient-to-b from-[#1a1f2e] to-[#0a0c14] p-6 text-zinc-50 shadow-[0_18px_50px_rgba(0,0,0,0.50)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_22px_60px_rgba(0,0,0,0.60)]">
              <div className="flex items-center justify-between gap-3">
                <div className="text-sm font-semibold">Plus</div>
                <Badge variant="outline" className="border-white/15 bg-white/5 text-zinc-200">
                  Premium
                </Badge>
              </div>
              <div className="mt-2 text-sm font-medium text-zinc-200">Para quem quer máxima performance e escala.</div>
              <div className="mt-3 text-sm text-zinc-300 leading-relaxed">
                Quando governança, multiunidade e suporte premium fazem diferença no resultado.
              </div>
            </div>
          </div>
        </div>
      </section>

      <section className="animate-in fade-in slide-in-from-bottom-2 duration-700 delay-700">
        <PlanCTA />
      </section>
      </div>
    </div>
  );
}
