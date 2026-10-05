"use client";

import { useState } from "react";
import { formatBRL } from "@/lib/finance/money";
import { PurchaseReconciliation, PurchaseReconciliationItem } from "../types/purchase-reconciliation";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { CostApportionmentModal } from "./CostApportionmentModal";
import { AlertTriangle, CheckCircle, Calculator, Plus, RefreshCw } from "lucide-react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { reconciliationKeys } from "../hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";

interface PurchaseCostCompositionTabProps {
  reconciliation: PurchaseReconciliation;
  items: PurchaseReconciliationItem[];
}

export function PurchaseCostCompositionTab({ reconciliation, items }: PurchaseCostCompositionTabProps) {
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [selectedCostType, setSelectedCostType] = useState<string>("FREIGHT");

  const canEdit = reconciliation.status !== "COMPLETED" && reconciliation.status !== "PENDING_APPROVAL";

  const recalculateMutation = useMutation({
    mutationFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/cost-composition/recalculate`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          reconciliationId: reconciliation.id,
          expectedVersion: reconciliation.version
        })
      });

      if (!res.ok) {
        const err = await res.text();
        throw new Error(err || "Falha ao recalcular");
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliation.id) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.items(reconciliation.id) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.history(reconciliation.id) });
      toast.success("Custos recalculados com sucesso!");
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

  const confirmMutation = useMutation({
    mutationFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/cost-composition/confirm`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          reconciliationId: reconciliation.id,
          expectedVersion: reconciliation.version
        })
      });

      if (!res.ok) {
        const err = await res.text();
        throw new Error(err || "Falha ao confirmar composição");
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliation.id) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.history(reconciliation.id) });
      toast.success("Composição de custos confirmada!");
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

  const openModalFor = (type: string) => {
    setSelectedCostType(type);
    setModalOpen(true);
  };

  return (
    <div className="space-y-6">
      {reconciliation.costCompositionStatus === "INVALIDATED" && (
        <div className="relative w-full rounded-lg border border-destructive/20 p-4 bg-destructive/10 text-destructive">
          <div className="flex items-start gap-3">
            <AlertTriangle className="h-5 w-5 mt-0.5" />
            <div>
              <h5 className="mb-1 font-medium leading-none tracking-tight">Composição de Custos Invalidada</h5>
              <div className="text-sm opacity-90">
                Houve alterações nas quantidades ou preços após a última aprovação. É necessário revisar e confirmar os custos novamente.
              </div>
            </div>
          </div>
        </div>
      )}

      <div className="flex justify-between items-center">
        <div>
          <h2 className="text-lg font-medium">Composição de Custos de Aquisição</h2>
          <p className="text-sm text-muted-foreground">Rateio de frete, seguro, despesas e descontos globais.</p>
        </div>
        <div className="flex gap-2">
          {canEdit && (
            <>
              <Button variant="outline" size="sm" onClick={() => recalculateMutation.mutate()} disabled={recalculateMutation.isPending}>
                <RefreshCw className="mr-2 h-4 w-4" />
                Recalcular Rateios
              </Button>
              <Button size="sm" onClick={() => openModalFor("FREIGHT")}>
                <Plus className="mr-2 h-4 w-4" />
                Novo Rateio
              </Button>
              <Button size="sm" className="bg-green-600 hover:bg-green-700 text-white" onClick={() => confirmMutation.mutate()} disabled={confirmMutation.isPending || reconciliation.costCompositionStatus === "CONFIRMED"}>
                <CheckCircle className="mr-2 h-4 w-4" />
                Confirmar Custos
              </Button>
            </>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-5 gap-4">
        <CostSummaryCard 
          title="Produtos" 
          value={reconciliation.totalRecognizedAmount || 0} 
          type="base" 
        />
        <CostSummaryCard 
          title="Frete" 
          value={reconciliation.recognizedFreightAmount || reconciliation.totalFreight || 0} 
          invoiceValue={reconciliation.invoiceFreightAmount}
          type="addition" 
          onAdd={canEdit ? () => openModalFor("FREIGHT") : undefined}
        />
        <CostSummaryCard 
          title="Seguro" 
          value={reconciliation.recognizedInsuranceAmount || reconciliation.totalInsurance || 0} 
          invoiceValue={reconciliation.invoiceInsuranceAmount}
          type="addition" 
          onAdd={canEdit ? () => openModalFor("INSURANCE") : undefined}
        />
        <CostSummaryCard 
          title="Outras Despesas" 
          value={reconciliation.recognizedOtherExpensesAmount || reconciliation.totalOtherExpenses || 0} 
          invoiceValue={reconciliation.invoiceOtherExpensesAmount}
          type="addition" 
          onAdd={canEdit ? () => openModalFor("OTHER_EXPENSE") : undefined}
        />
        <CostSummaryCard 
          title="Descontos Globais" 
          value={reconciliation.recognizedDiscountAmount || reconciliation.totalDiscounts || 0} 
          invoiceValue={reconciliation.invoiceDiscountAmount}
          type="discount" 
          onAdd={canEdit ? () => openModalFor("GLOBAL_DISCOUNT") : undefined}
        />
      </div>

      <Card>
        <CardHeader className="pb-2 flex flex-row items-center justify-between space-y-0">
          <div>
            <CardTitle className="text-base">Custo Final de Aquisição</CardTitle>
            <CardDescription>O valor total efetivo desta conciliação</CardDescription>
          </div>
          <div className="text-2xl font-bold text-primary">
            {formatBRL(reconciliation.finalAcquisitionCost || reconciliation.totalRecognizedAmount)}
          </div>
        </CardHeader>
        <CardContent>
          <div className="text-xs text-muted-foreground flex items-center gap-1 mt-2">
            <Calculator className="h-3 w-3" />
            Cálculo: (Produtos + Frete + Seguro + Outras Despesas) - Descontos Globais
          </div>
        </CardContent>
      </Card>
      
      {/* Table of items showing Final Unit Cost */}
      <div className="border rounded-md">
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b bg-muted/50 text-left">
              <th className="p-3 font-medium">Produto</th>
              <th className="p-3 font-medium text-right">Valor-base</th>
              <th className="p-3 font-medium text-right">+ Custos</th>
              <th className="p-3 font-medium text-right">- Reduções</th>
              <th className="p-3 font-medium text-right">Custo total</th>
              <th className="p-3 font-medium text-right">
                {reconciliation.status === "POSTED" ? "Custo Efetivado" : (reconciliation.costCompositionStatus === "CONFIRMED" ? "Custo Aprovado" : "Custo Previsto")}
              </th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={6} className="p-6 text-center text-muted-foreground">Nenhum item reconhecido.</td>
              </tr>
            ) : (
              items.map(item => {
                const totalExtras = item.itemAdditionalCosts || 0;
                const totalDiscount = item.itemDiscount || 0;
                const originalCost = item.invoicePrice * item.conversionFactor;
                const finalCost = item.finalUnitCost || originalCost;
                
                return (
                  <tr key={item.id} className="border-b last:border-0 hover:bg-muted/30">
                    <td className="p-3">
                      <div className="font-medium">{item.name}</div>
                      <div className="text-xs text-muted-foreground">{item.sku}</div>
                    </td>
                    <td className="p-3 text-right">{formatBRL(originalCost)}</td>
                    <td className="p-3 text-right text-orange-600">{formatBRL(totalExtras)}</td>
                    <td className="p-3 text-right text-green-600">{formatBRL(totalDiscount)}</td>
                    <td className="p-3 text-right">{formatBRL((originalCost + totalExtras - totalDiscount) * item.acceptedQuantity)}</td>
                    <td className="p-3 text-right font-medium">{formatBRL(finalCost)}</td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      <CostApportionmentModal 
        open={modalOpen} 
        onOpenChange={setModalOpen} 
        reconciliation={reconciliation} 
        items={items}
        defaultCostType={selectedCostType}
      />
    </div>
  );
}

function CostSummaryCard({ title, value, invoiceValue, type, onAdd }: { title: string, value: number, invoiceValue?: number, type: "base" | "addition" | "discount", onAdd?: () => void }) {
  const isPositive = type === "addition";
  const isNegative = type === "discount";
  const hasDiff = invoiceValue !== undefined && value !== invoiceValue;
  
  return (
    <Card className="shadow-sm">
      <CardHeader className="p-4 pb-2">
        <div className="flex justify-between items-center">
          <CardTitle className="text-sm font-medium text-muted-foreground">{title}</CardTitle>
          {onAdd && (
            <Button variant="ghost" size="icon" className="h-6 w-6 rounded-full" onClick={onAdd}>
              <Plus className="h-3 w-3" />
            </Button>
          )}
        </div>
      </CardHeader>
      <CardContent className="p-4 pt-0">
        <div className={`text-xl font-bold ${isPositive ? "text-orange-600" : isNegative ? "text-green-600" : ""}`}>
          {isNegative ? "-" : isPositive ? "+" : ""}{formatBRL(value)}
        </div>
        {invoiceValue !== undefined && (
          <div className={`text-xs mt-1 ${hasDiff ? 'text-amber-600 font-medium' : 'text-muted-foreground'}`}>
            Origem: {hasDiff ? "Ajustado manualmente" : "NF-e"} (NF: {formatBRL(invoiceValue)})
          </div>
        )}
      </CardContent>
    </Card>
  );
}
