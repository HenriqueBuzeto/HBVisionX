"use client";

import React, { useState } from "react";
import {
  ChevronLeft,
  ChevronRight,
  SlidersHorizontal,
  ArrowUpDown,
  Search,
  Download
} from "lucide-react";
import { Button } from "@/components/ui/button";

export interface ColumnDef<T> {
  id: string;
  header: string;
  accessorKey?: keyof T;
  align?: "left" | "right" | "center";
  cell?: (item: T) => React.ReactNode;
  sortable?: boolean;
  defaultVisible?: boolean;
}

interface EnterpriseDataTableProps<T> {
  data: T[];
  columns: ColumnDef<T>[];
  keyExtractor: (item: T, index: number) => string | number;
  totalCount?: number;
  loading?: boolean;
  emptyMessage?: string;
  totalsFooter?: React.ReactNode;
  onRowClick?: (item: T) => void;
  defaultSortKey?: string;
  defaultSortDirection?: "asc" | "desc";
  enableSearch?: boolean;
  searchPlaceholder?: string;
  searchFilter?: (item: T, term: string) => boolean;
}

export function EnterpriseDataTable<T>({
  data,
  columns,
  keyExtractor,
  totalCount,
  loading = false,
  emptyMessage = "Nenhum dado encontrado para o período e filtros atuais.",
  totalsFooter,
  onRowClick,
  defaultSortKey,
  defaultSortDirection = "desc",
  enableSearch = false,
  searchPlaceholder = "Buscar registros...",
  searchFilter
}: EnterpriseDataTableProps<T>) {
  const [searchTerm, setSearchTerm] = useState("");
  const [sortKey, setSortKey] = useState<string | undefined>(defaultSortKey);
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">(defaultSortDirection);
  const [density, setDensity] = useState<"compact" | "comfortable">("compact");

  // Filtragem local
  const filteredData = React.useMemo(() => {
    if (!enableSearch || !searchTerm || !searchFilter) return data;
    return data.filter((item) => searchFilter(item, searchTerm.toLowerCase()));
  }, [data, searchTerm, enableSearch, searchFilter]);

  // Ordenação
  const sortedData = React.useMemo(() => {
    if (!sortKey) return filteredData;
    const col = columns.find((c) => c.id === sortKey);
    if (!col || !col.accessorKey) return filteredData;

    return [...filteredData].sort((a, b) => {
      const valA = a[col.accessorKey!];
      const valB = b[col.accessorKey!];

      if (valA == null) return sortDirection === "asc" ? -1 : 1;
      if (valB == null) return sortDirection === "asc" ? 1 : -1;

      if (typeof valA === "number" && typeof valB === "number") {
        return sortDirection === "asc" ? valA - valB : valB - valA;
      }

      return sortDirection === "asc"
        ? String(valA).localeCompare(String(valB))
        : String(valB).localeCompare(String(valA));
    });
  }, [filteredData, sortKey, sortDirection, columns]);

  const handleSort = (colId: string) => {
    if (sortKey === colId) {
      setSortDirection((prev) => (prev === "asc" ? "desc" : "asc"));
    } else {
      setSortKey(colId);
      setSortDirection("desc");
    }
  };

  const pyClass = density === "compact" ? "py-2 px-3" : "py-3 px-3";

  return (
    <div className="rounded-xl border border-border/80 bg-card/60 backdrop-blur-sm shadow-sm overflow-hidden flex flex-col">
      {/* Table Toolbar */}
      {enableSearch && (
        <div className="flex flex-wrap items-center justify-between gap-3 p-3 border-b border-border/70 bg-muted/20">
          <div className="relative flex-1 min-w-[200px] max-w-sm">
            <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-muted-foreground" />
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder={searchPlaceholder}
              className="h-8 w-full rounded-lg border border-border bg-background pl-8 pr-3 text-xs text-foreground focus:outline-none focus:ring-1 focus:ring-orange-500"
            />
          </div>

          <div className="flex items-center gap-2">
            <span className="text-[11px] text-muted-foreground">
              {sortedData.length} {sortedData.length === 1 ? "linha" : "linhas"}
            </span>

            <Button
              variant="ghost"
              size="sm"
              onClick={() => setDensity((d) => (d === "compact" ? "comfortable" : "compact"))}
              className="h-7 px-2 text-[11px] text-muted-foreground"
              title="Alternar densidade da tabela"
            >
              Densidade: {density === "compact" ? "Compacta" : "Ampla"}
            </Button>
          </div>
        </div>
      )}

      {/* Table Body */}
      <div className="overflow-x-auto w-full max-h-[600px] relative">
        <table className="w-full border-collapse text-left text-xs">
          <thead className="sticky top-0 z-10 backdrop-blur-md bg-muted/95 shadow-sm">
            <tr className="border-b border-border font-semibold text-muted-foreground uppercase tracking-wider text-[10px]">
              {columns.map((col) => (
                <th
                  key={col.id}
                  onClick={() => col.sortable && handleSort(col.id)}
                  className={`${pyClass} ${col.align === "right" ? "text-right" : col.align === "center" ? "text-center" : "text-left"} ${
                    col.sortable ? "cursor-pointer select-none hover:text-foreground" : ""
                  }`}
                >
                  <div className={`inline-flex items-center gap-1 ${col.align === "right" ? "justify-end w-full" : ""}`}>
                    <span>{col.header}</span>
                    {col.sortable && sortKey === col.id && (
                      <span className="text-orange-600 font-bold">
                        {sortDirection === "asc" ? "▲" : "▼"}
                      </span>
                    )}
                  </div>
                </th>
              ))}
            </tr>
          </thead>

          <tbody className="divide-y divide-border/60">
            {loading ? (
              Array.from({ length: 6 }).map((_, rIdx) => (
                <tr key={rIdx} className="animate-pulse">
                  {columns.map((c, cIdx) => (
                    <td key={cIdx} className={pyClass}>
                      <div className="h-4 bg-muted/60 rounded w-full max-w-[120px]" />
                    </td>
                  ))}
                </tr>
              ))
            ) : sortedData.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="py-12 text-center text-muted-foreground">
                  <p className="text-xs">{emptyMessage}</p>
                </td>
              </tr>
            ) : (
              sortedData.map((item, idx) => {
                const rowKey = keyExtractor(item, idx);
                return (
                  <tr
                    key={rowKey}
                    onClick={() => onRowClick && onRowClick(item)}
                    className={`transition-colors hover:bg-muted/30 ${
                      onRowClick ? "cursor-pointer hover:bg-orange-500/[0.04]" : ""
                    }`}
                  >
                    {columns.map((col) => {
                      const cellContent = col.cell
                        ? col.cell(item)
                        : col.accessorKey
                        ? String(item[col.accessorKey] ?? "-")
                        : null;

                      return (
                        <td
                          key={col.id}
                          className={`${pyClass} ${
                            col.align === "right"
                              ? "text-right font-mono tabular-nums"
                              : col.align === "center"
                              ? "text-center"
                              : "text-left"
                          }`}
                        >
                          {cellContent}
                        </td>
                      );
                    })}
                  </tr>
                );
              })
            )}
          </tbody>

          {totalsFooter && (
            <tfoot className="sticky bottom-0 z-10 bg-muted/95 backdrop-blur-md shadow-[0_-2px_6px_rgba(0,0,0,0.05)] dark:shadow-[0_-2px_6px_rgba(0,0,0,0.3)]">
              <tr className="border-t-2 border-border/90 font-bold text-foreground text-xs">
                {totalsFooter}
              </tr>
            </tfoot>
          )}
        </table>
      </div>
    </div>
  );
}
