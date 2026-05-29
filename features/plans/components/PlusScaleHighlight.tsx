import Link from "next/link";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";
import { Building2, Repeat2, ShieldCheck, Truck } from "lucide-react";

export function PlusScaleHighlight({ className }: { className?: string }) {
  return (
    <Card
      className={cn(
        "relative overflow-hidden border border-white/10 bg-[rgba(15,23,42,0.75)] text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md",
        className
      )}
    >
      <div
        className="pointer-events-none absolute -top-24 -right-24 h-64 w-64 rounded-full blur-3xl"
        style={{ background: "radial-gradient(circle, rgba(255,140,0,0.18) 0%, transparent 60%)" }}
        aria-hidden
      />

      <CardHeader className="gap-2">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2">
            <Badge className="border-[rgba(255,140,0,0.35)] bg-[rgba(255,140,0,0.12)] text-[#ffb347] hover:bg-[rgba(255,140,0,0.12)]" variant="outline">
              Plus • Diferencial premium
            </Badge>
            <Badge variant="outline" className="border-white/15 bg-white/5 text-zinc-200">
              Multiunidade + Condicional
            </Badge>
          </div>
        </div>

        <CardTitle className="text-xl font-bold tracking-tight">
          Escale com segurança: estoque entre filiais com controle de ponta a ponta
        </CardTitle>
        <div className="text-sm text-zinc-300/70">
          Não é “mais um recurso”. É uma camada de governança e operação que reduz ruptura, evita divergência de estoque e dá
          previsibilidade para crescer com múltiplas lojas.
        </div>
      </CardHeader>

      <CardContent className="space-y-5">
        <div className="grid gap-3 md:grid-cols-3">
          <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-5">
            <div className="flex items-center gap-2 text-sm font-semibold">
              <Building2 className="h-4 w-4 text-[#ffb347]" />
              Multiunidade
            </div>
            <div className="mt-2 text-sm text-zinc-300/70">
              Controle consolidado por filial, com transferências e visão unificada da operação.
            </div>
          </div>

          <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-5">
            <div className="flex items-center gap-2 text-sm font-semibold">
              <Truck className="h-4 w-4 text-[#ffb347]" />
              Itens em trânsito
            </div>
            <div className="mt-2 text-sm text-zinc-300/70">
              Acompanhe tudo que está “indo e voltando” entre lojas com rastreabilidade operacional.
            </div>
          </div>

          <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-5">
            <div className="flex items-center gap-2 text-sm font-semibold">
              <ShieldCheck className="h-4 w-4 text-[#ffb347]" />
              Baixa automática
            </div>
            <div className="mt-2 text-sm text-zinc-300/70">
              O condicional é encerrado automaticamente conforme venda ou devolução, com segurança e auditoria.
            </div>
          </div>
        </div>

        <div className="rounded-2xl border border-white/10 bg-[rgba(2,6,23,0.35)] p-6">
          <div className="flex items-center justify-between gap-3">
            <div className="text-sm font-semibold">Como funciona na prática</div>
            <div className="flex items-center gap-2 text-xs text-zinc-300/70">
              <Repeat2 className="h-3.5 w-3.5" />
              fluxo operacional
            </div>
          </div>

          <div className="mt-4 grid gap-3 lg:grid-cols-3">
            <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.55)] p-5">
              <div className="text-xs font-semibold uppercase tracking-wide text-zinc-300/70">1) Envio</div>
              <div className="mt-2 text-sm font-medium">Produtos saem da Filial A para a Filial B</div>
              <div className="mt-1 text-sm text-zinc-300/70">
                Você registra o condicional entre filiais com origem, destino e itens.
              </div>
            </div>

            <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.55)] p-5">
              <div className="text-xs font-semibold uppercase tracking-wide text-zinc-300/70">2) Em trânsito</div>
              <div className="mt-2 text-sm font-medium">Controle total do que está circulando</div>
              <div className="mt-1 text-sm text-zinc-300/70">
                Itens ficam visíveis como “em trânsito”, evitando divergência e perda de controle.
              </div>
            </div>

            <div className="rounded-2xl border border-white/10 bg-[rgba(15,23,42,0.55)] p-5">
              <div className="text-xs font-semibold uppercase tracking-wide text-zinc-300/70">3) Baixa automática</div>
              <div className="mt-2 text-sm font-medium">Venda ou devolução encerram o condicional</div>
              <div className="mt-1 text-sm text-zinc-300/70">
                O sistema baixa automaticamente conforme o desfecho — com trilha operacional.
              </div>
            </div>
          </div>

          <div className="mt-4 text-xs text-zinc-300/70">
            Resultado: menos ruptura, menos retrabalho e mais confiança para operar com várias unidades.
          </div>
        </div>

        <div className="flex flex-col gap-3 sm:flex-row">
          <Button asChild size="lg">
            <Link href="/signup?plano=plus">Falar com especialista</Link>
          </Button>
          <Button asChild variant="outline" size="lg">
            <Link href="#comparativo">Ver comparativo completo</Link>
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
