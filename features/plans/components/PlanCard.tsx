import Link from "next/link";

import type { Plan } from "@/features/plans/types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";

export function PlanCard({ plan, highlighted }: { plan: Plan; highlighted?: boolean }) {
  const isPro = plan.id === "pro";
  const isPlus = plan.id === "plus";
  const isStart = plan.id === "start";

  const sellingBullets: Record<Plan["id"], string[]> = {
    start: [
      "PDV e gestão diária completa",
      "Relatórios essenciais",
      "Cadastro e estoque organizados",
      "Entrada de nota manual",
      "Operação simples e profissional"
    ],
    pro: [
      "Entrada automática de notas (XML)",
      "Relatórios profissionais",
      "Medições ópticas estruturadas (DNP/altura)",
      "Dashboards mais completos",
      "Mais produtividade e controle"
    ],
    plus: [
      "Sugestão automática de compra",
      "Condicional entre filiais",
      "Multiunidade e governança",
      "Inteligência operacional avançada",
      "Suporte premium"
    ]
  };

  return (
    <Card
      className={cn(
        "relative overflow-hidden border border-white/10 bg-[rgba(15,23,42,0.85)] text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md transition-all duration-200",
        "hover:-translate-y-0.5 hover:shadow-[0_26px_70px_rgba(0,0,0,0.50)]",
        highlighted &&
          "lg:scale-[1.05] border-[rgba(255,140,0,0.40)] shadow-[0_0_40px_rgba(255,140,0,0.20),0_26px_80px_rgba(0,0,0,0.55)]",
        isPlus &&
          "border-[rgba(255,140,0,0.25)] bg-gradient-to-b from-[rgba(255,140,0,0.16)] via-[rgba(15,23,42,0.90)] to-[#050711] shadow-[0_0_34px_rgba(255,140,0,0.10),0_22px_70px_rgba(0,0,0,0.55)]",
        isStart && "shadow-[0_18px_50px_rgba(0,0,0,0.35)]"
      )}
    >
      {highlighted ? (
        <div
          className="pointer-events-none absolute -top-20 -right-20 h-56 w-56 rounded-full opacity-100 blur-3xl"
          style={{ background: "radial-gradient(circle, rgba(255,140,0,0.22) 0%, transparent 60%)" }}
          aria-hidden
        />
      ) : null}

      {isPlus ? (
        <div
          className="pointer-events-none absolute -top-24 -left-24 h-64 w-64 rounded-full opacity-100 blur-3xl"
          style={{ background: "radial-gradient(circle, rgba(255,140,0,0.16) 0%, transparent 62%)" }}
          aria-hidden
        />
      ) : null}

      <CardHeader className="gap-3 pb-6">
        <div className="flex items-center justify-between gap-3">
          <CardTitle className="text-lg font-semibold tracking-tight">{plan.name}</CardTitle>
          {highlighted ? (
            <Badge className="border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.12)] text-[#ffb347] hover:bg-[rgba(255,140,0,0.12)]" variant="outline">
              Mais escolhido
            </Badge>
          ) : plan.badge ? (
            <Badge className="border-white/15 bg-white/5 text-zinc-200 hover:bg-white/5" variant="outline">
              {plan.badge}
            </Badge>
          ) : null}
        </div>
        <div className="flex items-baseline gap-2">
          <span className="text-[36px] font-bold tracking-tight">{plan.priceLabel}</span>
          <span className="text-sm text-zinc-300/70">/ mês</span>
        </div>
        <div className="text-sm font-medium text-zinc-200/90">{plan.slogan}</div>
        <div className="text-sm text-zinc-300/70">{plan.description}</div>
        <div className="text-xs text-zinc-400/70">
          Sem fidelidade
        </div>
      </CardHeader>

      <CardContent className="space-y-7 px-6">
        <div className="rounded-2xl border border-white/10 bg-white/5 p-5">
          <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">Para quem é</div>
          <div className="mt-2 text-sm text-zinc-200/90">{plan.targetProfile}</div>
        </div>

        <div className="space-y-3">
          <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">O que você ganha</div>
          <ul className="space-y-2 text-sm text-zinc-200/90">
            {sellingBullets[plan.id].map((item) => (
              <li key={item} className="flex gap-2">
                <span
                  className={cn(
                    "mt-0.5 size-5 shrink-0 rounded-md ring-1 grid place-items-center text-[11px] font-bold",
                    highlighted
                      ? "bg-[rgba(255,140,0,0.18)] text-[#ffb347] ring-[rgba(255,140,0,0.25)]"
                      : isPlus
                        ? "bg-white/10 text-zinc-50 ring-white/15"
                        : "bg-emerald-500/15 text-emerald-400 ring-emerald-500/20"
                  )}
                  aria-hidden
                >
                  ✓
                </span>
                <span className="font-medium text-zinc-100/90 leading-relaxed">{item}</span>
              </li>
            ))}
          </ul>
        </div>

        <div className="space-y-2">
          <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">Destaques</div>
          <ul className="space-y-2 text-sm text-zinc-300/70">
            {plan.highlights.slice(0, 4).map((item) => (
              <li key={item} className="flex gap-2">
                <span className="mt-1 size-1.5 shrink-0 rounded-full bg-white/25" aria-hidden />
                <span>{item}</span>
              </li>
            ))}
          </ul>
        </div>

        {plan.benefits?.length || plan.limitations?.length ? (
          <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.30)] p-5">
            <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">Detalhes</div>
            <div className="mt-3 grid gap-5">
              {plan.benefits?.length ? (
                <div className="space-y-2">
                  <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">Benefícios (resumo)</div>
                  <ul className="space-y-2 text-sm text-zinc-300/70">
                    {plan.benefits.slice(0, 6).map((item) => (
                      <li key={item} className="flex gap-2">
                        <span className="mt-1 size-1.5 shrink-0 rounded-full bg-white/25" aria-hidden />
                        <span>{item}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              ) : null}

              {plan.limitations?.length ? (
                <div className="space-y-2">
                  <div className="text-xs font-semibold uppercase tracking-wide text-zinc-400/80">Limitações (resumo)</div>
                  <ul className="space-y-2 text-sm text-zinc-400/70">
                    {plan.limitations.slice(0, 4).map((item) => (
                      <li key={item} className="flex gap-2">
                        <span className="mt-1 size-1.5 shrink-0 rounded-full bg-white/25" aria-hidden />
                        <span>{item}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              ) : null}

              <div className="text-xs text-zinc-300/70">Veja o comparativo completo abaixo para o detalhamento por categoria.</div>
            </div>
          </div>
        ) : null}
      </CardContent>

      <CardFooter
        className={cn(
          "mt-auto flex items-center justify-between gap-3 border-t border-white/10 px-6 py-5",
          highlighted && "bg-[rgba(255,140,0,0.06)]"
        )}
      >
        <Button
          asChild
          className={cn(
            "w-full",
            isPro &&
              "bg-gradient-to-r from-[#ff7a00] to-[#ffb347] text-black shadow-[0_18px_44px_rgba(255,140,0,0.22)] hover:from-[#ff8a1a] hover:to-[#ffc06a] hover:shadow-[0_22px_52px_rgba(255,140,0,0.28)]",
            isPlus &&
              "border border-[rgba(255,140,0,0.22)] bg-gradient-to-r from-[rgba(255,122,0,0.22)] to-[rgba(255,179,71,0.16)] text-zinc-50 shadow-[0_16px_40px_rgba(255,140,0,0.14)] hover:from-[rgba(255,122,0,0.28)] hover:to-[rgba(255,179,71,0.22)] hover:shadow-[0_20px_48px_rgba(255,140,0,0.18)]",
            isStart && "border-white/15 bg-transparent text-zinc-50 hover:bg-white/5"
          )}
          variant={highlighted || isPlus ? "default" : "outline"}
          size="lg"
        >
          <Link href={plan.cta.href}>{plan.cta.label}</Link>
        </Button>
      </CardFooter>
    </Card>
  );
}
