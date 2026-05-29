import type { PlanFAQItem } from "@/features/plans/types";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { ChevronDown } from "lucide-react";

export function PlanFAQ({ items }: { items: PlanFAQItem[] }) {
  return (
    <div className="space-y-6">
      <div className="mx-auto max-w-3xl space-y-2 text-center">
        <h2 className="text-2xl font-bold tracking-tight text-zinc-50 md:text-3xl">Perguntas frequentes</h2>
        <p className="text-sm text-zinc-300/70 md:text-base">Respostas objetivas para tirar dúvidas e acelerar a decisão.</p>
      </div>

      <div className="grid gap-3">
        {items.map((item) => (
          <details key={item.id} className="group">
            <Card className="border border-white/10 bg-[rgba(15,23,42,0.75)] text-zinc-50 shadow-[0_18px_50px_rgba(0,0,0,0.40)] backdrop-blur-md transition-all duration-200 hover:-translate-y-0.5 hover:shadow-[0_22px_60px_rgba(0,0,0,0.50)]">
              <CardHeader className="py-4">
                <CardTitle className="text-base font-semibold">
                  <summary className="cursor-pointer list-none select-none">
                    <span className="flex items-center justify-between gap-4">
                      <span className="leading-snug">{item.question}</span>
                      <span className="flex items-center gap-2 text-xs text-zinc-300/70">
                        <ChevronDown className="h-4 w-4 transition-transform duration-200 group-open:rotate-180" />
                      </span>
                    </span>
                  </summary>
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-0 text-sm text-zinc-300/70 leading-relaxed">
                {item.answer}
              </CardContent>
            </Card>
          </details>
        ))}
      </div>
    </div>
  );
}
