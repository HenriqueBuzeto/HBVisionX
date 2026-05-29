"use client";

import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";
import { Search } from "lucide-react";
import { forwardRef } from "react";

export const SearchInput = forwardRef<
  HTMLInputElement,
  {
    value: string;
    onChange: (value: string) => void;
    placeholder?: string;
    rightHint?: string;
  }
>(function SearchInput({ value, onChange, placeholder, rightHint }, ref) {
  return (
    <div className="relative">
      <span className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-zinc-500">
        <Search className="h-5 w-5" />
      </span>
      <Input
        ref={ref}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder ?? "Buscar..."}
        className={cn(
          "h-14 rounded-2xl border-white/10 bg-white/5 pl-12 pr-28 text-zinc-100 placeholder:text-zinc-500",
          "focus-visible:ring-0 focus-visible:ring-offset-0"
        )}
      />
      {rightHint ? (
        <span className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 rounded-xl border border-white/10 bg-black/30 px-2 py-1 text-[11px] font-semibold text-zinc-300">
          {rightHint}
        </span>
      ) : null}
    </div>
  );
});
