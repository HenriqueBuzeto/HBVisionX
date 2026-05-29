import Link from "next/link";

import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";

export function PlanCTA() {
  return (
    <Card className="relative overflow-hidden border border-white/10 bg-[rgba(15,23,42,0.75)] text-zinc-50 shadow-[0_20px_60px_rgba(0,0,0,0.40)] backdrop-blur-md">
      <div
        className="pointer-events-none absolute -top-28 -right-28 h-80 w-80 rounded-full blur-3xl"
        style={{ background: "radial-gradient(circle, rgba(255,140,0,0.18) 0%, transparent 60%)" }}
        aria-hidden
      />
      <div className="p-6 md:p-10">
        <div className="mx-auto max-w-3xl space-y-2 text-center">
          <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Comece com o plano ideal para sua ótica hoje</h2>
          <p className="text-sm text-zinc-300/70 md:text-base">
            Todos os planos entregam o sistema completo. Escolha a camada de gestão que faz sentido agora — e evolua conforme a
            sua operação cresce.
          </p>
        </div>

        <div className="mt-6 flex flex-col justify-center gap-3 sm:flex-row">
          <Button asChild size="lg" className="bg-gradient-to-r from-[#ff7a00] to-[#ffb347] text-black font-semibold hover:from-[#ff8a1a] hover:to-[#ffc06a] shadow-[0_18px_44px_rgba(255,140,0,0.22)] hover:shadow-[0_22px_52px_rgba(255,140,0,0.28)]">
            <Link href="/signup">Escolher plano</Link>
          </Button>
          <Button asChild variant="outline" size="lg" className="border-white/15 bg-white/5 text-zinc-50 hover:bg-white/10">
            <Link href="/signup?plano=plus">Falar com especialista</Link>
          </Button>
        </div>

        <div className="mx-auto mt-4 max-w-3xl text-center text-xs text-zinc-300/70">
          Sem promessas exageradas: a diferença está na profundidade de uso, inteligência e suporte — não em “módulos bloqueados”.
        </div>
      </div>
    </Card>
  );
}
