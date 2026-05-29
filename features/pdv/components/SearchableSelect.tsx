"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { Input } from "@/components/ui/input";
import { Search } from "lucide-react";

export function SearchableSelect({
  label,
  value,
  options,
  placeholder,
  onChange
}: {
  label: string;
  value: string;
  options: Array<{ value: string; label: string }>;
  placeholder?: string;
  onChange: (next: string) => void;
}) {
  const selected = options.find((o) => o.value === value) ?? null;
  const selectedLabel = selected?.label ?? value;
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState(selectedLabel);
  const wrapRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!open) setQuery(selectedLabel);
  }, [open, selectedLabel]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return options.slice(0, 8);
    return options.filter((o) => o.label.toLowerCase().includes(q)).slice(0, 8);
  }, [options, query]);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => {
      if (!wrapRef.current) return;
      if (wrapRef.current.contains(e.target as Node)) return;
      setOpen(false);
    };
    document.addEventListener("mousedown", onDown);
    return () => document.removeEventListener("mousedown", onDown);
  }, [open]);

  return (
    <label className="block">
      <span className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">{label}</span>
      <div ref={wrapRef} className="relative mt-1">
        <Input
          value={query}
          onChange={(e) => {
            setQuery(e.target.value);
            setOpen(true);
          }}
          onFocus={() => setOpen(true)}
          placeholder={placeholder}
          autoComplete="off"
          className="h-11 rounded-2xl pr-10"
          onKeyDown={(e) => {
            if (e.key === "Enter") {
              const first = filtered[0];
              if (!first) return;
              e.preventDefault();
              onChange(first.value);
              setOpen(false);
              setQuery(first.label);
            }
          }}
        />
        <div className="absolute right-3 top-1/2 -translate-y-1/2 text-zinc-400">
          <Search className="h-4 w-4" />
        </div>
        {open ? (
          <div className="absolute left-0 right-0 z-20 mt-2 overflow-hidden rounded-2xl border border-zinc-200 bg-white shadow-lg">
            {filtered.length === 0 ? (
              <div className="px-3 py-3 text-sm font-semibold text-zinc-500">Nenhum resultado</div>
            ) : (
              <div className="max-h-56 overflow-auto">
                {filtered.map((o) => (
                  <button
                    key={o.value}
                    type="button"
                    className="flex w-full items-center justify-between gap-3 px-3 py-2 text-left text-sm font-semibold transition hover:bg-amber-50"
                    onClick={() => {
                      onChange(o.value);
                      setOpen(false);
                      setQuery(o.label);
                    }}
                  >
                    <span className="truncate">{o.label}</span>
                    {o.value === value ? <span className="h-2 w-2 rounded-full bg-amber-500" /> : null}
                  </button>
                ))}
              </div>
            )}
          </div>
        ) : null}
      </div>
    </label>
  );
}
