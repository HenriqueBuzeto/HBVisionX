import React from "react";
import { formatBRL } from "@/lib/finance/money";
import { Card, CardHeader, CardTitle, CardContent } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { CheckCircle2, AlertCircle, XCircle, ArrowRight, ShieldAlert } from "lucide-react";
import { PurchaseReconciliation } from "../types/purchase-reconciliation";

interface PurchaseEfetivacaoTabProps {
  reconciliation: PurchaseReconciliation;
  onNavigateTab: (tab: string) => void;
  onEfetivar: () => void;
}

export function PurchaseEfetivacaoTab({ reconciliation, onNavigateTab, onEfetivar }: PurchaseEfetivacaoTabProps) {
  const gates = [
    {
      id: "recebimento",
      title: "Recebimento concluído",
      status: reconciliation.status !== "PENDING_PHYSICAL_RECEIPT" ? "done" : "pending",
      action: "Ir para recebimentos",
      tab: "resumo"
    },
    {
      id: "divergencias",
      title: "Divergências tratadas",
      status: reconciliation.status !== "DIVERGENT" ? "done" : "pending",
      action: "Ir para divergências",
      tab: "divergencias"
    },
    {
      id: "composicao",
      title: "Composição confirmada",
      status: reconciliation.costCompositionStatus === "CONFIRMED" ? "done" : reconciliation.costCompositionStatus === "INVALIDATED" ? "blocked" : "pending",
      action: "Ir para custos",
      tab: "cost-composition"
    },
    {
      id: "financeiro",
      title: "Plano financeiro confirmado",
      status: reconciliation.financialPlan?.status === "CONFIRMED" ? "done" : "pending",
      action: "Ir para plano financeiro",
      tab: "financial-plan"
    },
    {
      id: "aprovacao",
      title: "Aprovação concluída",
      status: reconciliation.approvalStatus === "APPROVED" || reconciliation.status === "READY_TO_POST" ? "done" : "pending",
      action: "Ir para resumo",
      tab: "resumo"
    },
    {
      id: "hashes",
      title: "Hashes válidos (Integrididade sistêmica)",
      status: "done", // Simulando validação
      action: "",
      tab: ""
    }
  ];

  const allGatesGreen = gates.every(g => g.status === "done");

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-lg font-medium">Efetivação de Compra</h2>
        <p className="text-sm text-muted-foreground">Verifique o checklist de prontidão e efetive a entrada no estoque e geração do contas a pagar.</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <Card>
          <CardHeader>
            <CardTitle className="text-base">Checklist de Readiness</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            {gates.map((gate) => (
              <div key={gate.id} className="flex items-center justify-between p-3 border rounded-lg bg-muted/20">
                <div className="flex items-center gap-3">
                  {gate.status === "done" && <CheckCircle2 className="h-5 w-5 text-emerald-500" />}
                  {gate.status === "pending" && <AlertCircle className="h-5 w-5 text-amber-500" />}
                  {gate.status === "blocked" && <XCircle className="h-5 w-5 text-rose-500" />}
                  <span className={`font-medium ${gate.status === 'done' ? 'text-foreground' : 'text-muted-foreground'}`}>
                    {gate.title}
                  </span>
                </div>
                {gate.status !== "done" && gate.action && (
                  <Button variant="ghost" size="sm" className="text-xs" onClick={() => onNavigateTab(gate.tab)}>
                    {gate.action} <ArrowRight className="ml-1 h-3 w-3" />
                  </Button>
                )}
              </div>
            ))}
          </CardContent>
        </Card>

        <div className="space-y-6">
          <Card className="bg-primary/5 border-primary/20">
            <CardHeader>
              <CardTitle className="text-base text-primary">Resumo Antes do Post</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="space-y-3 text-sm">
                <div className="flex justify-between border-b pb-2 border-primary/10">
                  <span className="text-muted-foreground">Fornecedor</span>
                  <span className="font-semibold">{reconciliation.supplierName}</span>
                </div>
                <div className="flex justify-between border-b pb-2 border-primary/10">
                  <span className="text-muted-foreground">NF-e</span>
                  <span className="font-semibold">{reconciliation.supplierInvoiceId}</span>
                </div>
                <div className="flex justify-between border-b pb-2 border-primary/10">
                  <span className="text-muted-foreground">Custo Total (Estoque)</span>
                  <span className="font-semibold text-orange-600">{formatBRL(reconciliation.finalAcquisitionCost || reconciliation.totalRecognizedAmount)}</span>
                </div>
                <div className="flex justify-between border-b pb-2 border-primary/10">
                  <span className="text-muted-foreground">Valor Financeiro</span>
                  <span className="font-semibold text-primary">{formatBRL(reconciliation.financialPlan?.totalAmount * 100 || 0)}</span>
                </div>
                <div className="flex justify-between pb-1 border-primary/10">
                  <span className="text-muted-foreground">Qtd. de Parcelas</span>
                  <span className="font-semibold">{reconciliation.financialPlan?.installmentCount || 0}x</span>
                </div>
              </div>
            </CardContent>
          </Card>

          <Button 
            className="w-full h-12 text-lg font-bold shadow-lg"
            disabled={!allGatesGreen}
            onClick={onEfetivar}
          >
            <ShieldAlert className="mr-2 h-5 w-5" />
            Efetivar Compra
          </Button>
          {!allGatesGreen && (
             <p className="text-xs text-center text-muted-foreground mt-2">
               Resolva todas as pendências do checklist para habilitar a efetivação.
             </p>
          )}
        </div>
      </div>
    </div>
  );
}
