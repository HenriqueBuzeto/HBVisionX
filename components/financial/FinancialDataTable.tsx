"use client";

import React, { useState, useMemo, useCallback } from "react";
import { cn } from "@/lib/utils";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  SlidersHorizontal,
  ArrowUpDown,
  Download,
  Trash2,
  ListFilter
} from "lucide-react";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";

export interface ColumnDef<T> {
  id: string;
  header: string | React.ReactNode;
  cell: (row: T) => React.ReactNode;
  enableSorting?: boolean;
  sortingKey?: keyof T;
}

interface FinancialDataTableProps<T> {
  columns: ColumnDef<T>[];
  data: T[];
  searchKey?: keyof T;
  searchPlaceholder?: string;
  onRowClick?: (row: T) => void;
  selectedRowsActions?: (selected: T[]) => React.ReactNode;
  loading?: boolean;
  emptyStateMessage?: string;
}

function FinancialDataTableInner<T extends { id: string }>({
  columns,
  data,
  onRowClick,
  selectedRowsActions,
  loading,
  emptyStateMessage = "Nenhum registro encontrado."
}: FinancialDataTableProps<T>) {
  const [sorting, setSorting] = useState<{ key: keyof T; desc: boolean } | null>(null);
  const [visibleColumns, setVisibleColumns] = useState<Record<string, boolean>>(
    useMemo(() => columns.reduce((acc, col) => ({ ...acc, [col.id]: true }), {}), [columns])
  );
  
  const [selectedIds, setSelectedIds] = useState<Record<string, boolean>>({});
  const [pagination, setPagination] = useState({ page: 1, pageSize: 10 });
  const [density, setDensity] = useState<"compact" | "default" | "comfortable">("default");

  // Sorting Handler
  const handleSort = useCallback((key: keyof T) => {
    setSorting((prev) => {
      if (prev?.key === key) {
        if (prev.desc) return null;
        return { key, desc: true };
      }
      return { key, desc: false };
    });
  }, []);

  // Process data (Sorting)
  const processedData = useMemo(() => {
    let result = [...data];
    if (sorting) {
      const { key, desc } = sorting;
      result.sort((a, b) => {
        const valA = a[key];
        const valB = b[key];
        
        if (typeof valA === "number" && typeof valB === "number") {
          return desc ? valB - valA : valA - valB;
        }
        
        const strA = String(valA || "").toLowerCase();
        const strB = String(valB || "").toLowerCase();
        return desc ? strB.localeCompare(strA) : strA.localeCompare(strB);
      });
    }
    return result;
  }, [data, sorting]);

  // Paginated data slice
  const paginatedData = useMemo(() => {
    const start = (pagination.page - 1) * pagination.pageSize;
    return processedData.slice(start, start + pagination.pageSize);
  }, [processedData, pagination]);

  const totalPages = Math.ceil(processedData.length / pagination.pageSize);

  // Selection handlers
  const handleSelectAll = useCallback((checked: boolean) => {
    if (checked) {
      const pageIds = paginatedData.reduce((acc, row) => ({ ...acc, [row.id]: true }), {});
      setSelectedIds((prev) => ({ ...prev, ...pageIds }));
    } else {
      const pageIds = paginatedData.reduce((acc, row) => ({ ...acc, [row.id]: false }), {});
      setSelectedIds((prev) => ({ ...prev, ...pageIds }));
    }
  }, [paginatedData]);

  const handleSelectRow = useCallback((id: string, checked: boolean) => {
    setSelectedIds((prev) => ({ ...prev, [id]: checked }));
  }, []);

  const selectedRows = useMemo(() => {
    return data.filter((row) => selectedIds[row.id]);
  }, [data, selectedIds]);

  const isAllSelected = useMemo(() => {
    if (paginatedData.length === 0) return false;
    return paginatedData.every((row) => selectedIds[row.id]);
  }, [paginatedData, selectedIds]);

  const getDensityRowHeight = useCallback(() => {
    switch (density) {
      case "compact":
        return "h-9 py-1";
      case "comfortable":
        return "h-14 py-3";
      case "default":
      default:
        return "h-11 py-2";
    }
  }, [density]);

  return (
    <div className="space-y-4">
      {/* Table Control Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3 bg-muted/15 dark:bg-white/[0.01] p-3 rounded-xl border border-border/40 dark:border-white/[0.03]">
        <div className="flex items-center gap-2">
          {/* Density Selector */}
          <SelectDensity density={density} onChange={setDensity} />
          
          {/* Column Toggle */}
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                variant="outline"
                size="xs"
                aria-label="Selecionar colunas visíveis"
                className="h-8 gap-1.5 rounded-lg border-border dark:border-white/[0.08] focus-visible:ring-2 focus-visible:ring-primary"
              >
                <SlidersHorizontal className="h-3.5 w-3.5" />
                Colunas
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="rounded-xl border border-border bg-popover p-1.5 text-xs">
              {columns.map((col) => (
                <DropdownMenuCheckboxItem
                  key={col.id}
                  checked={visibleColumns[col.id]}
                  onCheckedChange={(checked) =>
                    setVisibleColumns((prev) => ({ ...prev, [col.id]: !!checked }))
                  }
                  className="rounded-lg cursor-pointer text-xs"
                >
                  {typeof col.header === "string" ? col.header : col.id}
                </DropdownMenuCheckboxItem>
              ))}
            </DropdownMenuContent>
          </DropdownMenu>
        </div>

        {/* Selected Rows Actions Bar */}
        {selectedRows.length > 0 && (
          <div className="flex items-center gap-2 bg-primary/10 dark:bg-primary/20 border border-primary/20 rounded-lg px-3 py-1 text-xs animate-fade-in" role="status" aria-live="polite">
            <span className="font-bold text-primary mr-2">{selectedRows.length} selecionados</span>
            {selectedRowsActions ? (
              selectedRowsActions(selectedRows)
            ) : (
              <div className="flex items-center gap-1.5">
                <Button variant="ghost" size="xs" className="h-7 gap-1 rounded-md text-primary" onClick={() => alert("Exportando seleção...")}>
                  <Download className="h-3 w-3" /> Exportar
                </Button>
                <Button variant="ghost" size="xs" className="h-7 gap-1 rounded-md text-destructive" onClick={() => alert("Apagando seleção...")}>
                  <Trash2 className="h-3 w-3" /> Excluir
                </Button>
              </div>
            )}
          </div>
        )}
      </div>

      {/* Main Table Grid */}
      <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card overflow-hidden shadow-sm">
        <div className="overflow-x-auto max-h-[500px]">
          <Table className="relative">
            <TableHeader className="bg-muted/30 dark:bg-white/[0.01] sticky top-0 z-10 shadow-[0_1px_0_0_rgba(0,0,0,0.05)] dark:shadow-[0_1px_0_0_rgba(255,255,255,0.02)]">
              <TableRow className="hover:bg-transparent">
                <TableHead className="w-12 text-center">
                  <Checkbox
                    checked={isAllSelected}
                    onCheckedChange={handleSelectAll}
                    aria-label="Selecionar todas as linhas da página"
                    className="rounded"
                  />
                </TableHead>
                {columns
                  .filter((col) => visibleColumns[col.id])
                  .map((col) => (
                    <TableHead key={col.id} className="text-xs font-bold text-muted-foreground uppercase tracking-wider py-3">
                      {col.enableSorting && col.sortingKey ? (
                        <button
                          onClick={() => handleSort(col.sortingKey!)}
                          aria-label={`Ordenar por ${typeof col.header === "string" ? col.header : col.id}`}
                          className="flex items-center gap-1.5 hover:text-foreground transition-colors font-bold focus-visible:ring-2 focus-visible:ring-primary rounded p-0.5"
                        >
                          {col.header}
                          <ArrowUpDown className="h-3 w-3 text-muted-foreground/60" />
                        </button>
                      ) : (
                        col.header
                      )}
                    </TableHead>
                  ))}
              </TableRow>
            </TableHeader>
            
            <TableBody>
              {loading ? (
                <TableRow>
                  <TableCell colSpan={columns.length + 1} className="h-36 text-center text-xs text-muted-foreground animate-pulse">
                    Carregando dados...
                  </TableCell>
                </TableRow>
              ) : paginatedData.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={columns.length + 1} className="h-36 text-center text-xs text-muted-foreground italic">
                    {emptyStateMessage}
                  </TableCell>
                </TableRow>
              ) : (
                paginatedData.map((row) => (
                  <TableRow
                    key={row.id}
                    onClick={() => onRowClick && onRowClick(row)}
                    className={cn(
                      "transition-colors border-b border-border/30 dark:border-white/[0.03] hover:bg-muted/20 dark:hover:bg-white/[0.01]",
                      onRowClick ? "cursor-pointer" : ""
                    )}
                  >
                    <TableCell className="text-center" onClick={(e) => e.stopPropagation()}>
                      <Checkbox
                        checked={!!selectedIds[row.id]}
                        onCheckedChange={(checked) => handleSelectRow(row.id, !!checked)}
                        aria-label={`Selecionar linha ${row.id}`}
                        className="rounded"
                      />
                    </TableCell>
                    {columns
                      .filter((col) => visibleColumns[col.id])
                      .map((col) => (
                        <TableCell key={col.id} className={cn("text-xs font-medium text-foreground/90", getDensityRowHeight())}>
                          {col.cell(row)}
                        </TableCell>
                      ))}
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </div>
      </div>

      {/* Pagination Controls */}
      {totalPages > 1 && (
        <div className="flex items-center justify-between gap-4 text-xs p-2">
          <div className="text-muted-foreground/75 font-medium select-none">
            Mostrando <span className="font-bold text-foreground">{(pagination.page - 1) * pagination.pageSize + 1}</span> a{" "}
            <span className="font-bold text-foreground">
              {Math.min(pagination.page * pagination.pageSize, processedData.length)}
            </span>{" "}
            de <span className="font-bold text-foreground">{processedData.length}</span> registros.
          </div>

          <div className="flex items-center gap-1">
            <Button
              variant="outline"
              size="icon-xs"
              onClick={() => setPagination((prev) => ({ ...prev, page: 1 }))}
              disabled={pagination.page === 1}
              aria-label="Primeira página"
              className="rounded-md border-border focus-visible:ring-2 focus-visible:ring-primary"
            >
              <ChevronsLeft className="h-3.5 w-3.5" />
            </Button>
            <Button
              variant="outline"
              size="icon-xs"
              onClick={() => setPagination((prev) => ({ ...prev, page: prev.page - 1 }))}
              disabled={pagination.page === 1}
              aria-label="Página anterior"
              className="rounded-md border-border focus-visible:ring-2 focus-visible:ring-primary"
            >
              <ChevronLeft className="h-3.5 w-3.5" />
            </Button>
            
            <span className="px-2.5 font-bold text-foreground tabular-nums select-none">
              {pagination.page} / {totalPages}
            </span>

            <Button
              variant="outline"
              size="icon-xs"
              onClick={() => setPagination((prev) => ({ ...prev, page: prev.page + 1 }))}
              disabled={pagination.page === totalPages}
              aria-label="Próxima página"
              className="rounded-md border-border focus-visible:ring-2 focus-visible:ring-primary"
            >
              <ChevronRight className="h-3.5 w-3.5" />
            </Button>
            <Button
              variant="outline"
              size="icon-xs"
              onClick={() => setPagination((prev) => ({ ...prev, page: totalPages }))}
              disabled={pagination.page === totalPages}
              aria-label="Última página"
              className="rounded-md border-border focus-visible:ring-2 focus-visible:ring-primary"
            >
              <ChevronsRight className="h-3.5 w-3.5" />
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}

export const FinancialDataTable = React.memo(FinancialDataTableInner) as <T extends { id: string }>(
  props: FinancialDataTableProps<T>
) => React.ReactElement;

const SelectDensity = React.memo(function SelectDensity({
  density,
  onChange
}: {
  density: "compact" | "default" | "comfortable";
  onChange: (density: "compact" | "default" | "comfortable") => void;
}) {
  const [open, setOpen] = useState(false);

  return (
    <div className="relative">
      <Button
        onClick={() => setOpen(!open)}
        variant="outline"
        size="xs"
        aria-label="Ajustar densidade das linhas da tabela"
        className="h-8 gap-1.5 rounded-lg border-border dark:border-white/[0.08]"
      >
        <ListFilter className="h-3.5 w-3.5" />
        Densidade
      </Button>

      {open && (
        <>
          <div className="fixed inset-0 z-30" onClick={() => setOpen(false)} />
          <div className="absolute left-0 mt-1.5 w-32 rounded-xl border border-border bg-popover p-1 shadow-2xl z-40 text-xs">
            {(["compact", "default", "comfortable"] as const).map((d) => (
              <button
                key={d}
                onClick={() => {
                  onChange(d);
                  setOpen(false);
                }}
                className={cn(
                  "w-full text-left px-2.5 py-1.5 rounded-lg hover:bg-muted text-foreground capitalize transition-colors focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none",
                  density === d ? "bg-primary/10 text-primary font-bold hover:bg-primary/15" : ""
                )}
              >
                {d === "compact" ? "Compacta" : d === "comfortable" ? "Espaçada" : "Padrão"}
              </button>
            ))}
          </div>
        </>
      )}
    </div>
  );
});
