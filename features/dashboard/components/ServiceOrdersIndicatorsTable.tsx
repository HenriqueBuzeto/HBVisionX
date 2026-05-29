"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import type { ServiceOrderRow } from "../indicators-types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

const stageConfig: Record<ServiceOrderRow["stage"], { label: string; className: string }> = {
  aberta: {
    label: "Aberta",
    className: "bg-slate-500/10 text-slate-700 border border-slate-500/15 dark:bg-white/[0.04] dark:text-zinc-200 dark:border-white/[0.10]"
  },
  em_producao: {
    label: "Em produção",
    className: "bg-sky-500/12 text-sky-700 border border-sky-500/20 dark:bg-sky-500/18 dark:text-sky-200 dark:border-sky-500/25"
  },
  em_transporte: {
    label: "Transporte",
    className: "bg-indigo-500/12 text-indigo-700 border border-indigo-500/20 dark:bg-indigo-500/18 dark:text-indigo-200 dark:border-indigo-500/25"
  },
  pronta: {
    label: "Pronta",
    className: "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25"
  },
  atrasada: {
    label: "Atrasada",
    className: "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25"
  }
};

export function ServiceOrdersIndicatorsTable({ rows }: { rows: ServiceOrderRow[] }) {
  const columns: ColumnDef<ServiceOrderRow>[] = [
    {
      accessorKey: "code",
      header: "OS",
      cell: ({ row }) => <span className="font-semibold text-foreground tabular-nums">{row.original.code}</span>
    },
    {
      accessorKey: "customer",
      header: "Cliente",
      cell: ({ row }) => <span className="font-medium text-foreground">{row.original.customer}</span>
    },
    { accessorKey: "lab", header: "Laboratório" },
    {
      accessorKey: "stage",
      header: "Etapa",
      cell: ({ row }) => {
        const cfg = stageConfig[row.original.stage];
        return (
          <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", cfg.className)}>
            {cfg.label}
          </Badge>
        );
      }
    },
    {
      accessorKey: "promisedAt",
      header: "Previsão",
      cell: ({ row }) => (
        <span className="tabular-nums text-muted-foreground">
          {format(new Date(row.original.promisedAt), "dd/MM/yyyy", { locale: ptBR })}
        </span>
      )
    },
    {
      accessorKey: "daysLate",
      header: "Atraso",
      cell: ({ row }) => {
        const days = row.original.daysLate;
        if (days == null) return <span className="text-muted-foreground">-</span>;
        return <span className="tabular-nums font-semibold text-foreground">{days}d</span>;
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
        <h3 className="text-[15px] font-semibold tracking-tight text-foreground">OS & Laboratório</h3>
        <p className="mt-1 text-[13px] text-muted-foreground">Acompanhe etapas e atrasos críticos.</p>
      </div>
      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <div className="overflow-x-auto">
          <Table className="min-w-[840px]">
            <TableHeader>
              {table.getHeaderGroups().map((headerGroup) => (
                <TableRow
                  key={headerGroup.id}
                  className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
                >
                  {headerGroup.headers.map((header) => {
                    const id = header.column.id;
                    const align = id === "promisedAt" || id === "daysLate" ? "text-right" : "text-left";
                    return (
                      <TableHead
                        key={header.id}
                        className={cn(
                          "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                          align,
                          id === "code" && "min-w-[120px]",
                          id === "customer" && "min-w-[180px]",
                          id === "lab" && "min-w-[140px]",
                          id === "stage" && "min-w-[140px]",
                          id === "promisedAt" && "min-w-[120px]",
                          id === "daysLate" && "min-w-[90px]"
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
                    const align = id === "promisedAt" || id === "daysLate" ? "text-right" : "text-left";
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
