"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import type { RecentSale } from "../types";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

const statusConfig: Record<RecentSale["status"], { variant: "default" | "secondary" | "destructive"; label: string }> = {
  concluida: { variant: "default", label: "Concluída" },
  pendente: { variant: "secondary", label: "Pendente" },
  cancelada: { variant: "destructive", label: "Cancelada" }
};

function fmtPaymentMethod(value: string) {
  const v = (value ?? "").trim();
  const lower = v.toLowerCase();
  if (lower === "card" || lower === "credit" || lower === "debit" || lower === "cartao" || lower === "cartão") return "Cartão";
  if (lower === "cash" || lower === "dinheiro") return "Dinheiro";
  if (lower === "pix") return "Pix";
  if (lower === "transfer" || lower === "transferencia" || lower === "transferência") return "Transferência";
  if (lower === "boleto") return "Boleto";
  return v;
}

export function RecentSalesTable({ rows }: { rows: RecentSale[] }) {
  const columns: ColumnDef<RecentSale>[] = [
    {
      accessorKey: "customer",
      header: "Cliente",
      cell: ({ row }) => <span className="block truncate font-medium text-foreground">{row.original.customer}</span>
    },
    {
      accessorKey: "seller",
      header: "Vendedor",
      cell: ({ row }) => <span className="block truncate">{row.original.seller}</span>
    },
    {
      accessorKey: "branch",
      header: "Filial",
      cell: ({ row }) => <span className="block truncate">{row.original.branch}</span>
    },
    {
      accessorKey: "amount",
      header: "Valor",
      cell: ({ row }) =>
        (
          <span className="tabular-nums font-semibold text-foreground">
            {row.original.amount.toLocaleString("pt-BR", {
              style: "currency",
              currency: "BRL"
            })}
          </span>
        )
    },
    {
      accessorKey: "paymentMethod",
      header: "Pagamento",
      cell: ({ row }) => (
        <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
          <span className="max-w-[120px] truncate">{fmtPaymentMethod(row.original.paymentMethod)}</span>
        </span>
      )
    },
    {
      accessorKey: "status",
      header: "Status",
      cell: ({ row }) => {
        const cfg = statusConfig[row.original.status];
        return (
          <Badge
            variant={cfg.variant}
            className={cn(
              "rounded-full px-2.5 py-1 text-[12px] font-semibold",
              cfg.variant === "default" && "bg-emerald-500/15 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/20 dark:text-emerald-200 dark:border-emerald-500/25",
              cfg.variant === "secondary" && "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25",
              cfg.variant === "destructive" && "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25"
            )}
          >
            {cfg.label}
          </Badge>
        );
      }
    },
    {
      accessorKey: "createdAt",
      header: "Data",
      cell: ({ row }) => (
        <span className="tabular-nums text-muted-foreground">
          {format(new Date(row.original.createdAt), "dd/MM/yyyy", { locale: ptBR })}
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
      transition={{ duration: 0.4, delay: 0.25, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200"
    >
      <div className="px-6 pt-6 pb-4">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Últimas Vendas</h3>
            <p className="mt-1 text-[13px] text-muted-foreground">Acompanhe as movimentações mais recentes do caixa.</p>
          </div>
        </div>
      </div>
      <div className="mx-6 mb-6 overflow-hidden rounded-[18px] border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.02] shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
        <Table className="w-full table-fixed">
          <TableHeader>
            {table.getHeaderGroups().map((headerGroup) => (
              <TableRow
                key={headerGroup.id}
                className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
              >
                {headerGroup.headers.map((header) => {
                  const id = header.column.id;
                  const align = id === "amount" || id === "createdAt" ? "text-right" : "text-left";
                  return (
                    <TableHead
                      key={header.id}
                      className={cn(
                        "h-12 px-4 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                        align,
                        id === "customer" && "w-[24%]",
                        id === "seller" && "w-[14%]",
                        id === "branch" && "w-[14%]",
                        id === "amount" && "w-[10%]",
                        id === "paymentMethod" && "w-[14%]",
                        id === "status" && "w-[14%]",
                        id === "createdAt" && "w-[10%]"
                      )}
                    >
                      <span className="block truncate">
                        {header.isPlaceholder
                          ? null
                          : flexRender(header.column.columnDef.header, header.getContext())}
                      </span>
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
                  const align = id === "amount" || id === "createdAt" ? "text-right" : "text-left";
                  return (
                    <TableCell key={cell.id} className={cn("px-4 py-4 text-[14px]", align)}>
                      {flexRender(cell.column.columnDef.cell, cell.getContext())}
                    </TableCell>
                  );
                })}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
    </motion.div>
  );
}
