"use client";

import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import {
  BarChart3,
  Calculator,
  ClipboardList,
  CreditCard,
  FileText,
  FlaskConical,
  LayoutDashboard,
  LogOut,
  Package,
  ReceiptText,
  Users
} from "lucide-react";
import * as React from "react";

export type OpticalNavId =
  | "dashboard"
  | "balcao"
  | "orcamentos"
  | "pedidos"
  | "clientes"
  | "produtos"
  | "receitas"
  | "laboratorio"
  | "financeiro"
  | "sair";

const NAV: Array<{
  id: OpticalNavId;
  label: string;
  icon: React.ComponentType<React.SVGProps<SVGSVGElement>>;
}> = [
  { id: "dashboard", label: "Dashboard", icon: LayoutDashboard },
  { id: "balcao", label: "Balcão", icon: ReceiptText },
  { id: "orcamentos", label: "Orçamentos", icon: ClipboardList },
  { id: "pedidos", label: "Pedidos", icon: FileText },
  { id: "clientes", label: "Clientes", icon: Users },
  { id: "produtos", label: "Produtos", icon: Package },
  { id: "receitas", label: "Receitas", icon: Calculator },
  { id: "laboratorio", label: "Laboratório", icon: FlaskConical },
  { id: "financeiro", label: "Financeiro", icon: CreditCard },
  { id: "sair", label: "Sair", icon: LogOut }
];

export function OpticalSidebar({
  activeId,
  onSelect
}: {
  activeId: OpticalNavId;
  onSelect: (id: OpticalNavId) => void;
}) {
  return (
    <aside
      className={cn(
        "relative h-full w-[220px] shrink-0",
        "rounded-[28px] border border-white/5",
        "bg-gradient-to-b from-white/6 via-white/[0.03] to-white/[0.02]",
        "shadow-[0_30px_70px_rgba(0,0,0,0.55)]",
        "backdrop-blur"
      )}
    >
      <div className="flex h-full flex-col p-3">
        <div className="flex items-center gap-3 px-2 pb-3 pt-2">
          <div className="grid h-12 w-12 place-items-center rounded-2xl bg-amber-500/15 ring-1 ring-amber-400/20">
            <BarChart3 className="h-5 w-5 text-amber-200" />
          </div>
          <div className="min-w-0">
            <p className="text-[11px] font-semibold uppercase tracking-wide text-white/55">
              Ótica
            </p>
            <p className="truncate text-sm font-semibold text-white">Balcão / PDV</p>
          </div>
        </div>

        <nav className="mt-2 flex flex-1 flex-col gap-1">
          {NAV.map((item) => {
            const active = item.id === activeId;
            const Icon = item.icon;
            return (
              <button
                key={item.id}
                type="button"
                onClick={() => onSelect(item.id)}
                className={cn(
                  "relative flex h-12 w-full items-center gap-3 rounded-2xl px-3 text-left transition",
                  active ? "text-white" : "text-white/60 hover:text-white"
                )}
                title={item.label}
                aria-label={item.label}
              >
                {active ? (
                  <motion.div
                    layoutId="opticalNavActive"
                    className={cn(
                      "absolute inset-0 rounded-2xl",
                      "bg-gradient-to-b from-amber-500/25 to-amber-500/10",
                      "ring-1 ring-amber-400/20",
                      "shadow-[0_10px_30px_rgba(245,158,11,0.18)]"
                    )}
                    transition={{ type: "spring", stiffness: 520, damping: 40 }}
                  />
                ) : null}
                <span
                  className={cn(
                    "relative z-10 grid h-9 w-9 place-items-center rounded-xl ring-1",
                    active ? "bg-black/20 ring-white/10" : "bg-black/10 ring-white/5"
                  )}
                >
                  <Icon className="h-5 w-5" />
                </span>
                <span className="relative z-10 flex-1 truncate text-sm font-semibold">
                  {item.label}
                </span>
                <span
                  className={cn(
                    "relative z-10 h-2 w-2 rounded-full",
                    active ? "bg-amber-300" : "bg-transparent"
                  )}
                />
              </button>
            );
          })}
        </nav>

        <div className="pt-2">
          <div className="rounded-2xl bg-black/20 px-3 py-3 text-[11px] font-semibold text-white/55 ring-1 ring-white/5">
            Operador: <span className="text-white/80">João</span>
          </div>
        </div>
      </div>
    </aside>
  );
}

