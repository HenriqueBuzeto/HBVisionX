"use client";

import { useState } from "react";
import { 
  Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter 
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { reconciliationKeys } from "../hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";
import { formatBRL } from "@/lib/finance/money";
import { PurchaseReconciliation, PurchaseReconciliationItem } from "../types/purchase-reconciliation";

interface CostApportionmentModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  reconciliation: PurchaseReconciliation;
  items: PurchaseReconciliationItem[];
  defaultCostType?: string;
}

export function CostApportionmentModal({
  open,
  onOpenChange,
  reconciliation,
  items,
  defaultCostType = "FREIGHT"
}: CostApportionmentModalProps) {
  const queryClient = useQueryClient();
  const [costType, setCostType] = useState(defaultCostType);
  const [allocationMethod, setAllocationMethod] = useState("BY_VALUE");
  const [sourceAmount, setSourceAmount] = useState("");
  
  // State for manual allocation
  const [manualAllocations, setManualAllocations] = useState<{ [itemId: string]: string }>({});

  const applyMutation = useMutation({
    mutationFn: async () => {
      const parsedAmount = parseFloat(sourceAmount.replace(",", "."));
      if (isNaN(parsedAmount) || parsedAmount <= 0) {
        throw new Error("Valor inválido");
      }

      let reqManualAllocations = undefined;
      
      if (allocationMethod === "MANUAL") {
        reqManualAllocations = items.map(i => {
          const val = parseFloat((manualAllocations[i.id] || "0").replace(",", "."));
          return { reconciliationItemId: i.id, amount: isNaN(val) ? 0 : val };
        });
        
        const sum = reqManualAllocations.reduce((acc, curr) => acc + curr.amount, 0);
        // We use a small epsilon to compare floats just in case
        if (Math.abs(sum - parsedAmount) > 0.01) {
          throw new Error(`A soma dos rateios manuais (${formatBRL(sum)}) não bate com o valor total (${formatBRL(parsedAmount)}).`);
        }
      }

      const res = await fetch(`/api/purchase-reconciliations/${reconciliation.id}/cost-composition/apply`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          reconciliationId: reconciliation.id,
          expectedVersion: reconciliation.version,
          costType,
          allocationMethod,
          sourceAmount: parsedAmount,
          manualAllocations: reqManualAllocations
        })
      });

      if (!res.ok) {
        const err = await res.text();
        throw new Error(err || "Falha ao aplicar rateio");
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.detail(reconciliation.id) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.items(reconciliation.id) });
      queryClient.invalidateQueries({ queryKey: reconciliationKeys.history(reconciliation.id) });
      toast.success("Rateio aplicado com sucesso!");
      onOpenChange(false);
      
      // Reset form
      setSourceAmount("");
      setManualAllocations({});
    },
    onError: (error: Error) => {
      toast.error(error.message);
    }
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    applyMutation.mutate();
  };

  const handleManualAllocationChange = (itemId: string, value: string) => {
    setManualAllocations(prev => ({
      ...prev,
      [itemId]: value
    }));
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[600px]">
        <DialogHeader>
          <DialogTitle>Aplicar Custo Adicional / Rateio</DialogTitle>
          <DialogDescription>
            Adicione frete, seguro, outras despesas ou descontos à nota e distribua o valor pelos itens.
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-6 pt-4">
          <div className="grid grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label>Tipo de Custo</Label>
              <Select value={costType} onValueChange={setCostType}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="FREIGHT">Frete</SelectItem>
                  <SelectItem value="INSURANCE">Seguro</SelectItem>
                  <SelectItem value="OTHER_EXPENSE">Outras Despesas</SelectItem>
                  <SelectItem value="GLOBAL_DISCOUNT">Desconto Global</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-2">
              <Label>Método de Rateio</Label>
              <Select value={allocationMethod} onValueChange={setAllocationMethod}>
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="BY_VALUE">Proporcional ao Valor</SelectItem>
                  <SelectItem value="BY_QUANTITY">Proporcional à Quantidade</SelectItem>
                  <SelectItem value="BY_WEIGHT">Proporcional ao Peso</SelectItem>
                  <SelectItem value="MANUAL">Manual</SelectItem>
                </SelectContent>
              </Select>
            </div>
            
            <div className="col-span-2 space-y-2">
              <Label>Valor Total (R$)</Label>
              <Input 
                type="number"
                step="0.01"
                min="0"
                placeholder="0.00"
                value={sourceAmount}
                onChange={e => setSourceAmount(e.target.value)}
                required
              />
            </div>
          </div>

          {allocationMethod === "MANUAL" && (
            <div className="space-y-2 border rounded-md p-4 bg-muted/20 max-h-[250px] overflow-y-auto">
              <Label>Distribuição Manual</Label>
              <div className="space-y-3 mt-2">
                {items.map(item => (
                  <div key={item.id} className="flex items-center gap-3">
                    <div className="flex-1 text-sm">
                      <p className="font-medium truncate">{item.name}</p>
                      <p className="text-muted-foreground text-xs">SKU: {item.sku}</p>
                    </div>
                    <div className="w-32">
                      <Input
                        type="number"
                        step="0.01"
                        min="0"
                        placeholder="0.00"
                        value={manualAllocations[item.id] || ""}
                        onChange={e => handleManualAllocationChange(item.id, e.target.value)}
                        className="h-8"
                      />
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" type="button" onClick={() => onOpenChange(false)} disabled={applyMutation.isPending}>
              Cancelar
            </Button>
            <Button type="submit" disabled={applyMutation.isPending || !sourceAmount}>
              {applyMutation.isPending ? "Aplicando..." : "Aplicar Rateio"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
