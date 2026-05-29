"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import type { CriticalStockRow } from "../indicators-types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

const statusConfig: Record<CriticalStockRow["status"], { label: string; className: string }> = {
  critico: {
    label: "Crítico",
    className: "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25"
  },
  zerado: {
    label: "Zerado",
    className: "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25"
  }
};

export function CriticalStockTable({ rows }: { rows: CriticalStockRow[] }) {
  const columns: ColumnDef<CriticalStockRow>[] = [
    {
      accessorKey: "sku",
      header: "SKU",
      cell: ({ row }) => <span className="font-semibold text-foreground tabular-nums">{row.original.sku}</span>
    },
    {
      accessorKey: "product",
      header: "Produto",
      cell: ({ row }) => <span className="font-medium text-foreground">{row.original.product}</span>
    },
    { accessorKey: "location", header: "Local" },
    {
      accessorKey: "onHand",
      header: "Saldo",
      cell: ({ row }) => <span className="tabular-nums font-semibold text-foreground">{row.original.onHand}</span>
    },
    {
      accessorKey: "min",
      header: "Mín.",
      cell: ({ row }) => <span className="tabular-nums text-muted-foreground">{row.original.min}</span>
    },
    {
      accessorKey: "status",
      header: "Status",
      cell: ({ row }) => {
        const cfg = statusConfig[row.original.status];
        return (
          <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", cfg.className)}>
            {cfg.label}
          </Badge>
        );
      }
    }
  ];

  const table = useReactTable({
    data: rows,
    columns,
    getCoreRowModel: getCoreRowModel()
  });

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: 0.3, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200"
    >
      <div className="px-6 pt-6 pb-4">
        <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Estoque</h3>
        <p className="mt-1 text-[13px] text-muted-foreground">Itens críticos e zerados por filial.</p>
      </div>
      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <div className="overflow-x-auto">
          <Table className="min-w-[820px]">
            <TableHeader>
              {table.getHeaderGroups().map((headerGroup) => (
                <TableRow
                  key={headerGroup.id}
                  className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
                >
                  {headerGroup.headers.map((header) => {
                    const id = header.column.id;
                    const align = id === "onHand" || id === "min" ? "text-right" : "text-left";
                    return (
                      <TableHead
                        key={header.id}
                        className={cn(
                          "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                          align,
                          id === "sku" && "min-w-[110px]",
                          id === "product" && "min-w-[220px]",
                          id === "location" && "min-w-[130px]",
                          id === "status" && "min-w-[120px]",
                          id === "onHand" && "min-w-[90px]",
                          id === "min" && "min-w-[90px]"
                        )}
                      >
                        {header.isPlaceholder ? null : flexRender(header.column.columnDef.header, header.getContext())}
                      </TableHead>
                    );
                  })}
                </TableRow>
              ))}
            </TableHeader>
            <TableBody>
              {table.getRowModel().rows.map((row) => (
                <TableRow
                  key={row.id}
                  className="border-border/70 dark:border-white/[0.05] transition-colors duration-200 even:bg-[rgba(15,23,42,0.015)] dark:even:bg-white/[0.02] hover:bg-[rgba(249,115,22,0.05)] dark:hover:bg-white/[0.04]"
                >
                  {row.getVisibleCells().map((cell) => {
                    const id = cell.column.id;
                    const align = id === "onHand" || id === "min" ? "text-right" : "text-left";
                    return (
                      <TableCell key={cell.id} className={cn("px-5 py-4 text-[14px]", align)}>
                        {flexRender(cell.column.columnDef.cell, cell.getContext())}
                      </TableCell>
                    );
                  })}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      </div>
    </motion.div>
  );
}
