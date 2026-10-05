"use client";

import { useState, useMemo } from "react";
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
import { MoreHorizontal, ArrowUpDown, ArrowUp, ArrowDown } from "lucide-react";

export function RegistryListTable<T extends Record<string, unknown>>({
  columns,
  data,
  rowKey,
  rowActions,
  rowActionsAsMenu,
  onRowClick,
  isLoading,
  emptyMessage = "Nenhum registro encontrado.",
  pageIndex,
  pageSize,
  pageCount,
  totalCount,
  onPaginationChange,
  serverSortKey,
  serverSortOrder,
  onSortChange
}: {
  columns: RegistryListColumn<T>[];
  data: T[];
  rowKey: (row: T) => string;
  rowActions?: (row: T) => RegistryListAction<T>[] | undefined;
  rowActionsAsMenu?: boolean;
  onRowClick?: (row: T) => void;
  isLoading?: boolean;
  emptyMessage?: string;
  // Server-side pagination and sorting support
  pageIndex?: number;
  pageSize?: number;
  pageCount?: number;
  totalCount?: number;
  onPaginationChange?: (page: number) => void;
  serverSortKey?: string;
  serverSortOrder?: "asc" | "desc" | null;
  onSortChange?: (key: string, order: "asc" | "desc" | null) => void;
}) {
  const [sortKey, setSortKey] = useState<string | null>(null);
  const [sortOrder, setSortOrder] = useState<"asc" | "desc" | null>(null);

  const effectiveSortKey = onSortChange ? serverSortKey : sortKey;
  const effectiveSortOrder = onSortChange ? serverSortOrder : sortOrder;

  const handleHeaderClick = (column: RegistryListColumn<T>) => {
    if (column.sortable === false) return;
    const key = String(column.key);
    
    let newOrder: "asc" | "desc" | null = "asc";
    if (effectiveSortKey === key) {
      if (effectiveSortOrder === "asc") newOrder = "desc";
      else if (effectiveSortOrder === "desc") newOrder = null;
    }

    if (onSortChange) {
      onSortChange(key, newOrder);
    } else {
      setSortKey(newOrder === null ? null : key);
      setSortOrder(newOrder);
    }
  };

  const sortedData = useMemo(() => {
    if (onSortChange) return data; // Server-side sorting skips local sorting
    if (!effectiveSortKey || !effectiveSortOrder) return data;
    const sorted = [...data];
    sorted.sort((a, b) => {
      let valA: any = a[effectiveSortKey];
      let valB: any = b[effectiveSortKey];

      // If RegistryRecord
      if (a && typeof a === "object" && "data" in a && a.data && typeof a.data === "object" && effectiveSortKey in (a.data as object)) {
        valA = (a.data as any)[effectiveSortKey];
        valB = ((b as any).data as any)[effectiveSortKey];
      }

      // Special product fields
      if (effectiveSortKey === "estoque" && a && (a as any).data && ((a as any).data as any).estoque) {
        valA = (a.data as any).estoque.disponivel;
        valB = (b.data as any).estoque.disponivel;
      }
      if (effectiveSortKey === "preco" && a && (a as any).data && ((a as any).data as any).precoCustos) {
        valA = (a.data as any).precoCustos.precoVenda;
        valB = (b.data as any).precoCustos.precoVenda;
      }

      if (valA === undefined || valA === null) return 1;
      if (valB === undefined || valB === null) return -1;

      if (typeof valA === "number" && typeof valB === "number") {
        return sortOrder === "asc" ? valA - valB : valB - valA;
      }
      const strA = String(valA).toLowerCase();
      const strB = String(valB).toLowerCase();
      return effectiveSortOrder === "asc"
        ? strA.localeCompare(strB, "pt-BR")
        : strB.localeCompare(strA, "pt-BR");
    });
    return sorted;
  }, [data, effectiveSortKey, effectiveSortOrder, onSortChange]);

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
    <div className="table-premium-container">
      <Table>
        <TableHeader>
          <TableRow className="table-premium-header hover:bg-transparent">
            {columns.map((c) => (
              <TableHead
                key={String(c.key)}
                className={cn(
                  "h-12 px-5 select-none transition-colors",
                  c.sortable !== false ? "cursor-pointer hover:bg-muted/30" : ""
                )}
                onClick={() => handleHeaderClick(c)}
              >
                <div className="flex items-center gap-2">
                  <span>{c.header || c.label}</span>
                  {c.sortable !== false && (
                    effectiveSortKey === String(c.key) ? (
                      effectiveSortOrder === "asc" ? (
                        <ArrowUp className="h-3.5 w-3.5 text-primary" />
                      ) : (
                        <ArrowDown className="h-3.5 w-3.5 text-primary" />
                      )
                    ) : (
                      <ArrowUpDown className="h-3.5 w-3.5 text-muted-foreground/40" />
                    )
                  )}
                </div>
              </TableHead>
            ))}
            {rowActions ? (
              <TableHead className="h-12 px-5 text-right">
                Ações
              </TableHead>
            ) : null}
          </TableRow>
        </TableHeader>

        <TableBody>
          {sortedData.map((row, index) => (
            <TableRow
              key={rowKey(row)}
              onClick={() => onRowClick?.(row)}
              className={cn(
                "table-premium-row group/row",
                index % 2 === 1 ? "bg-amber-500/[0.03] dark:bg-amber-500/[0.015]" : "bg-white dark:bg-transparent",
                onRowClick ? "cursor-pointer active:translate-y-[0.5px]" : "cursor-default"
              )}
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
      
      {/* Pagination Footer */}
      {onPaginationChange && pageCount !== undefined && pageIndex !== undefined && (
        <div className="flex items-center justify-between px-5 py-4 border-t border-border/50">
          <div className="text-sm text-muted-foreground">
            {totalCount !== undefined ? `Total: ${totalCount} registros` : `Página ${pageIndex + 1} de ${pageCount || 1}`}
          </div>
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => onPaginationChange(Math.max(0, pageIndex - 1))}
              disabled={pageIndex === 0 || isLoading}
            >
              Anterior
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={() => onPaginationChange(pageIndex + 1)}
              disabled={pageIndex >= pageCount - 1 || isLoading}
            >
              Próxima
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}

