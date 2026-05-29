"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format, isBefore, isSameDay, startOfDay } from "date-fns";
import { ptBR } from "date-fns/locale";
import type { PendingOrderRow } from "../pending-orders-types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

const stageLabels: Record<PendingOrderRow["stage"], string> = {
  confirmacao: "Confirmação",
  laboratorio: "Laboratório",
  producao: "Produção",
  transporte: "Transporte",
  pronto_retirada: "Pronto p/ retirada"
};

function priorityBadge(priority: PendingOrderRow["priority"]) {
  if (priority === "high") return "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25";
  if (priority === "medium") return "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25";
  return "bg-slate-500/10 text-slate-700 border border-slate-500/15 dark:bg-white/[0.04] dark:text-zinc-200 dark:border-white/[0.10]";
}

function dueBadge(expectedAt: string) {
  const today = startOfDay(new Date());
  const date = new Date(expectedAt);
  if (isBefore(date, today)) return { label: "Atrasado", className: "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25" };
  if (isSameDay(date, today)) return { label: "Hoje", className: "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25" };
  return { label: "No prazo", className: "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25" };
}

export function PendingOrdersTable({ rows }: { rows: PendingOrderRow[] }) {
  const columns: ColumnDef<PendingOrderRow>[] = [
    {
      accessorKey: "code",
      header: "Pedido",
      cell: ({ row }) => <span className="font-semibold text-foreground tabular-nums">{row.original.code}</span>
    },
    {
      accessorKey: "customer",
      header: "Cliente",
      cell: ({ row }) => <span className="font-medium text-foreground">{row.original.customer}</span>
    },
    { accessorKey: "branch", header: "Filial" },
    { accessorKey: "responsible", header: "Responsável" },
    {
      accessorKey: "stage",
      header: "Etapa",
      cell: ({ row }) => (
        <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
          {stageLabels[row.original.stage]}
        </span>
      )
    },
    {
      accessorKey: "priority",
      header: "Prioridade",
      cell: ({ row }) => (
        <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", priorityBadge(row.original.priority))}>
          {row.original.priority === "high" ? "Alta" : row.original.priority === "medium" ? "Média" : "Baixa"}
        </Badge>
      )
    },
    {
      accessorKey: "expectedAt",
      header: "Prazo",
      cell: ({ row }) => {
        const due = dueBadge(row.original.expectedAt);
        return (
          <div className="flex items-center justify-end gap-2">
            <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", due.className)}>
              {due.label}
            </Badge>
            <span className="tabular-nums text-muted-foreground">
              {format(new Date(row.original.expectedAt), "dd/MM", { locale: ptBR })}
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
        <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Lista de pendências</h3>
        <p className="mt-1 text-[13px] text-muted-foreground">Pedidos em aberto por etapa, prioridade e prazo.</p>
      </div>
      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <div className="overflow-x-auto">
          <Table className="min-w-[920px]">
            <TableHeader>
              {table.getHeaderGroups().map((headerGroup) => (
                <TableRow
                  key={headerGroup.id}
                  className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
                >
                  {headerGroup.headers.map((header) => {
                    const id = header.column.id;
                    const align = id === "expectedAt" ? "text-right" : "text-left";
                    return (
                      <TableHead
                        key={header.id}
                        className={cn(
                          "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                          align,
                          id === "code" && "min-w-[120px]",
                          id === "customer" && "min-w-[180px]",
                          id === "branch" && "min-w-[120px]",
                          id === "responsible" && "min-w-[140px]",
                          id === "stage" && "min-w-[170px]",
                          id === "priority" && "min-w-[140px]",
                          id === "expectedAt" && "min-w-[160px]"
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
                    const align = id === "expectedAt" ? "text-right" : "text-left";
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
