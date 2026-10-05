"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  useReactTable
} from "@tanstack/react-table";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import {
  MoreHorizontal,
  Eye,
  Pencil,
  History,
  UserX
} from "lucide-react";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";
import type { RegistryRecord } from "@/features/registry/adapters";
import type { ClienteData } from "@/features/registry/entities/clientes/types";
import {
  CustomerStatusBadge,
  CustomerTipoBadge,
  CustomerConvenioChip
} from "./CustomerStatusBadge";

function formatCpfCnpj(digits: string) {
  const d = digits.replace(/\D/g, "");
  if (d.length === 11) {
    return d.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, "$1.$2.$3-$4");
  }
  if (d.length === 14) {
    return d.replace(/(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})/, "$1.$2.$3/$4-$5");
  }
  return digits;
}

function formatPhone(digits: string) {
  const d = digits.replace(/\D/g, "");
  if (d.length === 10) return d.replace(/(\d{2})(\d{4})(\d{4})/, "($1) $2-$3");
  if (d.length === 11) return d.replace(/(\d{2})(\d{5})(\d{4})/, "($1) $2-$3");
  return digits;
}

function formatClienteDesde(iso: string) {
  const year = new Date(iso).getFullYear();
  return `cliente desde ${year}`;
}

type CustomersTableProps = {
  data: RegistryRecord<ClienteData>[];
  onRowClick?: (row: RegistryRecord<ClienteData>) => void;
  onEdit?: (row: RegistryRecord<ClienteData>) => void;
  onView?: (row: RegistryRecord<ClienteData>) => void;
  onDelete?: (row: RegistryRecord<ClienteData>) => void;
  canDelete?: boolean;
};

