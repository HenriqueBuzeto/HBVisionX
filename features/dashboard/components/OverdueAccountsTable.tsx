"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import type { OverdueAccountRow } from "../indicators-types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

const statusConfig: Record<OverdueAccountRow["status"], { label: string; className: string }> = {
  vencida: {
    label: "Vencida",
    className: "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25"
  },
  vence_hoje: {
    label: "Vence hoje",
    className: "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25"
  }
};

const typeConfig: Record<OverdueAccountRow["type"], { label: string; className: string }> = {
  pagar: {
    label: "A pagar",
    className: "bg-slate-500/10 text-slate-700 border border-slate-500/15 dark:bg-white/[0.04] dark:text-zinc-200 dark:border-white/[0.10]"
  },
  receber: {
    label: "A receber",
    className: "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25"
  }
};

export function OverdueAccountsTable({ rows }: { rows: OverdueAccountRow[] }) {
  const columns: ColumnDef<OverdueAccountRow>[] = [
    {
      accessorKey: "supplierOrCustomer",
      header: "Pessoa/Origem",
      cell: ({ row }) => <span className="font-medium text-foreground">{row.original.supplierOrCustomer}</span>
    },
    {
      accessorKey: "type",
      header: "Tipo",
      cell: ({ row }) => {
        const cfg = typeConfig[row.original.type];
        return (
          <span className={cn("inline-flex items-center rounded-full px-2.5 py-1 text-xs font-semibold", cfg.className)}>
            {cfg.label}
          </span>
        );
      }
    },
    {
      accessorKey: "amount",
      header: "Valor",
      cell: ({ row }) => (
        <span className="tabular-nums font-semibold text-foreground">
          {row.original.amount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
        </span>
      )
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
    },
    {
      accessorKey: "dueDate",
      header: "Vencimento",
      cell: ({ row }) => (
        <span className="tabular-nums text-muted-foreground">
          {format(new Date(row.original.dueDate), "dd/MM/yyyy", { locale: ptBR })}
        </span>
      )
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
      transition={{ duration: 0.4, delay: 0.2, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200"
    >
      <div className="px-6 pt-6 pb-4">
        <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Financeiro</h3>
        <p className="mt-1 text-[13px] text-muted-foreground">Contas vencidas e com vencimento hoje.</p>
      </div>
      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <div className="overflow-x-auto">
          <Table className="min-w-[760px]">
            <TableHeader>
              {table.getHeaderGroups().map((headerGroup) => (
                <TableRow
                  key={headerGroup.id}
                  className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
                >
                  {headerGroup.headers.map((header) => {
                    const id = header.column.id;
                    const align = id === "amount" || id === "dueDate" ? "text-right" : "text-left";
                    return (
                      <TableHead
                        key={header.id}
                        className={cn(
                          "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                          align,
                          id === "supplierOrCustomer" && "min-w-[210px]",
                          id === "type" && "min-w-[120px]",
                          id === "status" && "min-w-[140px]",
                          id === "amount" && "min-w-[140px]",
                          id === "dueDate" && "min-w-[130px]"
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
                    const align = id === "amount" || id === "dueDate" ? "text-right" : "text-left";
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
