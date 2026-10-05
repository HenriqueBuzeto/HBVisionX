import React, { useEffect, useState, useCallback } from "react";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { RefreshCw, ChevronLeft, ChevronRight, Activity } from "lucide-react";

export interface StockMovementItem {
  id: string;
  createdAt: string;
  branchId: string;
  branch?: { id: string; name: string };
  movementType: string;
  quantity: number;
  balanceAfter?: number;
  originReference?: string;
  documentNumber?: string;
  reason?: string;
  notes?: string;
  createdByName?: string;
}

export interface StockKardexTableProps {
  productId: string;
  branchId?: string;
  className?: string;
}

const MOVEMENT_LABELS: Record<string, { label: string; positive: boolean }> = {
  PURCHASE_ENTRY: { label: "Entrada por Compra", positive: true },
  ADJUSTMENT_IN: { label: "Ajuste (Entrada)", positive: true },
  TRANSFER_IN: { label: "Transferência (Entrada)", positive: true },
  RETURN_IN: { label: "Devolução de Cliente", positive: true },
  SALE_OUT: { label: "Saída por Venda (PDV/OS)", positive: false },
  ADJUSTMENT_OUT: { label: "Ajuste (Saída)", positive: false },
  TRANSFER_OUT: { label: "Transferência (Saída)", positive: false },
  DAMAGE_OUT: { label: "Perda / Avaria", positive: false },
  INTERNAL_USE: { label: "Consumo Interno", positive: false },
  ADJUSTMENT: { label: "Ajuste de Estoque", positive: true }
};

