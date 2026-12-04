import Link from "next/link";

import { pricingPlans, planFeatureGroups } from "@/features/plans/pricingPlans";
import { PlanCard } from "@/features/plans/components/PlanCard";
import { PlanComparison } from "@/features/plans/components/PlanComparison";
import { PlanCTA } from "@/features/plans/components/PlanCTA";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Sparkles, CheckCircle2 } from "lucide-react";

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
            Catálogo Comercial Oficial HB Vision X
          </Badge>

          <div className="space-y-3">
            <h1 className="text-balance text-4xl font-extrabold tracking-tight leading-[1.02] text-zinc-50 md:text-7xl">
              Escolha o plano ideal para{" "}
              <span className="bg-gradient-to-r from-[#ffb347] via-[#ff7a00] to-[#ffd29a] bg-clip-text text-transparent">
                sua ótica
              </span>
            </h1>
            <p className="text-pretty text-sm text-zinc-300/70 md:text-base md:leading-relaxed">
              O HB Vision X opera com dois planos comerciais oficiais:{" "}
              <span className="font-semibold text-zinc-50/90">Basic</span> (R$ 299,00/loja/mês) para operação essencial completa e{" "}
              <span className="font-semibold text-zinc-50/90">Pro</span> (R$ 499,00/loja/mês) com DRE Gerencial, CRM com IA e gestão de metas.
            </p>
          </div>

          <div className="text-sm text-zinc-200/80">
            Basic: operação completa do dia a dia. Pro: inteligência analítica e escala comercial.
          </div>
        </div>
      </section>

      <section className="space-y-16 animate-in fade-in slide-in-from-bottom-2 duration-700 delay-100">
        <div className="mx-auto max-w-3xl space-y-2 text-center">
          <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Planos Disponíveis</h2>
          <p className="text-sm text-zinc-300/70 md:text-base">
            Valores transparentes por filial com suporte especializado e infraestrutura de ponta.
          </p>
        </div>

        <div className="grid gap-8 pt-8 max-w-4xl mx-auto md:grid-cols-2">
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
                Transparência Comercial Enterprise
              </div>
              <p className="text-sm text-zinc-300/70">
                Cada loja/filial ativa tem seu plano definido de forma independente. Redes com múltiplas unidades recebem
                desconto progressivo aplicado automaticamente nas faturas mensais consolidadas.
              </p>
            </div>

            <div className="grid gap-2 rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-4 text-xs text-zinc-300/70 md:w-[320px]">
              <div className="font-semibold text-zinc-200">Preços Oficiais por Loja</div>
              <div className="flex justify-between"><span>Basic:</span><span className="font-bold text-sky-400">R$ 299,00/mês</span></div>
              <div className="flex justify-between"><span>Pro:</span><span className="font-bold text-[#ffb347]">R$ 499,00/mês</span></div>
            </div>
          </div>
        </div>
      </section>

      <section id="comparativo" className="scroll-mt-24 animate-in fade-in slide-in-from-bottom-2 duration-700 delay-200">
        <PlanComparison plans={pricingPlans} groups={planFeatureGroups} />
      </section>

      <section className="animate-in fade-in slide-in-from-bottom-2 duration-700 delay-300">
        <div className="space-y-6">
          <div className="mx-auto max-w-3xl space-y-2 text-center">
            <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Qual plano é o ideal para sua ótica?</h2>
            <p className="text-sm text-zinc-300/70 md:text-base">
              Decida com base na maturidade da gestão e nos objetivos comerciais da sua empresa.
            </p>
          </div>

          <div className="grid gap-6 max-w-4xl mx-auto md:grid-cols-2">
            <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.75)] p-6 text-zinc-50 shadow-[0_18px_50px_rgba(0,0,0,0.40)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_22px_60px_rgba(0,0,0,0.50)]">
              <div className="flex items-center justify-between gap-3">
                <div className="text-base font-bold text-sky-400">Plano Basic</div>
                <div className="text-xs font-semibold text-zinc-400">R$ 299,00/mês</div>
              </div>
              <div className="mt-2 text-sm font-medium text-zinc-200/90">Para quem quer controle, organização e rapidez operacional.</div>
              <div className="mt-3 text-sm text-zinc-300/70 leading-relaxed">
                Ideal para óticas que necessitam de PDV ágil, controle de OS de laboratório, prescrições de clientes, fluxo de caixa e gestão de estoque completa.
              </div>
            </div>

            <div className="rounded-2xl border border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.06)] p-6 text-zinc-50 shadow-[0_0_30px_rgba(255,140,0,0.12),0_22px_60px_rgba(0,0,0,0.45)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_0_40px_rgba(255,140,0,0.18),0_26px_70px_rgba(0,0,0,0.55)]">
              <div className="flex items-center justify-between gap-3">
                <div className="text-base font-bold text-[#ffb347]">Plano Pro</div>
                <Badge className="border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.12)] text-[#ffb347] hover:bg-[rgba(255,140,0,0.12)]" variant="outline">
                  Recomendado
                </Badge>
              </div>
              <div className="mt-2 text-sm font-medium text-zinc-200/90">Para quem busca crescimento, análise de rentabilidade e gestão de metas.</div>
              <div className="mt-3 text-sm text-zinc-300/70 leading-relaxed">
                Além de todas as funcionalidades operacionais, entrega DRE Gerencial detalhado, CRM preditivo com IA para recompra de lentes e gestão de comissionamento de equipe.
              </div>
            </div>
          </div>
        </div>
      </section>

      <section className="animate-in fade-in slide-in-from-bottom-2 duration-700 delay-300">
        <PlanCTA />
      </section>
      </div>
    </div>
  );
}
