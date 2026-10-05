import React, { useState } from "react";
import { formatBRL } from "@/lib/finance/money";
import { Card, CardHeader, CardTitle, CardContent, CardDescription } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { AlertTriangle, CheckCircle, Calculator, Wallet, Calendar, AlertCircle } from "lucide-react";

export function PurchaseFinancialPlanTab({ reconciliation }: { reconciliation: any }) {
  const [condition, setCondition] = useState("installment");
  const [installments, setInstallments] = useState(reconciliation?.financialPlan?.installments || []);

  if (!reconciliation?.financialPlan && reconciliation.costCompositionStatus !== "CONFIRMED") {
    return (
      <div className="flex flex-col items-center justify-center p-8 text-center border rounded-md bg-muted/20">
        <h3 className="text-lg font-semibold">Plano Financeiro não disponível</h3>
        <p className="text-muted-foreground mt-2">
          Confirme a composição de custos primeiro para liberar o planejamento financeiro.
        </p>
      </div>
    );
  }

  const financialPlan = reconciliation.financialPlan;
  const isConfirmed = financialPlan?.status === "CONFIRMED";

  const rawValue = reconciliation.totalRecognizedAmount || 0;
  const expenses = (reconciliation.totalFreight || 0) + (reconciliation.totalInsurance || 0) + (reconciliation.totalOtherExpenses || 0);
  const discounts = reconciliation.totalDiscounts || 0;
  const netValue = rawValue + expenses - discounts;
  
  const totalInstallments = installments.reduce((acc: number, cur: any) => acc + (cur.amount || 0), 0) * 100;
  const diff = netValue - totalInstallments;
  
  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h2 className="text-lg font-medium">Planejamento Financeiro</h2>
          <p className="text-sm text-muted-foreground">Defina como esta compra será programada financeiramente antes da efetivação.</p>
        </div>
        {isConfirmed && (
          <div className="flex items-center text-emerald-600 bg-emerald-50 px-3 py-1.5 rounded-full border border-emerald-200">
            <CheckCircle className="w-4 h-4 mr-1.5" />
            <span className="text-sm font-medium">Plano financeiro confirmado</span>
          </div>
        )}
      </div>

      <div className="grid grid-cols-2 md:grid-cols-4 lg:grid-cols-7 gap-3">
        <KpiMini title="Valor bruto" value={rawValue} />
        <KpiMini title="Despesas" value={expenses} isAdd />
        <KpiMini title="Descontos/Bonif." value={discounts} isSub />
        <KpiMini title="Valor líquido" value={netValue} isTotal />
        <KpiMini title="Total parcelado" value={totalInstallments} isNeutral />
        <Card className="col-span-2 shadow-sm border-2 border-dashed">
          <CardHeader className="p-3 pb-0">
            <CardTitle className="text-xs font-medium text-muted-foreground uppercase tracking-wider">Diferença</CardTitle>
          </CardHeader>
          <CardContent className="p-3 pt-1">
            <div className={`text-xl font-bold ${Math.abs(diff) > 0.01 ? 'text-rose-600' : 'text-emerald-600'}`}>
              {formatBRL(diff)}
            </div>
            {Math.abs(diff) > 0.01 && <div className="text-[10px] text-rose-500 font-medium">Ajuste necessário</div>}
          </CardContent>
        </Card>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-1 space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="text-base">Condição de Pagamento</CardTitle>
            </CardHeader>
            <CardContent>
              <div className="space-y-2">
                <Select disabled={isConfirmed} value={condition} onValueChange={setCondition}>
                  <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="cash">À vista</SelectItem>
                    <SelectItem value="installment">Parcelado</SelectItem>
                    <SelectItem value="custom">Personalizado</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle className="text-base">Classificação Financeira</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-2">
                <Label>Plano de contas</Label>
                <Select disabled={isConfirmed} defaultValue="fornecedores">
                  <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="fornecedores">2.1.1.01 - Fornecedores Nacionais</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2">
                <Label>Centro de custo</Label>
                <Select disabled={isConfirmed}>
                  <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="matriz">Matriz - Operação</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2">
                <Label>Conta bancária prevista</Label>
                <Select disabled={isConfirmed} defaultValue="itau">
                  <SelectTrigger><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    <SelectItem value="itau">Itaú - C/C Principal</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-2 space-y-6">
          {condition === "installment" && !isConfirmed && (
             <Card>
               <CardHeader className="pb-4">
                 <CardTitle className="text-base">Geração de Parcelas</CardTitle>
               </CardHeader>
               <CardContent>
                 <div className="grid grid-cols-3 gap-4">
                   <div className="space-y-2">
                     <Label>Qtd. de Parcelas</Label>
                     <Input type="number" defaultValue="3" min="1" />
                   </div>
                   <div className="space-y-2">
                     <Label>1º Vencimento</Label>
                     <Input type="date" />
                   </div>
                   <div className="space-y-2">
                     <Label>Intervalo (dias)</Label>
                     <Input type="number" defaultValue="30" />
                   </div>
                 </div>
                 <div className="mt-4 flex justify-end">
                   <Button variant="secondary" size="sm">Gerar Parcelas</Button>
                 </div>
               </CardContent>
             </Card>
          )}

          <Card>
            <CardHeader className="flex flex-row items-center justify-between">
              <CardTitle className="text-base">Preview das Parcelas</CardTitle>
              {condition === "custom" && !isConfirmed && (
                <Button size="sm" variant="outline">Adicionar Parcela</Button>
              )}
            </CardHeader>
            <CardContent>
              <div className="border rounded-md overflow-hidden">
                <Table>
                  <TableHeader>
                    <TableRow className="bg-muted/50">
                      <TableHead className="w-16">Parcela</TableHead>
                      <TableHead>Vencimento</TableHead>
                      <TableHead>Forma Prevista</TableHead>
                      <TableHead>Conta</TableHead>
                      <TableHead>Status</TableHead>
                      <TableHead className="text-right">Valor</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {installments.length === 0 ? (
                      <TableRow>
                        <TableCell colSpan={6} className="text-center p-6 text-muted-foreground">Nenhuma parcela gerada.</TableCell>
                      </TableRow>
                    ) : (
                      installments.map((inst: any, idx: number) => (
                        <TableRow key={idx}>
                          <TableCell className="font-medium">{inst.sequence || (idx + 1)}</TableCell>
                          <TableCell>{new Date(inst.dueDate || new Date()).toLocaleDateString("pt-BR")}</TableCell>
                          <TableCell>Boleto</TableCell>
                          <TableCell>Itaú C/C</TableCell>
                          <TableCell><Badge variant="outline">Pendente</Badge></TableCell>
                          <TableCell className="text-right font-medium">{formatBRL((inst.amount || 0) * 100)}</TableCell>
                        </TableRow>
                      ))
                    )}
                  </TableBody>
                </Table>
              </div>

              <div className="mt-6 flex flex-col md:flex-row items-center justify-between p-4 bg-muted/20 border rounded-lg">
                <div className="flex gap-6 text-sm">
                  <div>
                    <span className="text-muted-foreground">Valor Líquido: </span>
                    <span className="font-semibold">{formatBRL(netValue)}</span>
                  </div>
                  <div>
                    <span className="text-muted-foreground">Parcelado: </span>
                    <span className="font-semibold">{formatBRL(totalInstallments)}</span>
                  </div>
                  <div>
                    <span className="text-muted-foreground">Diferença: </span>
                    <span className={`font-semibold ${Math.abs(diff) > 0.01 ? 'text-rose-600' : 'text-emerald-600'}`}>
                      {formatBRL(diff)}
                    </span>
                  </div>
                </div>
                
                {!isConfirmed && (
                  <Button 
                    className="mt-4 md:mt-0 bg-primary" 
                    disabled={Math.abs(diff) > 0.01 || installments.length === 0}
                  >
                    Confirmar Plano Financeiro
                  </Button>
                )}
              </div>
            </CardContent>
          </Card>
          
          <div className="space-y-2">
            <Label>Observações Financeiras</Label>
            <Input disabled={isConfirmed} placeholder="Anotações internas para o contas a pagar..." />
          </div>
        </div>
      </div>
    </div>
  );
}

function KpiMini({ title, value, isAdd, isSub, isTotal, isNeutral }: { title: string, value: number, isAdd?: boolean, isSub?: boolean, isTotal?: boolean, isNeutral?: boolean }) {
  return (
    <Card className="shadow-sm">
      <CardHeader className="p-3 pb-1">
        <CardTitle className="text-[10px] font-medium text-muted-foreground uppercase tracking-wider">{title}</CardTitle>
      </CardHeader>
      <CardContent className="p-3 pt-1">
        <div className={`text-sm font-bold ${isAdd ? 'text-orange-600' : isSub ? 'text-green-600' : isTotal ? 'text-primary text-base' : 'text-foreground'}`}>
          {isAdd && '+'}{isSub && '-'}{formatBRL(value)}
        </div>
      </CardContent>
    </Card>
  );
}
