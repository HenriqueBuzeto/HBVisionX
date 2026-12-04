"use client";

import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { DeadStockItem, RedistributionOpportunity } from "@/hooks/useDeadStock";
import { 
  Building2, 
  Calendar, 
  Clock, 
  ArrowRightLeft, 
  Layers, 
  TrendingDown, 
  AlertCircle,
  DollarSign
} from "lucide-react";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: DeadStockItem | null;
  onRedistribute: (item: DeadStockItem, opp: RedistributionOpportunity) => void;
}

export function DeadStockDetailDrawer({
  open,
  onOpenChange,
  item,
  onRedistribute,
}: Props) {
  if (!item) return null;

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent className="w-full sm:max-w-2xl overflow-y-auto p-6 space-y-6">
        <SheetHeader className="border-b pb-4">
          <div className="flex items-center justify-between">
            <Badge variant="outline" className="text-xs uppercase font-mono">
              {item.productSku || "SKU NÃO INFORMADO"}
            </Badge>
            <Badge
              variant="outline"
              className={
                item.situation === "DEAD_STOCK"
                  ? "bg-red-500/10 text-red-500 border-red-500/20"
                  : item.situation === "NO_SALES" || item.situation === "NEVER_SOLD"
                  ? "bg-amber-500/10 text-amber-500 border-amber-500/20"
                  : "bg-purple-500/10 text-purple-500 border-purple-500/20"
              }
            >
              {item.situationLabel}
            </Badge>
          </div>
          <SheetTitle className="text-xl font-bold mt-2 text-foreground">
            {item.productName}
          </SheetTitle>
          <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground mt-1">
            <span>Filial Atual: <strong>{item.branchName}</strong></span>
            <span>Marca: <strong>{item.brandName || "Geral"}</strong></span>
            <span>Tipo: <strong>{item.productType}</strong></span>
          </div>
        </SheetHeader>

        {/* MÉTRICAS DE TEMPO E ANTIGUIDADE */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Clock className="h-4 w-4 text-primary" />
            Antiguidade e Tempo de Permanência
          </h4>
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-2 text-center">
            <div className="p-3 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Dias sem Venda</span>
              <p className="text-lg font-bold text-foreground mt-0.5">
                {item.neverSold ? "Nunca vendido" : `${item.daysSinceLastSale} dias`}
              </p>
              <span className="text-[10px] text-muted-foreground">
                Última venda: {item.lastSaleAt ? new Date(item.lastSaleAt).toLocaleDateString("pt-BR") : "N/D"}
              </span>
            </div>

            <div className="p-3 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Permanência em Loja</span>
              <p className="text-lg font-bold text-foreground mt-0.5">{item.daysInInventory} dias</p>
              <span className="text-[10px] text-muted-foreground">
                Entrada: {item.firstReceivedAt ? new Date(item.firstReceivedAt).toLocaleDateString("pt-BR") : "N/D"}
              </span>
            </div>

            <div className="p-3 rounded bg-muted/30 col-span-2 sm:col-span-1">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Última Movimentação</span>
              <p className="text-lg font-bold text-foreground mt-0.5">
                {item.daysSinceLastMovement !== null ? `${item.daysSinceLastMovement} dias` : "N/D"}
              </p>
              <span className="text-[10px] text-muted-foreground">
                Física em estoque
              </span>
            </div>
          </div>
        </div>

        {/* CAPITAL IMOBILIZADO E PREÇOS */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <DollarSign className="h-4 w-4 text-primary" />
            Valorização e Capital Imobilizado
          </h4>
          <div className="grid grid-cols-2 sm:grid-cols-4 gap-2 text-xs">
            <div className="border rounded p-2.5">
              <span className="text-muted-foreground text-[11px]">Disponível</span>
              <p className="text-base font-bold text-foreground mt-1">{item.availableQuantity} un</p>
            </div>
            <div className="border rounded p-2.5">
              <span className="text-muted-foreground text-[11px]">Custo Médio</span>
              <p className="text-base font-semibold mt-1">
                {item.unitCost !== undefined && item.unitCost !== null
                  ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.unitCost)
                  : "Não autorizado"}
              </p>
            </div>
            <div className="border rounded p-2.5 bg-amber-500/5 border-amber-500/20">
              <span className="text-amber-700 dark:text-amber-400 text-[11px] font-medium">Capital Parado</span>
              <p className="text-base font-bold text-amber-600 dark:text-amber-400 mt-1">
                {item.totalCost !== undefined && item.totalCost !== null
                  ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.totalCost)
                  : "Não autorizado"}
              </p>
            </div>
            <div className="border rounded p-2.5">
              <span className="text-muted-foreground text-[11px]">Preço de Venda</span>
              <p className="text-base font-semibold text-emerald-600 mt-1">
                {item.price
                  ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.price)
                  : "R$ 0,00"}
              </p>
            </div>
          </div>
        </div>

        {/* OPORTUNIDADES DE REDISTRIBUIÇÃO PARA OUTRAS FILIAIS */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <div className="flex items-center justify-between">
            <h4 className="text-sm font-semibold flex items-center gap-2">
              <ArrowRightLeft className="h-4 w-4 text-primary" />
              Oportunidades de Redistribuição na Rede
            </h4>
            <span className="text-xs text-muted-foreground">
              {item.redistributionOpportunities.length} destino(s) identificado(s)
            </span>
          </div>

          {item.redistributionOpportunities.length === 0 ? (
            <p className="text-xs text-muted-foreground italic py-2">
              Nenhuma outra filial apresentou demanda recente ou déficit abaixo do mínimo para este produto.
            </p>
          ) : (
            <div className="space-y-3">
              {item.redistributionOpportunities.map((opp) => (
                <div key={opp.targetBranchId} className="border rounded-lg p-3 space-y-2 bg-muted/10">
                  <div className="flex items-center justify-between">
                    <div>
                      <span className="font-semibold text-sm">{opp.targetBranchName}</span>
                      <div className="flex items-center gap-2 mt-0.5">
                        <Badge variant="outline" className={opp.isSameCompany ? "text-emerald-600 border-emerald-500/30 text-[10px]" : "text-amber-600 border-amber-500/30 text-[10px]"}>
                          {opp.isSameCompany ? "Mesma Empresa (Transferência)" : "Outra PJ (Intercompany)"}
                        </Badge>
                        <span className="text-xs text-muted-foreground">
                          Vendas 30d: <strong>{opp.targetSalesLast30Days} un</strong>
                        </span>
                      </div>
                    </div>
                    <Button
                      size="sm"
                      className="h-8 text-xs bg-primary"
                      onClick={() => onRedistribute(item, opp)}
                    >
                      Remanejar +{opp.suggestedTransferQuantity} un
                    </Button>
                  </div>
                  <p className="text-xs text-muted-foreground bg-background p-2 rounded border">
                    {opp.justification}
                  </p>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="flex justify-end pt-4 border-t">
          <Button variant="outline" size="sm" onClick={() => onOpenChange(false)}>
            Fechar
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
