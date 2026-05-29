"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format, startOfDay, isBefore, isSameDay } from "date-fns";
import { ptBR } from "date-fns/locale";
import type { FinancialAccountRow } from "../financial-summary-types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

function dueBadge(dueAt: string) {
  const today = startOfDay(new Date());
  const d = startOfDay(new Date(dueAt));
  if (isBefore(d, today)) return { label: "Atrasado", className: "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25" };
  if (isSameDay(d, today)) return { label: "Hoje", className: "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25" };
  return { label: "No prazo", className: "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25" };
}

export function FinancialAccountsTable({
  title,
  subtitle,
  rows,
  tone
}: {
  title: string;
  subtitle?: string;
  rows: FinancialAccountRow[];
  tone: "receber" | "pagar";
}) {
  const columns: ColumnDef<FinancialAccountRow>[] = [
    {
      accessorKey: "title",
      header: "Título",
      cell: ({ row }) => (
        <div>
          <div className="font-medium text-foreground">{row.original.title}</div>
          <div className="mt-0.5 text-[12.5px] text-muted-foreground">{row.original.party}</div>
        </div>
      )
    },
    { accessorKey: "branch", header: "Filial" },
    { accessorKey: "responsible", header: "Resp." },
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
      accessorKey: "dueAt",
      header: "Vencimento",
      cell: ({ row }) => {
        const due = dueBadge(row.original.dueAt);
        return (
          <div className="flex items-center justify-end gap-2">
            <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", due.className)}>
              {due.label}
            </Badge>
            <span className="tabular-nums text-muted-foreground">
              {format(new Date(row.original.dueAt), "dd/MM", { locale: ptBR })}
            </span>
          </div>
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
      transition={{ duration: 0.4, delay: 0.25, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200"
    >
      <div className="px-6 pt-6 pb-4">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{title}</h3>
            {subtitle ? <p className="mt-1 text-[13px] text-muted-foreground">{subtitle}</p> : null}
          </div>
          <Badge
            variant="secondary"
            className={cn(
              "rounded-full px-2.5 py-1 text-[12px] font-semibold",
              tone === "receber"
                ? "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25"
                : "bg-rose-500/12 text-rose-700 border border-rose-500/20 dark:bg-rose-500/18 dark:text-rose-200 dark:border-rose-500/25"
            )}
          >
            {tone === "receber" ? "Receber" : "Pagar"}
          </Badge>
        </div>
      </div>

      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <div className="overflow-x-auto">
          <Table className="min-w-[880px]">
            <TableHeader>
              {table.getHeaderGroups().map((headerGroup) => (
                <TableRow
                  key={headerGroup.id}
                  className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
                >
                  {headerGroup.headers.map((header) => {
                    const id = header.column.id;
                    const align = id === "amount" || id === "dueAt" ? "text-right" : "text-left";
                    return (
                      <TableHead
                        key={header.id}
                        className={cn(
                          "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                          align,
                          id === "title" && "min-w-[260px]",
                          id === "branch" && "min-w-[120px]",
                          id === "responsible" && "min-w-[120px]",
                          id === "amount" && "min-w-[160px]",
                          id === "dueAt" && "min-w-[170px]"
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
              {table.getRowModel().rows.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={columns.length} className="px-5 py-10 text-center text-[13px] text-muted-foreground">
                    Sem lançamentos para os filtros selecionados.
                  </TableCell>
                </TableRow>
              ) : (
                table.getRowModel().rows.map((row) => (
                  <TableRow
                    key={row.id}
                    className="border-border/70 dark:border-white/[0.05] transition-colors duration-200 even:bg-[rgba(15,23,42,0.015)] dark:even:bg-white/[0.02] hover:bg-[rgba(249,115,22,0.05)] dark:hover:bg-white/[0.04]"
                  >
                    {row.getVisibleCells().map((cell) => {
                      const id = cell.column.id;
                      const align = id === "amount" || id === "dueAt" ? "text-right" : "text-left";
                      return (
                        <TableCell key={cell.id} className={cn("px-5 py-4 text-[14px]", align)}>
                          {flexRender(cell.column.columnDef.cell, cell.getContext())}
                        </TableCell>
                      );
                    })}
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </div>
      </div>
    </motion.div>
  );
}
