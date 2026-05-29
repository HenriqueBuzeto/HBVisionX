"use client";

import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import {
  BadgeCheck,
  Glasses,
  HandCoins,
  HeartHandshake,
  Layers,
  ReceiptText,
  ShieldCheck,
  Sparkles
} from "lucide-react";
import * as React from "react";

export type OpticalCategoryId =
  | "frames"
  | "lenses"
  | "treatments"
  | "accessories"
  | "prescriptions"
  | "agreements"
  | "services"
  | "warranties";

const CATS: Array<{
  id: OpticalCategoryId;
  label: string;
  icon: React.ComponentType<React.SVGProps<SVGSVGElement>>;
}> = [
  { id: "frames", label: "Armações", icon: Glasses },
  { id: "lenses", label: "Lentes", icon: Layers },
  { id: "treatments", label: "Tratamentos", icon: Sparkles },
  { id: "accessories", label: "Acessórios", icon: BadgeCheck },
  { id: "prescriptions", label: "Receitas", icon: ReceiptText },
  { id: "agreements", label: "Convênios", icon: HeartHandshake },
  { id: "services", label: "Serviços", icon: HandCoins },
  { id: "warranties", label: "Garantias", icon: ShieldCheck }
];

export function OpticalCategoryChips({
  activeId,
  onChange
}: {
  activeId: OpticalCategoryId;
  onChange: (id: OpticalCategoryId) => void;
}) {
  return (
    <div className="flex flex-wrap gap-3">
      {CATS.map((c) => {
        const active = c.id === activeId;
        const Icon = c.icon;
        return (
          <button
            key={c.id}
            type="button"
            onClick={() => onChange(c.id)}
            className={cn(
              "relative overflow-hidden rounded-[22px] px-3 py-2",
              "ring-1 transition",
              active
                ? "bg-amber-500/15 text-amber-100 ring-amber-400/25"
                : "bg-white/[0.03] text-white/70 ring-white/10 hover:bg-white/[0.06] hover:text-white"
            )}
          >
            {active ? (
              <motion.div
                layoutId="opticalCatActive"
                className="absolute inset-0 bg-gradient-to-b from-amber-500/20 to-transparent"
                transition={{ type: "spring", stiffness: 520, damping: 40 }}
              />
            ) : null}
            <span className="relative z-10 flex items-center gap-2">
              <span
                className={cn(
                  "grid h-9 w-9 place-items-center rounded-full ring-1",
                  active
                    ? "bg-black/20 ring-amber-400/25"
                    : "bg-black/15 ring-white/10"
                )}
              >
                <Icon className={cn("h-4 w-4", active ? "text-amber-200" : "text-white/60")} />
              </span>
              <span className="text-sm font-semibold">{c.label}</span>
            </span>
          </button>
        );
      })}
    </div>
  );
}

