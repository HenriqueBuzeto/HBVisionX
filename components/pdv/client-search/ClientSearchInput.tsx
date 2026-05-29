"use client";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";
import { Search, X } from "lucide-react";
import { forwardRef } from "react";

export const ClientSearchInput = forwardRef<
  HTMLInputElement,
  {
    value: string;
    onChange: (value: string) => void;
    placeholder?: string;
    onClear?: () => void;
  }
>(function ClientSearchInput({ value, onChange, placeholder, onClear }, ref) {
  const showClear = value.trim().length > 0;

  return (
    <div className="relative">
      <span className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-zinc-500">
        <Search className="h-5 w-5" />
      </span>

      <Input
        ref={ref}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder ?? "Digite para buscar cliente..."}
        className={cn(
          "h-12 rounded-xl border border-white/10 bg-white/5 pl-12 pr-12 text-zinc-100 placeholder:text-zinc-500",
          "focus-visible:border-orange-500 focus-visible:ring-1 focus-visible:ring-orange-500/40 focus-visible:ring-offset-0",
          "transition-all duration-150"
        )}
      />

      {showClear ? (
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          onClick={() => onClear?.()}
          className="absolute right-2 top-1/2 -translate-y-1/2 rounded-lg text-zinc-300 hover:bg-white/10 hover:text-zinc-100"
          aria-label="Limpar"
        >
          <X className="h-4 w-4" />
        </Button>
      ) : null}
    </div>
  );
});
