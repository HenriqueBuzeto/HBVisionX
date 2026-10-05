"use client";

import { useState } from "react";
import { formatBRL } from "@/lib/finance/money";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { reconciliationKeys } from "@/features/purchases/reconciliations/hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";
import { Calculator, CheckCircle2, AlertCircle } from "lucide-react";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";

interface Props {
  reconciliation: any;
}

export function PurchaseFinancialPlanTab({ reconciliation }: Props) {
  const queryClient = useQueryClient();
  const [paymentTermType, setPaymentTermType] = useState("INSTALLMENTS");
  const [installmentCount, setInstallmentCount] = useState(1);
  const [intervalDays, setIntervalDays] = useState(30);

  const { data: plan, isLoading, refetch } = useQuery({
    queryKey: [...reconciliationKeys.detail(reconciliation.id), "financial-plan"],
    queryFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/financial-plan`);
      if (res.status === 404) return null;
      if (!res.ok) throw new Error("Erro ao carregar plano financeiro");
      return res.json();
    },
    enabled: !!reconciliation.id
  });

  const calculateMutation = useMutation({
    mutationFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/financial-plan/calculate`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          expectedReconciliationVersion: reconciliation.version,
          paymentTermType,
          installmentCount: paymentTermType === "CASH" ? 1 : installmentCount,
          intervalDays: paymentTermType === "CASH" ? 0 : intervalDays,
          firstDueDate: new Date().toISOString()
        })
      });
      if (!res.ok) {
        const error = await res.json();
        throw new Error(error.message || "Erro ao calcular plano");
      }
    },
    onSuccess: () => {
      toast.success("Plano financeiro calculado com sucesso");
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliation.id) });
      refetch();
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

  const confirmMutation = useMutation({
    mutationFn: async () => {
      if (!plan) return;
      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/financial-plan/confirm`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          expectedReconciliationVersion: reconciliation.version,
          expectedFinancialPlanVersion: plan.version,
          financialPlanHash: plan.planHash,
          idempotencyKey: crypto.randomUUID()
        })
      });
      if (!res.ok) {
        const error = await res.json();
        throw new Error(error.message || "Erro ao confirmar plano");
      }
    },
    onSuccess: () => {
      toast.success("Plano financeiro confirmado!");
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliation.id) });
      refetch();
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

  if (isLoading) return <div>Carregando planejamento financeiro...</div>;

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <Card className="md:col-span-1">
          <CardHeader>
            <CardTitle>Configuração do Pagamento</CardTitle>
            <CardDescription>Defina como a obrigação será parcelada</CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label>Condição de Pagamento</Label>
              <Select value={paymentTermType} onValueChange={setPaymentTermType} disabled={plan?.status === "CONFIRMED"}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="CASH">À Vista</SelectItem>
                  <SelectItem value="INSTALLMENTS">Parcelado</SelectItem>
                  <SelectItem value="CUSTOM">Personalizado</SelectItem>
                </SelectContent>
              </Select>
            </div>

            {paymentTermType === "INSTALLMENTS" && (
              <>
                <div className="space-y-2">
                  <Label>Número de Parcelas</Label>
                  <Input type="number" min={1} max={48} value={installmentCount} onChange={e => setInstallmentCount(Number(e.target.value))} disabled={plan?.status === "CONFIRMED"} />
                </div>
                <div className="space-y-2">
                  <Label>Intervalo (Dias)</Label>
                  <Input type="number" min={1} max={180} value={intervalDays} onChange={e => setIntervalDays(Number(e.target.value))} disabled={plan?.status === "CONFIRMED"} />
                </div>
              </>
            )}

            <Button 
              className="w-full mt-4" 
              onClick={() => calculateMutation.mutate()} 
              disabled={calculateMutation.isPending || plan?.status === "CONFIRMED"}
            >
              <Calculator className="w-4 h-4 mr-2" />
              {calculateMutation.isPending ? "Calculando..." : "Calcular Parcelas"}
            </Button>
          </CardContent>
        </Card>

        <Card className="md:col-span-2">
          <CardHeader className="flex flex-row items-center justify-between">
            <div>
              <CardTitle>Resumo do Plano Financeiro</CardTitle>
              <CardDescription>
                Base de cálculo: <span className="font-bold">{formatBRL(reconciliation.finalAcquisitionCost * 100)}</span>
              </CardDescription>
            </div>
            {plan && (
              <div className={cn(
                "px-3 py-1 rounded-full text-xs font-bold uppercase",
                plan.status === "CONFIRMED" ? "bg-emerald-100 text-emerald-700" : "bg-amber-100 text-amber-700"
              )}>
                {plan.status === "CALCULATED" ? "Calculado (Não Confirmado)" : "Confirmado"}
              </div>
            )}
          </CardHeader>
          <CardContent>
            {!plan ? (
              <div className="flex flex-col items-center justify-center py-10 text-muted-foreground border border-dashed rounded-lg">
                <AlertCircle className="w-8 h-8 mb-2 opacity-50" />
                <p>Nenhum plano financeiro gerado.</p>
                <p className="text-sm">Preencha as configurações e clique em "Calcular Parcelas".</p>
              </div>
            ) : (
              <div className="space-y-6">
                <div className="grid grid-cols-2 gap-4 text-sm bg-muted/30 p-4 rounded-lg">
                  <div>
                    <span className="text-muted-foreground block">Valor Bruto</span>
                    <span className="font-medium">{formatBRL(plan.grossAmount * 100)}</span>
                  </div>
                  <div>
                    <span className="text-muted-foreground block">Descontos / Bônus</span>
                    <span className="font-medium text-destructive">
                      -{formatBRL((plan.discountAmount + plan.bonusAmount) * 100)}
                    </span>
                  </div>
                  <div>
                    <span className="text-muted-foreground block">Despesas Adicionais (Frete/Seguro)</span>
                    <span className="font-medium">{formatBRL(plan.additionalExpensesAmount * 100)}</span>
                  </div>
                  <div>
                    <span className="text-muted-foreground block font-bold">Líquido a Pagar</span>
                    <span className="font-bold text-lg text-primary">{formatBRL(plan.netPayableAmount * 100)}</span>
                  </div>
                </div>

                <div>
                  <h4 className="font-bold text-sm mb-3">Cronograma de Parcelas</h4>
                  <div className="border rounded-lg overflow-hidden">
                    <table className="w-full text-sm">
                      <thead className="bg-muted">
                        <tr>
                          <th className="px-4 py-2 text-left font-medium">Nº</th>
                          <th className="px-4 py-2 text-left font-medium">Vencimento</th>
                          <th className="px-4 py-2 text-right font-medium">Valor</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y">
                        {plan.installments?.map((inst: any) => (
                          <tr key={inst.id}>
                            <td className="px-4 py-3">{inst.sequence}</td>
                            <td className="px-4 py-3">{new Date(inst.dueDate).toLocaleDateString('pt-BR')}</td>
                            <td className="px-4 py-3 text-right font-medium">{formatBRL(inst.amount * 100)}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                {plan.status === "CALCULATED" && (
                  <div className="flex justify-end mt-4">
                    <Button 
                      className="bg-emerald-500 hover:bg-emerald-600 text-white"
                      onClick={() => confirmMutation.mutate()}
                      disabled={confirmMutation.isPending}
                    >
                      <CheckCircle2 className="w-4 h-4 mr-2" />
                      {confirmMutation.isPending ? "Confirmando..." : "Confirmar Plano Financeiro"}
                    </Button>
                  </div>
                )}
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