export function CustomersTable({
  data,
  onRowClick,
  onEdit,
  onView,
  onDelete,
  canDelete = false
}: CustomersTableProps) {
  const columns: ColumnDef<RegistryRecord<ClienteData>>[] = [
    {
      accessorKey: "data",
      header: "Cliente",
      cell: ({ row }) => {
        const r = row.original;
        const d = r.data;
        const year = new Date(r.createdAt).getFullYear();
        return (
          <div className="w-full min-w-0">
            <p className="truncate font-semibold text-[#0f172a] dark:text-zinc-100 leading-snug">{d.name}</p>
            <p className="mt-2 truncate text-[12.5px] leading-snug text-slate-400 dark:text-muted-foreground/80">
              {formatClienteDesde(r.createdAt)}
            </p>
          </div>
        );
      }
    },
    {
      accessorKey: "data.document",
      header: "Documento",
      cell: ({ row }) => (
        <span className="block truncate text-[13px] tabular-nums text-slate-500 dark:text-muted-foreground">
          {formatCpfCnpj(row.original.data.document)}
        </span>
      )
    },
    {
      accessorKey: "data.contact.phone",
      header: "Telefone",
      cell: ({ row }) => (
        <span className="block truncate text-[13px] tabular-nums text-slate-600 dark:text-zinc-100">
          {formatPhone(row.original.data.contact.phone)}
        </span>
      )
    },
    {
      accessorKey: "data.address",
      header: "Cidade / UF",
      cell: ({ row }) => (
        <span className="block truncate text-[13px] text-slate-500 dark:text-muted-foreground">
          {row.original.data.address.city} / {row.original.data.address.state}
        </span>
      )
    },
    {
      accessorKey: "data.lastPurchase",
      header: "Última compra",
      cell: ({ row }) => {
        const lp = row.original.data.lastPurchase;
        if (!lp) return <span className="text-muted-foreground/70">—</span>;
        return (
          <span className="text-[13px] font-medium text-slate-700 dark:text-zinc-100">
            {format(new Date(lp), "dd/MM/yyyy", { locale: ptBR })}
          </span>
        );
      }
    },
    {
      accessorKey: "status",
      header: "Status",
      cell: ({ row }) => (
        <CustomerStatusBadge status={row.original.status as "active" | "inactive" | "blocked"} />
      )
    },
    {
      accessorKey: "data.tipo",
      header: "Tipo",
      cell: ({ row }) => (
        <CustomerTipoBadge tipo={row.original.data.tipo} />
      )
    },
    {
      accessorKey: "data.convenio",
      header: "Convênio",
      cell: ({ row }) => (
        <div className="w-full min-w-0 truncate">
          <CustomerConvenioChip convenio={row.original.data.convenio} />
        </div>
      )
    },
    {
      id: "actions",
      header: () => <span className="sr-only">Ações</span>,
      cell: ({ row }) => {
        const r = row.original;
        return (
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                variant="ghost"
                size="icon"
                className="h-8 w-8 rounded-lg"
                onClick={(e) => e.stopPropagation()}
              >
                <MoreHorizontal className="h-4 w-4" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end" className="w-44">
              <DropdownMenuItem
                onClick={(e) => {
                  e.stopPropagation();
                  (onView ?? onRowClick)?.(r);
                }}
              >
                <Eye className="h-4 w-4 mr-2" />
                Visualizar
              </DropdownMenuItem>
              <DropdownMenuItem
                onClick={(e) => {
                  e.stopPropagation();
                  onEdit?.(r);
                }}
              >
                <Pencil className="h-4 w-4 mr-2" />
                Editar
              </DropdownMenuItem>
              <DropdownMenuItem>
                <History className="h-4 w-4 mr-2" />
                Histórico
              </DropdownMenuItem>
              {canDelete && onDelete ? (
                <>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem
                    variant="destructive"
                    onClick={(e) => {
                      e.stopPropagation();
                      onDelete(r);
                    }}
                  >
                    <UserX className="h-4 w-4 mr-2" />
                    Excluir
                  </DropdownMenuItem>
                </>
              ) : null}
            </DropdownMenuContent>
          </DropdownMenu>
        );
      }
    }
  ];

  const table = useReactTable({
    data,
    columns,
    getCoreRowModel: getCoreRowModel()
  });

  return (
    <motion.div
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, delay: 0.15, ease: [0.25, 0.46, 0.45, 0.94] }}
      className={cn(
        "overflow-hidden",
        "rounded-[20px]",
        "border border-black/[0.05] dark:border-white/[0.06]",
        "bg-white dark:bg-white/[0.02]",
        "shadow-[0_1px_2px_rgba(15,23,42,0.03),0_10px_30px_rgba(15,23,42,0.04)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]"
      )}
    >
      <div className="overflow-x-auto">
        <Table className="table-fixed w-full min-w-[980px]">
          <colgroup>
            <col style={{ width: "220px" }} />
            <col style={{ width: "140px" }} />
            <col style={{ width: "120px" }} />
            <col style={{ width: "140px" }} />
            <col style={{ width: "120px" }} />
            <col style={{ width: "96px" }} />
            <col style={{ width: "80px" }} />
            <col style={{ width: "120px" }} />
            <col style={{ width: "56px" }} />
          </colgroup>
          <TableHeader>
            {table.getHeaderGroups().map((headerGroup) => (
              <TableRow
                key={headerGroup.id}
                className="border-border/70 hover:bg-transparent dark:border-white/[0.06] bg-[#fbfbfc] dark:bg-white/[0.03]"
              >
                {headerGroup.headers.map((header) => (
                  <TableHead
                    key={header.id}
                    className={cn(
                      "h-12 px-5 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/80",
                      header.column.id === "actions" && "text-right"
                    )}
                  >
                    {header.isPlaceholder
                      ? null
                      : flexRender(
                          header.column.columnDef.header,
                          header.getContext()
                        )}
                  </TableHead>
                ))}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {table.getRowModel().rows.map((row) => (
              <TableRow
                key={row.id}
                onClick={() => onRowClick?.(row.original)}
                className={cn(
                  "border-border/70 dark:border-white/[0.05] transition-colors duration-200",
                  onRowClick ? "cursor-pointer" : "cursor-default",
                  "even:bg-[rgba(15,23,42,0.015)] dark:even:bg-white/[0.02]",
                  "hover:bg-[rgba(249,115,22,0.05)] dark:hover:bg-white/[0.04]"
                )}
              >
                {row.getVisibleCells().map((cell) => (
                  <TableCell
                    key={cell.id}
                    className={cn(
                      "px-5 py-5 text-[14px]",
                      cell.column.id !== "actions" && "truncate",
                      cell.column.id === "actions" && "text-right"
                    )}
                    onClick={(e) => cell.column.id === "actions" && e.stopPropagation()}
                  >
                    {flexRender(
                      cell.column.columnDef.cell,
                      cell.getContext()
                    )}
                  </TableCell>
                ))}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
    </motion.div>
  );
}
