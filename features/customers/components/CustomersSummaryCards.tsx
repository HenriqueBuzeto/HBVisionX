"use client";

import { Users, UserCheck, UserX, UserPlus, Clock, TrendingUp } from "lucide-react";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

type SummaryItem = {
  id: string;
  label: string;
  value: string | number;
  icon: React.ReactNode;
  index?: number;
};

export function CustomersSummaryCards({
  total,
  ativos,
  inativos,
  novosMes,
  retornoPendente,
  receitaVencendo
}: {
  total: number;
  ativos: number;
  inativos: number;
  novosMes: number;
  retornoPendente: number;
  receitaVencendo: number;
}) {
  const items: SummaryItem[] = [
    {
      id: "total",
      label: "Total de clientes",
      value: total,
      icon: <Users className="h-4 w-4 text-muted-foreground/70" />
    },
    {
      id: "ativos",
      label: "Clientes ativos",
      value: ativos,
      icon: <UserCheck className="h-4 w-4 text-muted-foreground/70" />
    },
    {
      id: "inativos",
      label: "Clientes inativos",
      value: inativos,
      icon: <UserX className="h-4 w-4 text-muted-foreground/70" />
    },
    {
      id: "novos",
      label: "Novos no mês",
      value: novosMes,
      icon: <UserPlus className="h-4 w-4 text-muted-foreground/70" />
    },
    {
      id: "retorno",
      label: "Retorno pendente",
      value: retornoPendente,
      icon: <Clock className="h-4 w-4 text-muted-foreground/70" />
    },
    {
      id: "receita",
      label: "Receita vencendo",
      value: receitaVencendo,
      icon: <TrendingUp className="h-4 w-4 text-muted-foreground/70" />
    }
  ];

  const accentById: Record<string, string> = {
    total: "before:bg-zinc-400/55",
    ativos: "before:bg-emerald-500/90",
    inativos: "before:bg-red-500/90",
    novos: "before:bg-blue-500/90",
    retorno: "before:bg-violet-500/90",
    receita: "before:bg-orange-500/90"
  };

  return (
    <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
      {items.map((item, i) => (
        <motion.div
          key={item.id}
          initial={{ opacity: 0, y: 8 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.35, delay: i * 0.04, ease: [0.25, 0.46, 0.45, 0.94] }}
          className="h-full"
        >
          <div
            className={cn(
              "group relative h-full overflow-hidden card-premium",
              "before:absolute before:left-0 before:top-3 before:bottom-3 before:w-[3px] before:rounded-full before:opacity-80",
              accentById[item.id] ?? "before:bg-primary"
            )}
          >
            <div className="relative z-10 flex h-full flex-col p-[18px]">
              <div className="flex items-start justify-between gap-3 min-h-[34px]">
                <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75 leading-tight line-clamp-2">
                  {item.label}
                </p>
                <div className="opacity-70 translate-y-[1px]">{item.icon}</div>
              </div>
              <div className="mt-auto pt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">
                {item.value}
              </div>
            </div>
            <div className="absolute inset-x-0 bottom-0 h-px bg-gradient-to-r from-transparent via-primary/10 to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-200" />
          </div>
        </motion.div>
      ))}
    </section>
  );
}
