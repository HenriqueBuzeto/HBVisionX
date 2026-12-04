import Link from "next/link";
import { pricingPlans, planFeatureGroups, planQuickMatrix, planFaq } from "@/features/plans/pricingPlans";
import { PlanCard } from "@/features/plans/components/PlanCard";
import { PlanComparison } from "@/features/plans/components/PlanComparison";
import { PlanCTA } from "@/features/plans/components/PlanCTA";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Sparkles, CheckCircle2, ArrowLeft, ShieldCheck, Zap, HelpCircle } from "lucide-react";

export const metadata = {
  title: "Planos e Diferenciais | HB Vision X",
  description: "Conheça os planos Basic e Pro do HB Vision X. Descubra os diferenciais, recursos e escolha a solução ideal para sua ótica."
};

export default function PlanosPublicPage() {
  return (
    <div className="relative min-h-screen overflow-hidden bg-slate-950 px-6 pb-16 pt-6 text-zinc-50 md:px-12 md:pb-24">
      {/* Background gradients */}
      <div
        className="pointer-events-none absolute inset-0"
        style={{ background: "radial-gradient(circle at top, #0f172a 0%, #020617 100%)" }}
        aria-hidden
      />
      <div
        className="pointer-events-none absolute inset-0 opacity-25"
        style={{
          backgroundImage:
            "linear-gradient(to right, rgba(255,255,255,0.06) 1px, transparent 1px), linear-gradient(to bottom, rgba(255,255,255,0.06) 1px, transparent 1px)",
          backgroundSize: "72px 72px"
        }}
        aria-hidden
      />

      <div className="relative z-10 mx-auto w-full max-w-6xl space-y-12">
        {/* Top Navigation */}
        <div className="flex items-center justify-between border-b border-white/10 pb-6">
          <Link href="/login" className="flex items-center gap-2 font-bold tracking-tight text-lg text-white">
            <span className="grid size-8 place-items-center rounded-xl bg-gradient-to-tr from-orange-500 to-amber-500 text-slate-950 font-black text-sm">
              HB
            </span>
            <span>HBVisionX</span>
          </Link>

          <div className="flex items-center gap-3">
            <Button
              asChild
              variant="outline"
              className="border-white/15 bg-white/5 text-zinc-50 hover:bg-white/10"
            >
              <Link href="/login" className="flex items-center gap-1.5">
                <ArrowLeft className="h-4 w-4" />
                <span>Voltar ao Cadastro</span>
              </Link>
            </Button>
            <Button
              asChild
              className="bg-gradient-to-r from-orange-500 to-amber-500 text-slate-950 font-semibold hover:from-orange-400 hover:to-amber-400"
            >
              <Link href="/login">Criar Conta</Link>
            </Button>
          </div>
        </div>

        {/* Hero Section */}
        <section className="relative pt-6 pb-6 text-center animate-in fade-in slide-in-from-bottom-2 duration-700">
          <div
            className="pointer-events-none absolute -top-20 left-1/2 h-80 w-80 -translate-x-1/2 rounded-full blur-3xl opacity-30"
            style={{ background: "radial-gradient(circle, rgba(255,140,0,0.4) 0%, transparent 60%)" }}
            aria-hidden
          />

          <Badge
            variant="outline"
            className="border-white/10 bg-[rgba(2,6,23,0.4)] text-orange-400 backdrop-blur-md mb-4 px-3 py-1 font-semibold"
          >
            Catálogo Comercial & Diferenciais HB Vision X
          </Badge>

          <h1 className="text-balance text-4xl font-extrabold tracking-tight leading-[1.08] text-white md:text-6xl max-w-3xl mx-auto">
            Escolha o plano ideal para a sua{" "}
            <span className="bg-gradient-to-r from-[#ffb347] via-[#ff7a00] to-[#ffd29a] bg-clip-text text-transparent">
              ótica crescer
            </span>
          </h1>

          <p className="mt-4 text-pretty text-sm text-zinc-300/80 md:text-base max-w-2xl mx-auto leading-relaxed">
            Do operacional ágil de balcão à inteligência de negócios com DRE e CRM com IA.
            Preços transparentes por loja com suporte especializado e sem fidelidade.
          </p>

          <div className="mt-6 inline-flex flex-wrap items-center justify-center gap-4 text-xs font-medium text-zinc-400">
            <span className="flex items-center gap-1.5">
              <CheckCircle2 className="h-4 w-4 text-emerald-400" /> Ativação Imediata
            </span>
            <span className="flex items-center gap-1.5">
              <ShieldCheck className="h-4 w-4 text-emerald-400" /> Sem Fidelidade ou Multas
            </span>
            <span className="flex items-center gap-1.5">
              <Zap className="h-4 w-4 text-emerald-400" /> Desconto Progressivo para Redes
            </span>
          </div>
        </section>

        {/* Plan Cards Grid */}
        <section className="space-y-6 pt-4">
          <div className="grid gap-8 max-w-4xl mx-auto md:grid-cols-2">
            {pricingPlans.map((plan) => (
              <PlanCard key={plan.id} plan={plan} highlighted={plan.id === "pro"} />
            ))}
          </div>

          <div className="rounded-3xl border border-white/10 bg-slate-900/60 p-6 md:p-8 backdrop-blur-md shadow-xl max-w-4xl mx-auto">
            <div className="flex flex-col md:flex-row md:items-center justify-between gap-6">
              <div className="space-y-1">
                <h3 className="text-base font-bold text-white flex items-center gap-2">
                  <Sparkles className="h-5 w-5 text-orange-400" /> Transparência e Precificação Oficial
                </h3>
                <p className="text-xs text-zinc-400 max-w-xl leading-relaxed">
                  Todos os planos são contratados por filial/loja ao mês. Redes com filiais adicionais contam com desconto automático progressivo no faturamento consolidado.
                </p>
              </div>

              <div className="grid grid-cols-2 gap-3 min-w-[260px] bg-slate-950/80 p-3.5 rounded-2xl border border-white/10">
                <div>
                  <div className="text-[10px] text-zinc-400 uppercase font-semibold">Basic</div>
                  <div className="text-sm font-extrabold text-sky-400">R$ 299,00<span className="text-[10px] font-normal text-zinc-500">/mês</span></div>
                </div>
                <div>
                  <div className="text-[10px] text-zinc-400 uppercase font-semibold">Pro</div>
                  <div className="text-sm font-extrabold text-orange-400">R$ 499,00<span className="text-[10px] font-normal text-zinc-500">/mês</span></div>
                </div>
              </div>
            </div>
          </div>
        </section>

        {/* Detailed Comparison Table */}
        <section className="pt-8">
          <div className="mb-8 text-center space-y-2">
            <h2 className="text-2xl md:text-3xl font-bold tracking-tight text-white">
              Comparativo Completo de Recursos
            </h2>
            <p className="text-sm text-zinc-400">
              Veja lado a lado as funcionalidades e inteligências de cada plano.
            </p>
          </div>
          <PlanComparison plans={pricingPlans} groups={planFeatureGroups} />
        </section>

        {/* FAQ Section */}
        <section className="pt-8 max-w-4xl mx-auto space-y-6">
          <div className="text-center space-y-2">
            <h2 className="text-2xl md:text-3xl font-bold tracking-tight text-white flex items-center justify-center gap-2">
              <HelpCircle className="h-6 w-6 text-orange-400" /> Perguntas Frequentes
            </h2>
            <p className="text-sm text-zinc-400">
              Tudo o que você precisa saber sobre a contratação e ativação dos planos.
            </p>
          </div>

          <div className="grid gap-4">
            {planFaq.map((faq) => (
              <div key={faq.id} className="rounded-2xl border border-white/10 bg-slate-900/50 p-5 backdrop-blur-sm">
                <h3 className="text-sm font-bold text-white mb-1.5">{faq.question}</h3>
                <p className="text-xs text-zinc-300/80 leading-relaxed">{faq.answer}</p>
              </div>
            ))}
          </div>
        </section>

        {/* Bottom CTA */}
        <section className="pt-8">
          <PlanCTA />
        </section>
      </div>
    </div>
  );
}
