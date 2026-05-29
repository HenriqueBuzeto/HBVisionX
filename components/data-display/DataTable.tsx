import { ReactNode } from "react";
import { EmptyState } from "@/components/feedback/EmptyState";
import { LoadingState } from "@/components/feedback/LoadingState";

export type DataTableColumn<T> = {
  key: keyof T | string;
  header: string;
  render?: (row: T) => ReactNode;
};

type DataTableProps<T> = {
  columns: DataTableColumn<T>[];
  data: T[] | undefined;
  isLoading?: boolean;
  emptyMessage?: string;
  getRowClassName?: (row: T) => string;
  onRowClick?: (row: T) => void;
};

export function DataTable<T>({
  columns,
  data,
  isLoading,
  emptyMessage,
  getRowClassName,
  onRowClick
}: DataTableProps<T>) {
  if (isLoading) {
    return <LoadingState message="Carregando registros..." />;
  }

  if (!data || data.length === 0) {
    return (
      <EmptyState
        title="Nenhum registro encontrado"
        description={emptyMessage ?? "Ajuste os filtros ou cadastre um novo registro."}
      />
    );
  }

  return (
    <div className="overflow-hidden rounded-xl border border-border/80 bg-card shadow-card dark:shadow-card-dark">
      <table className="w-full table-auto text-left text-sm">
        <thead className="bg-muted/50 dark:bg-muted/30">
          <tr>
            {columns.map((column) => (
              <th key={String(column.key)} className="px-4 py-2 font-medium">
                {column.header}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {data.map((row, rowIndex) => (
            <tr
              key={rowIndex}
              className={
                "border-t border-border/50 transition-colors hover:bg-muted/40 dark:hover:bg-muted/20 " +
                (getRowClassName ? getRowClassName(row) : "") +
                (onRowClick ? " cursor-pointer" : "")
              }
              onClick={
                onRowClick
                  ? (e) => {
                      const el = e.target as HTMLElement | null
                      if (el?.closest("button, a, input, textarea, select, [role='button']")) return
                      onRowClick(row)
                    }
                  : undefined
              }
            >
              {columns.map((column) => (
                <td key={String(column.key)} className="px-4 py-2 align-middle">
                  {column.render
                    ? column.render(row)
                    : (row as any)[column.key as string]}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

