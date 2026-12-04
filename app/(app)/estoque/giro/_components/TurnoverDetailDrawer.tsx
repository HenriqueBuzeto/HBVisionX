"use client";

import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { TurnoverItem, useTurnoverDetail } from "@/hooks/useStockTurnover";
import { 
  Building2, 
  TrendingUp, 
  DollarSign, 
  Clock, 
  BarChart3, 
  Info,
  Calendar,
  Layers
} from "lucide-react";
import { Skeleton } from "@/components/ui/skeleton";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: TurnoverItem | null;
  periodDays?: number;
  abcCriterion?: string;
}

export function TurnoverDetailDrawer({
  open,
  onOpenChange,
  item,
  periodDays = 30,
  abcCriterion = "REVENUE",
}: Props) {
  const turnoverDetailQuery = useTurnoverDetail(
    item?.productId,
    item?.branchId,
    periodDays,
    abcCriterion
  );

  const detail = turnoverDetailQuery?.data;
  const isLoading = turnoverDetailQuery?.isLoading ?? false;

  if (!item) return null;

  const currentItem = detail?.item || item;

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent className="w-full sm:max-w-2xl overflow-y-auto p-6 space-y-6">
        <SheetHeader className="border-b pb-4">
          <div className="flex items-center justify-between">
            <Badge variant="outline" className="text-xs uppercase font-mono">
              {currentItem.sku || "SKU NÃO INFORMADO"}
            </Badge>
            <div className="flex items-center gap-2">
              <Badge
                variant="outline"
                className={
                  currentItem.abcClass === "A"
                    ? "bg-emerald-500/10 text-emerald-500 border-emerald-500/20"
                    : currentItem.abcClass === "B"
                    ? "bg-amber-500/10 text-amber-500 border-amber-500/20"
                    : currentItem.abcClass === "C"
                    ? "bg-blue-500/10 text-blue-500 border-blue-500/20"
                    : "bg-muted text-muted-foreground border-border"
                }
              >
                Curva {currentItem.abcClass} ({currentItem.cumulativeSharePercentage}%)
              </Badge>
              <Badge
                variant="outline"
                className={
                  currentItem.coverageStatus === "LOW" || currentItem.coverageStatus === "STOCKOUT"
                    ? "bg-red-500/10 text-red-500 border-red-500/20"
                    : currentItem.coverageStatus === "EXCESS"
                    ? "bg-purple-500/10 text-purple-500 border-purple-500/20"
                    : "bg-emerald-500/10 text-emerald-500 border-emerald-500/20"
                }
              >
                {currentItem.coverageDays !== null && currentItem.coverageDays !== undefined
                  ? `${currentItem.coverageDays} dias de cobertura`
                  : "Sem consumo no período"}
              </Badge>
            </div>
          </div>
          <SheetTitle className="text-xl font-bold mt-2 text-foreground">
            {currentItem.productName}
          </SheetTitle>
          <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground mt-1">
            <span>Filial Atual: <strong>{currentItem.branchName}</strong></span>
            <span>Marca: <strong>{currentItem.brandName || "Geral"}</strong></span>
            <span>Categoria: <strong>{currentItem.categoryName || "Geral"}</strong></span>
          </div>
        </SheetHeader>

        {/* INDICADORES PRINCIPAIS */}
        <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-center">
          <div className="p-3 rounded-xl border bg-card">
            <span className="text-[10px] text-muted-foreground uppercase font-medium">Giro de Estoque</span>
            <p className="text-xl font-bold text-foreground mt-0.5">
              {currentItem.turnoverRatio !== null && currentItem.turnoverRatio !== undefined
                ? `${currentItem.turnoverRatio}x`
                : "N/D"}
            </p>
            <span className="text-[10px] text-muted-foreground">Ciclo no período</span>
          </div>

          <div className="p-3 rounded-xl border bg-card">
            <span className="text-[10px] text-muted-foreground uppercase font-medium">Vendas no Período</span>
            <p className="text-xl font-bold text-foreground mt-0.5">
              {currentItem.quantitySold} un
            </p>
            <span className="text-[10px] text-muted-foreground">
              Demanda diária: {currentItem.averageDailyDemand || 0} un/dia
            </span>
          </div>

          <div className="p-3 rounded-xl border bg-card">
            <span className="text-[10px] text-muted-foreground uppercase font-medium">CMV Real</span>
            <p className="text-xl font-bold text-foreground mt-0.5">
              {currentItem.totalCogs !== undefined && currentItem.totalCogs !== null
                ? `R$ ${currentItem.totalCogs.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`
                : "••••"}
            </p>
            <span className="text-[10px] text-muted-foreground">Custo das vendas</span>
          </div>

          <div className="p-3 rounded-xl border bg-card">
            <span className="text-[10px] text-muted-foreground uppercase font-medium">Estoque Médio</span>
            <p className="text-xl font-bold text-foreground mt-0.5">
              {currentItem.averageValuedInventory > 0
                ? `R$ ${currentItem.averageValuedInventory.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`
                : "R$ 0,00"}
            </p>
            <span className="text-[10px] text-muted-foreground">Ponderado no período</span>
          </div>
        </div>

        {/* SALDO FÍSICO E DISPONIBILIDADE */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Layers className="h-4 w-4 text-primary" />
            Posição Física do Produto
          </h4>
          <div className="grid grid-cols-3 gap-2 text-center text-xs">
            <div className="p-2 rounded bg-muted/40">
              <span className="text-muted-foreground">Físico Total</span>
              <p className="font-bold text-base mt-0.5">{currentItem.physicalQuantity} un</p>
            </div>
            <div className="p-2 rounded bg-muted/40">
              <span className="text-muted-foreground">Disponível</span>
              <p className="font-bold text-base text-emerald-500 mt-0.5">{currentItem.availableQuantity} un</p>
            </div>
            <div className="p-2 rounded bg-muted/40">
              <span className="text-muted-foreground">Reservado</span>
              <p className="font-bold text-base text-amber-500 mt-0.5">{currentItem.reservedQuantity} un</p>
            </div>
          </div>
        </div>

        {/* EVOLUÇÃO TEMPORAL */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Calendar className="h-4 w-4 text-primary" />
            Evolução Comercial por Período
          </h4>
          {isLoading ? (
            <div className="space-y-2">
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-8 w-full" />
            </div>
          ) : detail?.recentPeriodsEvolution && detail.recentPeriodsEvolution.length > 0 ? (
            <Table>
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="text-xs">Período</TableHead>
                  <TableHead className="text-xs text-right">Vendas</TableHead>
                  <TableHead className="text-xs text-right">CMV</TableHead>
                  <TableHead className="text-xs text-right">Giro</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {detail.recentPeriodsEvolution.map((evo, idx) => (
                  <TableRow key={idx}>
                    <TableCell className="text-xs font-medium">{evo.periodLabel}</TableCell>
                    <TableCell className="text-xs text-right">{evo.quantitySold} un</TableCell>
                    <TableCell className="text-xs text-right font-mono">
                      {evo.cogs !== undefined && evo.cogs !== null
                        ? `R$ ${evo.cogs.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`
                        : "••••"}
                    </TableCell>
                    <TableCell className="text-xs text-right font-bold text-primary">
                      {evo.turnoverRatio !== undefined && evo.turnoverRatio !== null
                        ? `${evo.turnoverRatio}x`
                        : "N/D"}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <p className="text-xs text-muted-foreground">Sem dados suficientes de histórico recente.</p>
          )}
        </div>

        {/* COMPARATIVO MULTIFILIAL */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Building2 className="h-4 w-4 text-primary" />
            Presença e Saldos em Outras Lojas da Rede
          </h4>
          {isLoading ? (
            <div className="space-y-2">
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-8 w-full" />
            </div>
          ) : detail?.branchesBreakdown && detail.branchesBreakdown.length > 0 ? (
            <Table>
              <TableHeader>
                <TableRow className="hover:bg-transparent">
                  <TableHead className="text-xs">Filial</TableHead>
                  <TableHead className="text-xs text-right">Físico</TableHead>
                  <TableHead className="text-xs text-right">Disponível</TableHead>
                  <TableHead className="text-xs text-right">Vendas (30d)</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {detail.branchesBreakdown.map((b) => (
                  <TableRow key={b.branchId}>
                    <TableCell className="text-xs font-medium">{b.branchName}</TableCell>
                    <TableCell className="text-xs text-right">{b.physicalQuantity} un</TableCell>
                    <TableCell className="text-xs text-right font-medium text-emerald-500">{b.availableQuantity} un</TableCell>
                    <TableCell className="text-xs text-right">{b.quantitySold30Days} un</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <p className="text-xs text-muted-foreground">Nenhuma outra filial encontrada.</p>
          )}
        </div>

        {/* METODOLOGIA ANALÍTICA */}
        <div className="rounded-xl border bg-muted/20 p-4 space-y-2 text-xs text-muted-foreground">
          <div className="flex items-center gap-1.5 font-semibold text-foreground">
            <Info className="h-4 w-4 text-primary" />
            Metodologia Analítica de Auditoria
          </div>
          <p>
            {detail?.calculationMethodology ||
              "Giro apurado pela metodologia Oracle NetSuite (CMV / Estoque Médio Valorizado). Curva ABC parametrizável e cobertura calculada pelo estoque elegível / demanda diária."}
          </p>
        </div>
      </SheetContent>
    </Sheet>
  );
}