export const StockKardexTable: React.FC<StockKardexTableProps> = ({
  productId,
  branchId,
  className = ""
}) => {
  const [movements, setMovements] = useState<StockMovementItem[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage] = useState<number>(1);
  const [pageSize] = useState<number>(10);
  const [total, setTotal] = useState<number>(0);
  const [selectedType, setSelectedType] = useState<string>("ALL");

  const fetchMovements = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams({
        productId,
        page: String(page),
        pageSize: String(pageSize)
      });
      if (branchId && branchId !== "ALL") {
        params.set("branchId", branchId);
      }
      if (selectedType && selectedType !== "ALL") {
        params.set("movementType", selectedType);
      }

      const res = await fetch(`/api/stock/movements?${params.toString()}`);
      if (!res.ok) {
        throw new Error(`Erro ao carregar movimentações (${res.status})`);
      }
      const data = await res.json();
      setMovements(data.items || []);
      setTotal(data.total || 0);
    } catch (err: any) {
      setError(err?.message || "Falha ao carregar Kardex");
    } finally {
      setLoading(false);
    }
  }, [productId, branchId, selectedType, page, pageSize]);

  useEffect(() => {
    fetchMovements();
  }, [fetchMovements]);

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <div className={`space-y-3 ${className}`} data-testid="stock-kardex-table">
      {/* Kardex Header & Filters */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-border pb-3">
        <div className="flex items-center gap-2">
          <Activity className="h-4 w-4 text-primary" />
          <h4 className="text-xs font-bold uppercase tracking-wider text-foreground">
            Kardex / Ledger de Movimentações Físicas
          </h4>
        </div>

        <div className="flex items-center gap-2">
          <Select value={selectedType} onValueChange={(v) => { setSelectedType(v); setPage(1); }}>
            <SelectTrigger className="h-8 text-xs w-[180px]">
              <SelectValue placeholder="Tipo de Movimento" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="ALL">Todos os Tipos</SelectItem>
              <SelectItem value="SALE_OUT">Saída por Venda</SelectItem>
              <SelectItem value="PURCHASE_ENTRY">Entrada por Compra</SelectItem>
              <SelectItem value="ADJUSTMENT">Ajuste de Estoque</SelectItem>
              <SelectItem value="TRANSFER_IN">Transferência</SelectItem>
            </SelectContent>
          </Select>

          <Button
            variant="outline"
            size="sm"
            className="h-8 px-2.5 text-xs"
            onClick={fetchMovements}
            disabled={loading}
            title="Atualizar Kardex"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${loading ? "animate-spin" : ""}`} />
          </Button>
        </div>
      </div>

      {/* Table Content */}
      {loading ? (
        <div className="py-8 text-center text-xs text-muted-foreground animate-pulse">
          Carregando histórico do Ledger V2...
        </div>
      ) : error ? (
        <div className="rounded-xl border border-destructive/30 bg-destructive/10 p-4 text-center text-xs text-destructive">
          <p>{error}</p>
          <Button variant="outline" size="sm" className="mt-2 text-xs" onClick={fetchMovements}>
            Tentar novamente
          </Button>
        </div>
      ) : movements.length === 0 ? (
        <div className="rounded-xl border border-dashed border-border/80 bg-muted/20 py-8 text-center text-xs text-muted-foreground">
          Nenhuma movimentação física registrada no Ledger para este produto.
        </div>
      ) : (
        <div className="overflow-x-auto rounded-lg border border-border bg-card">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-border bg-muted/40 text-[11px] font-semibold text-muted-foreground uppercase">
              <tr>
                <th className="py-2.5 px-3">Data / Hora</th>
                <th className="py-2.5 px-3">Tipo / Motivo</th>
                <th className="py-2.5 px-3">Filial</th>
                <th className="py-2.5 px-3 text-right">Qtd. Movimentada</th>
                <th className="py-2.5 px-3">Documento / Ref.</th>
                <th className="py-2.5 px-3">Observações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border/60">
              {movements.map((m) => {
                const typeInfo = MOVEMENT_LABELS[m.movementType] || {
                  label: m.movementType,
                  positive: m.quantity >= 0
                };
                const isPositive = m.quantity > 0;
                return (
                  <tr key={m.id} className="hover:bg-muted/20 transition-colors">
                    <td className="py-2 px-3 font-mono text-[11px] text-foreground whitespace-nowrap">
                      {new Date(m.createdAt).toLocaleString("pt-BR")}
                    </td>
                    <td className="py-2 px-3">
                      <span className="font-medium text-foreground">{typeInfo.label}</span>
                    </td>
                    <td className="py-2 px-3 text-muted-foreground">
                      {m.branch?.name || "Matriz"}
                    </td>
                    <td className="py-2 px-3 text-right font-mono font-bold tabular-nums">
                      <span
                        className={
                          isPositive
                            ? "text-emerald-600 dark:text-emerald-400"
                            : "text-rose-600 dark:text-rose-400"
                        }
                      >
                        {isPositive ? `+${m.quantity}` : `${m.quantity}`} un
                      </span>
                    </td>
                    <td className="py-2 px-3 font-mono text-[11px] text-muted-foreground">
                      {m.documentNumber || m.originReference || "—"}
                    </td>
                    <td className="py-2 px-3 text-muted-foreground truncate max-w-[200px]" title={m.notes || ""}>
                      {m.notes || m.reason || "—"}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* Pagination Footer */}
      {total > pageSize ? (
        <div className="flex items-center justify-between pt-2 text-xs text-muted-foreground">
          <span>
            Mostrando <strong>{movements.length}</strong> de <strong>{total}</strong> movimentações
          </span>
          <div className="flex items-center gap-1">
            <Button
              variant="outline"
              size="sm"
              className="h-7 w-7 p-0"
              disabled={page <= 1 || loading}
              onClick={() => setPage((p) => Math.max(1, p - 1))}
            >
              <ChevronLeft className="h-3.5 w-3.5" />
            </Button>
            <span className="px-2 font-mono">
              {page} / {totalPages}
            </span>
            <Button
              variant="outline"
              size="sm"
              className="h-7 w-7 p-0"
              disabled={page >= totalPages || loading}
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
            >
              <ChevronRight className="h-3.5 w-3.5" />
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  );
};
