"use client";

import type { RegistryPaginationProps } from "./registryTypes";
import { Button } from "@/components/ui/button";

export function RegistryPagination({
  page,
  pageSize,
  total,
  onPageChange
}: RegistryPaginationProps) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const canPrev = page > 1;
  const canNext = page < totalPages;

  const start = Math.max(1, page - 2);
  const end = Math.min(totalPages, page + 2);
  const pages: number[] = [];
  for (let i = start; i <= end; i++) pages.push(i);

  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div className="text-xs text-muted-foreground">
        Página <span className="font-medium text-foreground">{page}</span> de{" "}
        <span className="font-medium text-foreground">{totalPages}</span>
      </div>

      <div className="flex items-center gap-2">
        <Button size="sm" variant="outline" onClick={() => onPageChange(1)} disabled={!canPrev}>
          Primeiro
        </Button>
        <Button size="sm" variant="outline" onClick={() => onPageChange(page - 1)} disabled={!canPrev}>
          Anterior
        </Button>

        {pages.map((p) => (
          <Button
            key={p}
            size="sm"
            variant={p === page ? "default" : "outline"}
            onClick={() => onPageChange(p)}
          >
            {p}
          </Button>
        ))}

        <Button size="sm" variant="outline" onClick={() => onPageChange(page + 1)} disabled={!canNext}>
          Próxima
        </Button>
        <Button size="sm" variant="outline" onClick={() => onPageChange(totalPages)} disabled={!canNext}>
          Última
        </Button>
      </div>
    </div>
  );
}

