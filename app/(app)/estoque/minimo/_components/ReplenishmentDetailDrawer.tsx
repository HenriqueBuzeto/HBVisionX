"use client";

import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { ReplenishmentItem } from "@/hooks/useStockReplenishment";
import { 
  Building2, 
  Clock, 
  TrendingUp, 
  ShieldAlert, 
  Layers, 
  Truck, 
  ShoppingCart, 
  ArrowRightLeft,
  Settings,
  HelpCircle
} from "lucide-react";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: ReplenishmentItem | null;
  onConfigurePolicy: (item: ReplenishmentItem) => void;
  onApproveAction: (item: ReplenishmentItem) => void;
}

export function ReplenishmentDetailDrawer({
  open,
  onOpenChange,
  item,
  onConfigurePolicy,
  onApproveAction,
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
              variant={
                item.stockStatus === "STOCKOUT"
                  ? "destructive"
                  : item.stockStatus === "BELOW_MINIMUM"
                  ? "secondary"
                  : "outline"
              }
              className={
                item.stockStatus === "STOCKOUT"
                  ? "bg-red-500/10 text-red-500 border-red-500/20"
                  : item.stockStatus === "BELOW_MINIMUM"
                  ? "bg-amber-500/10 text-amber-500 border-amber-500/20"
                  : ""
              }
            >
              {item.stockStatus === "STOCKOUT"
                ? "Ruptura"
                : item.stockStatus === "BELOW_MINIMUM"
                ? "Abaixo do Mínimo"
                : item.stockStatus === "EXCESS"
                ? "Excesso"
                : item.stockStatus === "NO_POLICY"
                ? "Sem Política"
                : "Normal"}
            </Badge>
          </div>
          <SheetTitle className="text-xl font-bold mt-2 text-foreground">
            {item.productName}
          </SheetTitle>
          <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground mt-1">
            <span>Filial: <strong>{item.branchName}</strong></span>
            <span>Marca: <strong>{item.brandName || "Geral"}</strong></span>
            <span>Categoria: <strong>{item.categoryName || "Geral"}</strong></span>
          </div>
        </SheetHeader>

        {/* CÁLCULO E JUSTIFICATIVA */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <div className="flex items-center justify-between">
            <h4 className="text-sm font-semibold flex items-center gap-2">
              <TrendingUp className="h-4 w-4 text-primary" />
              Diagnóstico do Motor de Reposição
            </h4>
            <Badge variant="secondary" className="font-mono text-xs">
              Método: {item.method}
            </Badge>
          </div>
          <p className="text-xs text-muted-foreground leading-relaxed">
            {item.calculationReason}
          </p>

          <div className="grid grid-cols-2 sm:grid-cols-4 gap-2 pt-2 border-t text-center">
            <div className="p-2 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Demanda Média</span>
              <p className="text-sm font-bold mt-0.5">{item.averageDailyDemand} / dia</p>
            </div>
            <div className="p-2 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Lead Time</span>
              <p className="text-sm font-bold mt-0.5">{item.leadTimeDays} dias</p>
            </div>
            <div className="p-2 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Estoque Segurança</span>
              <p className="text-sm font-bold mt-0.5">{item.safetyStock} un</p>
            </div>
            <div className="p-2 rounded bg-muted/30">
              <span className="text-[10px] text-muted-foreground uppercase font-medium">Ponto de Pedido</span>
              <p className="text-sm font-bold mt-0.5">{item.reorderPoint} un</p>
            </div>
          </div>
        </div>

        {/* BALANÇO E POSIÇÃO PROJETADA */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Layers className="h-4 w-4 text-primary" />
            Posição de Estoque Elegível vs Projetada
          </h4>
          <div className="grid grid-cols-2 sm:grid-cols-4 gap-2 text-xs">
            <div className="border rounded p-2.5">
              <span className="text-muted-foreground text-[11px]">Físico Total</span>
              <p className="text-base font-semibold mt-1">{item.currentPhysical} un</p>
            </div>
            <div className="border rounded p-2.5">
              <span className="text-muted-foreground text-[11px]">Reservado/Bloq.</span>
              <p className="text-base font-semibold text-rose-500 mt-1">
                {(item.reservedQuantity + item.blockedQuantity + item.quarantineQuantity)} un
              </p>
            </div>
            <div className="border rounded p-2.5 bg-emerald-500/5 border-emerald-500/20">
              <span className="text-emerald-700 dark:text-emerald-400 text-[11px] font-medium">Elegível Próprio</span>
              <p className="text-base font-bold text-emerald-600 dark:text-emerald-400 mt-1">{item.availableQuantity} un</p>
            </div>
            <div className="border rounded p-2.5 bg-primary/5 border-primary/20">
              <span className="text-primary text-[11px] font-medium">Projetado Futuro</span>
              <p className="text-base font-bold text-primary mt-1">{item.projectedQuantity} un</p>
            </div>
          </div>

          <div className="flex items-center justify-between text-xs text-muted-foreground px-1 pt-1">
            <span>Em trânsito para a filial: <strong>+{item.inTransitQuantity} un</strong></span>
            <span>Compras confirmadas pendentes: <strong>+{item.pendingPurchasesQuantity} un</strong></span>
          </div>
        </div>

        {/* SUGESTÃO ATUAL */}
        {item.suggestedQuantity > 0 && (
          <div className="rounded-xl border border-primary/30 bg-primary/5 p-4 flex items-center justify-between">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                {item.suggestionType === "TRANSFER" ? (
                  <ArrowRightLeft className="h-4 w-4 text-blue-600" />
                ) : (
                  <ShoppingCart className="h-4 w-4 text-emerald-600" />
                )}
                <span className="font-semibold text-sm">
                  {item.suggestionType === "TRANSFER" ? "Sugestão de Transferência Interna" : "Sugestão de Compra Mercantil"}
                </span>
              </div>
              <p className="text-xs text-muted-foreground">
                Quantidade recomendada com lotes e múltiplos: <strong>+{item.suggestedQuantity} unidades</strong>
              </p>
            </div>

            <Button size="sm" onClick={() => onApproveAction(item)}>
              {item.suggestionType === "TRANSFER" ? "Abastecer" : "Comprar"}
            </Button>
          </div>
        )}

        {/* INTELIGÊNCIA MULTIFILIAL - OUTRAS FILIAIS */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <div className="flex items-center justify-between">
            <h4 className="text-sm font-semibold flex items-center gap-2">
              <Building2 className="h-4 w-4 text-primary" />
              Disponibilidade na Rede (Outras Filiais)
            </h4>
            <span className="text-xs text-muted-foreground">
              {item.otherBranchesAvailability.length} filiais verificadas
            </span>
          </div>

          {item.otherBranchesAvailability.length === 0 ? (
            <p className="text-xs text-muted-foreground italic py-2">
              Nenhuma outra filial possui saldo físico disponível para este produto.
            </p>
          ) : (
            <div className="rounded-lg border overflow-hidden">
              <Table className="text-xs">
                <TableHeader className="bg-muted/40">
                  <TableRow>
                    <TableHead className="h-8">Filial</TableHead>
                    <TableHead className="h-8">Titularidade</TableHead>
                    <TableHead className="h-8 text-right">Disponível</TableHead>
                    <TableHead className="h-8 text-right">Sobra Elegível</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {item.otherBranchesAvailability.map((ob) => (
                    <TableRow key={ob.branchId}>
                      <TableCell className="font-medium">{ob.branchName}</TableCell>
                      <TableCell>
                        <Badge variant="outline" className={ob.isSameCompany ? "text-emerald-600 border-emerald-500/30" : "text-amber-600 border-amber-500/30"}>
                          {ob.isSameCompany ? "Mesmo CNPJ Raiz" : "PJ Distinta (Intercompany)"}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right font-medium">{ob.availableQuantity} un</TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600">
                        {ob.excessQuantity > 0 ? `+${ob.excessQuantity} un` : "-"}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </div>

        {/* AÇÕES DE RODAPÉ */}
        <div className="flex items-center justify-between pt-4 border-t">
          <Button variant="outline" size="sm" onClick={() => onConfigurePolicy(item)}>
            <Settings className="h-4 w-4 mr-2" />
            Editar Política
          </Button>

          <Button variant="ghost" size="sm" onClick={() => onOpenChange(false)}>
            Fechar
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
