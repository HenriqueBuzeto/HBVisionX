"use client";

import type { RegistryListColumn, RegistryListAction } from "./registryTypes";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { cn } from "@/lib/utils";
import { MoreHorizontal } from "lucide-react";

export function RegistryListTable<T extends Record<string, unknown>>({
  columns,
  data,
  rowKey,
  rowActions,
  rowActionsAsMenu,
  onRowClick,
  isLoading,
  emptyMessage = "Nenhum registro encontrado."
}: {
  columns: RegistryListColumn<T>[];
  data: T[];
  rowKey: (row: T) => string;
  rowActions?: (row: T) => RegistryListAction<T>[] | undefined;
  rowActionsAsMenu?: boolean;
  onRowClick?: (row: T) => void;
  isLoading?: boolean;
  emptyMessage?: string;
}) {
  if (isLoading) {
    return (
      <div className="rounded-xl border border-border/80 bg-card/60 p-5 text-sm text-muted-foreground">
        Carregando...
      </div>
    );
  }

  if (!data || data.length === 0) {
    return (
      <div className="rounded-xl border border-dashed border-border/60 bg-card/40 p-8 text-center text-sm text-muted-foreground">
        {emptyMessage}
      </div>
    );
  }

  return (
    <div className="overflow-hidden rounded-[20px] border border-black/[0.06] dark:border-white/[0.07] bg-white/90 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03),0_14px_40px_rgba(15,23,42,0.045)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
      <Table>
        <TableHeader>
          <TableRow className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-gradient-to-b from-[#fcfcfd] to-[#f8fafc] dark:from-white/[0.04] dark:to-white/[0.02]">
            {columns.map((c) => (
              <TableHead
                key={String(c.key)}
                className="h-12 px-5 text-[11px] font-semibold uppercase tracking-[0.16em] text-muted-foreground/80"
              >
                {c.header}
              </TableHead>
            ))}
            {rowActions ? (
              <TableHead className="h-12 px-5 text-right text-[11px] font-semibold uppercase tracking-[0.16em] text-muted-foreground/80">
                Ações
              </TableHead>
            ) : null}
          </TableRow>
        </TableHeader>

        <TableBody>
          {data.map((row) => (
            <TableRow
              key={rowKey(row)}
              onClick={() => onRowClick?.(row)}
              className={
                onRowClick
                  ? "group/row cursor-pointer border-border/70 dark:border-white/[0.05] transition-[background-color,transform] duration-200 ease-out even:bg-[rgba(15,23,42,0.012)] dark:even:bg-white/[0.02] hover:bg-white/40 dark:hover:bg-white/5 active:translate-y-[0.5px]"
                  : "group/row cursor-default border-border/70 dark:border-white/[0.05] transition-[background-color,transform] duration-200 ease-out even:bg-[rgba(15,23,42,0.012)] dark:even:bg-white/[0.02] hover:bg-white/40 dark:hover:bg-white/5"
              }
            >
              {columns.map((c, idx) => {
                const content = c.render ? c.render(row) : (row as any)[c.key as string];
                return (
                  <TableCell key={String(c.key)} className={cn("px-5 py-4 text-[14px]", idx === 0 && "relative pl-6")}>
                    {idx === 0 ? (
                      <div className="relative">
                        <span className="pointer-events-none absolute left-[-12px] top-0 h-full w-[2px] bg-primary/0 transition-colors duration-200 group-hover/row:bg-primary/25" />
                        {content as any}
                      </div>
                    ) : (
                      (content as any)
                    )}
                  </TableCell>
                );
              })}

              {rowActions ? (
                <TableCell className="px-5 py-5 text-right">
                  <div className="flex justify-end">
                    {rowActionsAsMenu ? (
                      <DropdownMenu>
                        <DropdownMenuTrigger asChild>
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-9 w-9 rounded-xl border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.03] shadow-[0_1px_2px_rgba(15,23,42,0.03)] hover:bg-white hover:-translate-y-[1px] hover:shadow-[0_10px_22px_rgba(15,23,42,0.06)] active:translate-y-0"
                            onClick={(e) => e.stopPropagation()}
                            aria-label="Ações"
                          >
                            <MoreHorizontal className="h-4 w-4" />
                          </Button>
                        </DropdownMenuTrigger>

                        <DropdownMenuContent align="end" className="min-w-44">
                          {(rowActions(row) ?? []).map((a, idx) => (
                            <div key={a.id}>
                              {idx > 0 && a.variant === "destructive" ? <DropdownMenuSeparator /> : null}
                              <DropdownMenuItem
                                variant={a.variant === "destructive" ? "destructive" : "default"}
                                onSelect={(e) => {
                                  e.preventDefault();
                                  e.stopPropagation();
                                  a.onClick(row);
                                }}
                                disabled={a.disabled?.(row)}
                              >
                                {a.label}
                              </DropdownMenuItem>
                            </div>
                          ))}
                        </DropdownMenuContent>
                      </DropdownMenu>
                    ) : (
                      <div className="inline-flex items-center gap-2 rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-1 shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
                        {(rowActions(row) ?? []).map((a) => (
                          <Button
                            key={a.id}
                            variant={a.variant ?? "outline"}
                            size="sm"
                            className={cn(a.variant === "default" ? "shadow-none" : "")}
                            onClick={(e) => {
                              e.stopPropagation();
                              a.onClick(row);
                            }}
                            disabled={a.disabled?.(row)}
                          >
                            {a.label}
                          </Button>
                        ))}
                      </div>
                    )}
                  </div>
                </TableCell>
              ) : null}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}

