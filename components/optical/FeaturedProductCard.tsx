"use client";

import { Button } from "@/components/ui/button";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import { Glasses, Plus, Sparkles } from "lucide-react";
import * as React from "react";

export type FeaturedProduct = {
  code: string;
  name: string;
  category: string;
  price: number;
  accent?: "amber" | "sky" | "emerald";
  tag?: string;
};

export function FeaturedProductCard({
  product,
  onAdd
}: {
  product: FeaturedProduct;
  onAdd: (code: string) => void;
}) {
  const accent =
    product.accent === "sky"
      ? "from-sky-500/25 to-sky-500/5 ring-sky-400/20"
      : product.accent === "emerald"
        ? "from-emerald-500/25 to-emerald-500/5 ring-emerald-400/20"
        : "from-amber-500/25 to-amber-500/5 ring-amber-400/20";

  return (
    <motion.div
      whileHover={{ y: -3 }}
      whileTap={{ scale: 0.99 }}
      transition={{ type: "spring", stiffness: 520, damping: 35 }}
      className={cn(
        "group relative overflow-hidden rounded-[28px] p-4",
        "bg-white/[0.03] ring-1 ring-white/10",
        "shadow-[0_18px_45px_rgba(0,0,0,0.45)]"
      )}
    >
      <div
        aria-hidden
        className={cn("pointer-events-none absolute inset-0 bg-gradient-to-b opacity-70", accent)}
      />
      <div
        aria-hidden
        className="pointer-events-none absolute -right-16 -top-16 h-56 w-56 rounded-full bg-white/[0.06] blur-2xl"
      />

      {/* “imagem”/ilustração (como na referência) */}
      <div className="relative z-10 mb-4 flex items-center justify-between">
        <div className="relative grid h-[82px] w-[82px] place-items-center rounded-[26px] bg-black/20 ring-1 ring-white/10">
          <div className="absolute -right-6 -top-6 h-16 w-16 rounded-full bg-white/[0.06] blur-xl" />
          <Glasses className="h-7 w-7 text-white/85" />
        </div>

        <div className="text-right">
          {product.tag ? (
            <span className="inline-flex items-center gap-2 rounded-full bg-black/25 px-2.5 py-1 text-[11px] font-semibold text-white/75 ring-1 ring-white/10">
              <Sparkles className="h-3.5 w-3.5" />
              {product.tag}
            </span>
          ) : (
            <span className="inline-flex rounded-full bg-black/20 px-2.5 py-1 text-[11px] font-semibold text-white/60 ring-1 ring-white/10">
              {product.category}
            </span>
          )}
        </div>
      </div>

      <div className="relative z-10 flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="truncate text-sm font-semibold text-white">{product.name}</h3>
          <p className="mt-1 truncate text-xs text-white/65">{product.category}</p>
        </div>

        <div className="text-right">
          <p className="text-sm font-semibold text-white">{formatCurrency(product.price)}</p>
          <p className="mt-1 text-[11px] text-white/55">Cód. {product.code}</p>
        </div>
      </div>

      <div className="relative z-10 mt-4 flex items-center justify-between gap-2">
        <div className="h-10 flex-1 rounded-2xl bg-black/20 ring-1 ring-white/10" />
        <Button
          size="sm"
          className="h-10 rounded-2xl px-3"
          onClick={() => onAdd(product.code)}
        >
          <Plus className="mr-2 h-4 w-4" />
          Adicionar
        </Button>
      </div>

      <div
        aria-hidden
        className="pointer-events-none absolute inset-0 opacity-0 transition-opacity duration-300 group-hover:opacity-100"
      >
        <div className="absolute inset-0 bg-gradient-to-b from-white/[0.06] to-transparent" />
      </div>
    </motion.div>
  );
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

