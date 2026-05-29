"use client";

import { Input } from "@/components/ui/input";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import { Search } from "lucide-react";
import * as React from "react";

export function SearchBar({
  value,
  onChange,
  placeholder = "Buscar cliente, produto, receita ou código de barras",
  className
}: {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "relative",
        "rounded-[26px] bg-white/[0.04] ring-1 ring-white/10",
        "shadow-[0_16px_40px_rgba(0,0,0,0.45)]",
        className
      )}
    >
      <Input
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        className={cn(
          "h-14 rounded-[26px] border-0 bg-transparent pl-5 pr-16 text-[14px] text-white placeholder:text-white/45",
          "focus-visible:ring-2 focus-visible:ring-amber-400/35 focus-visible:ring-offset-0"
        )}
      />
      <div className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2">
        <div className="grid h-10 w-10 place-items-center rounded-full bg-black/25 text-white/70 ring-1 ring-white/10">
          <Search className="h-4 w-4" />
        </div>
      </div>
      <motion.div
        aria-hidden
        className="pointer-events-none absolute inset-0 rounded-[26px] bg-gradient-to-r from-amber-500/10 via-transparent to-transparent opacity-70"
        initial={{ opacity: 0.35 }}
        animate={{ opacity: 0.7 }}
        transition={{ duration: 0.7 }}
      />
    </div>
  );
}

