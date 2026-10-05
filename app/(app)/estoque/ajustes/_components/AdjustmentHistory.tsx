"use client";

import { useState } from "react";
import { format } from "date-fns";
import { Search } from "lucide-react";

import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Button } from "@/components/ui/button";

import { useStockAdjustments } from "@/hooks/useStockAdjustments";

export function AdjustmentHistory() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  // Em um cenário real, poderíamos ter debouncing no search e passá-lo para os filtros do hook
  // Mas para simplificar a paginação, vamos focar no estado do TanStack Query

  const { data, isLoading, isError, refetch } = useStockAdjustments({
    page,
    pageSize: 20
  });

  if (isError) {
    return (
      <div className="p-8 text-center space-y-4">
        <p className="text-red-500">Erro ao carregar o histórico de ajustes.</p>
        <Button variant="outline" onClick={() => refetch()}>Tentar Novamente</Button>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div className="relative w-full max-w-sm">
          <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
          <Input 
            type="search" 
            placeholder="Buscar por produto, filial ou motivo..." 
            className="pl-8" 
            value={search}
            onChange={e => setSearch(e.target.value)}
          />
        </div>
      </div>

      <div className="rounded-md border">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Data</TableHead>
              <TableHead>Produto</TableHead>
              <TableHead>Filial / Depósito</TableHead>
              <TableHead className="text-right">Anterior</TableHead>
              <TableHead className="text-right">Novo</TableHead>
              <TableHead className="text-right">Diferença</TableHead>
              <TableHead>Motivo</TableHead>
              <TableHead>Responsável</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              Array.from({ length: 5 }).map((_, i) => (
                <TableRow key={i}>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-48" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32" /></TableCell>
                </TableRow>
              ))
            ) : data?.items?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} className="h-24 text-center text-muted-foreground">
                  Nenhum ajuste registrado.
                </TableCell>
              </TableRow>
            ) : (
              data?.items.map((row) => (
                <TableRow key={row.id}>
                  <TableCell className="whitespace-nowrap">
                    {format(new Date(row.createdAt), "dd/MM/yyyy HH:mm")}
                  </TableCell>
                  <TableCell>
                    <div className="font-medium">{row.productName}</div>
                    {row.sku && <div className="text-xs text-muted-foreground">SKU: {row.sku}</div>}
                  </TableCell>
                  <TableCell>
                    {row.branchName || row.branchId}
                  </TableCell>
                  <TableCell className="text-right text-muted-foreground">
                    {row.physicalBefore}
                  </TableCell>
                  <TableCell className="text-right font-medium">
                    {row.physicalAfter}
                  </TableCell>
                  <TableCell className="text-right">
                    <Badge variant={row.physicalDelta === 0 ? "outline" : (row.physicalDelta > 0 ? "default" : "destructive")}>
                      {row.physicalDelta > 0 ? "+" : ""}{row.physicalDelta}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <span className="text-sm">{row.reason}</span>
                  </TableCell>
                  <TableCell className="text-sm text-muted-foreground">
                    {row.createdByName || "Sistema"}
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </div>
      
      {/* Paginação Simples */}
      {data && data.total > data.pageSize && (
        <div className="flex items-center justify-end space-x-2 py-4">
          <Button
            variant="outline"
            size="sm"
            onClick={() => setPage(p => Math.max(1, p - 1))}
            disabled={page === 1}
          >
            Anterior
          </Button>
          <div className="text-sm text-muted-foreground">
            Página {page} de {Math.ceil(data.total / data.pageSize)}
          </div>
          <Button
            variant="outline"
            size="sm"
            onClick={() => setPage(p => p + 1)}
            disabled={page >= Math.ceil(data.total / data.pageSize)}
          >
            Próxima
          </Button>
        </div>
      )}
    </div>
  );
}
