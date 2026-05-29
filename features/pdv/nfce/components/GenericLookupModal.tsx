"use client";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { cn } from "@/utils/cn";
import { Search } from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";

export type LookupColumn<T> = {
  key: string;
  header: string;
  className?: string;
  render: (row: T) => React.ReactNode;
};

export type GenericLookupModalProps<T> = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  placeholder?: string;
  rows: T[];
  columns: LookupColumn<T>[];
  filter: (row: T, query: string) => boolean;
  onSelect: (row: T) => void;
  getRowId: (row: T) => string;
  initialQuery?: string;
};

export function GenericLookupModal<T>({
  open,
  onOpenChange,
  title,
  description,
  placeholder,
  rows,
  columns,
  filter,
  onSelect,
  getRowId,
  initialQuery
}: GenericLookupModalProps<T>) {
  const [query, setQuery] = useState(initialQuery ?? "");
  const [activeIdx, setActiveIdx] = useState(0);
  const inputRef = useRef<HTMLInputElement | null>(null);

  useEffect(() => {
    if (!open) return;
    setQuery(initialQuery ?? "");
    setActiveIdx(0);
    const id = window.setTimeout(() => inputRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [open, initialQuery]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return rows.slice(0, 50);
    return rows.filter((r) => filter(r, q)).slice(0, 50);
  }, [filter, query, rows]);

  useEffect(() => {
    if (activeIdx >= filtered.length) setActiveIdx(Math.max(0, filtered.length - 1));
  }, [activeIdx, filtered.length]);

  const selectActive = () => {
    const row = filtered[activeIdx];
    if (!row) return;
    onSelect(row);
    onOpenChange(false);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        className={
          "max-w-4xl w-full max-h-[calc(100vh-3rem)] overflow-hidden flex flex-col " +
          "rounded-3xl border border-[#333] bg-[#1f1f1f] text-zinc-100 shadow-2xl"
        }
        onKeyDown={(e) => {
          if (e.key === "Escape") onOpenChange(false);
          if (e.key === "ArrowDown") {
            e.preventDefault();
            setActiveIdx((v) => Math.min(filtered.length - 1, v + 1));
          }
          if (e.key === "ArrowUp") {
            e.preventDefault();
            setActiveIdx((v) => Math.max(0, v - 1));
          }
          if (e.key === "Enter") {
            // Enter seleciona linha quando foco está no input ou no container
            const tag = (e.target as HTMLElement | null)?.tagName?.toLowerCase();
            if (tag === "input" || tag === "div") {
              e.preventDefault();
              selectActive();
            }
          }
        }}
      >
        <DialogHeader>
          <DialogTitle className="text-base font-semibold tracking-tight text-zinc-100">{title}</DialogTitle>
          {description ? <DialogDescription className="text-sm text-zinc-400">{description}</DialogDescription> : null}
        </DialogHeader>

        <div className="flex items-center gap-2">
          <div className="relative flex-1">
            <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground">
              <Search className="h-4 w-4" />
            </span>
            <Input
              ref={inputRef}
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder={placeholder ?? "Buscar..."}
              className="h-11 rounded-2xl border-[#333] bg-[#222] pl-10 text-zinc-100 placeholder:text-zinc-500 focus-visible:ring-0 focus-visible:ring-offset-0"
            />
          </div>
          <Button
            variant="outline"
            onClick={() => setQuery("")}
            className="shrink-0 h-11 rounded-2xl border-[#333] bg-[#222] text-zinc-100 hover:bg-[#2a2a2a]"
            type="button"
          >
            Limpar
          </Button>
        </div>

        <div className="min-h-0 flex-1 overflow-auto rounded-2xl border border-[#333] bg-[#222]">
          <Table>
            <TableHeader className="sticky top-0 z-10 bg-[#1f1f1f]/95 backdrop-blur">
              <TableRow>
                {columns.map((c) => (
                  <TableHead key={c.key} className={cn("whitespace-nowrap text-[11px] uppercase tracking-wide text-zinc-400", c.className)}>
                    {c.header}
                  </TableHead>
                ))}
              </TableRow>
            </TableHeader>
            <TableBody>
              {filtered.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={columns.length} className="py-10 text-center text-zinc-500">
                    Nenhum resultado.
                  </TableCell>
                </TableRow>
              ) : (
                filtered.map((row, idx) => (
                  <TableRow
                    key={getRowId(row)}
                    data-state={idx === activeIdx ? "selected" : undefined}
                    className={cn(
                      "cursor-pointer border-b border-[#2e2e2e] hover:bg-[#2a2a2a] data-[state=selected]:bg-[#e07b2a]/15 data-[state=selected]:shadow-[inset_3px_0_0_0_#e07b2a]"
                    )}
                    onMouseEnter={() => setActiveIdx(idx)}
                    onDoubleClick={() => {
                      onSelect(row);
                      onOpenChange(false);
                    }}
                    onClick={() => setActiveIdx(idx)}
                  >
                    {columns.map((c) => (
                      <TableCell key={c.key} className={cn("max-w-[420px] truncate text-sm text-zinc-100", c.className)}>
                        {c.render(row)}
                      </TableCell>
                    ))}
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </div>

        <div className="flex items-center justify-between gap-2 border-t border-[#333] pt-3 text-xs text-zinc-500">
          <span>Setas: navegar · Enter: selecionar · Esc: fechar</span>
          <span>{filtered.length} resultado(s)</span>
        </div>
      </DialogContent>
    </Dialog>
  );
}

