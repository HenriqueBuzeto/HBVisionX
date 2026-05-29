"use client";

import { StatusBadge } from "@/components/optical/StatusBadge";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import * as React from "react";

export type RecentOrderRow = {
  id: string;
  customer: string;
  number: string;
  type: "Venda" | "Orçamento" | "Laboratório";
  value: number;
  status: "Em atendimento" | "Pendente" | "Pronto" | "Entregue" | "Aguardando lab";
};

export function RecentOrdersTable({
  rows,
  className
}: {
  rows: RecentOrderRow[];
  className?: string;
}) {
  return (
    <section
      className={cn(
        "rounded-[28px] bg-white/[0.03] ring-1 ring-white/10",
        "shadow-[0_18px_45px_rgba(0,0,0,0.45)]",
        className
      )}
    >
      <header className="flex items-center justify-between px-5 pt-5">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-white/60">
            Movimentações
          </p>
          <h3 className="mt-1 text-sm font-semibold text-white">Últimas operações</h3>
        </div>
        <span className="rounded-full bg-black/20 px-3 py-1 text-[11px] font-semibold text-white/60 ring-1 ring-white/10">
          {rows.length} itens
        </span>
      </header>

      <div className="mt-4 overflow-hidden rounded-[22px] border border-white/5 bg-black/20">
        <div className="grid grid-cols-[1.4fr_.9fr_.9fr_.8fr_1fr] gap-2 border-b border-white/5 px-4 py-3 text-[11px] font-semibold uppercase tracking-wide text-white/45">
          <span>Cliente</span>
          <span>Número</span>
          <span>Tipo</span>
          <span>Status</span>
          <span className="text-right">Valor</span>
        </div>
        <div className="max-h-[220px] overflow-auto">
          {rows.map((r) => (
            <motion.div
              key={r.id}
              whileHover={{ backgroundColor: "rgba(255,255,255,0.04)" }}
              className="grid grid-cols-[1.4fr_.9fr_.9fr_.8fr_1fr] gap-2 px-4 py-3 text-sm text-white/85"
            >
              <span className="truncate">{r.customer}</span>
              <span className="truncate text-white/65">{r.number}</span>
              <span className="truncate text-white/65">{r.type}</span>
              <span>
                <StatusBadge tone={statusTone(r.status)}>{r.status}</StatusBadge>
              </span>
              <span className="text-right font-semibold">{formatCurrency(r.value)}</span>
            </motion.div>
          ))}
        </div>
      </div>
    </section>
  );
}

function statusTone(status: RecentOrderRow["status"]) {
  switch (status) {
    case "Entregue":
    case "Pronto":
      return "success";
    case "Em atendimento":
      return "info";
    case "Aguardando lab":
      return "warning";
    case "Pendente":
      return "neutral";
    default:
      return "neutral";
  }
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

