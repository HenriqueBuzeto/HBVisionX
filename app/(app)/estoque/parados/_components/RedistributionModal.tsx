"use client";

import { useState } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Badge } from "@/components/ui/badge";
import { DeadStockItem, RedistributionOpportunity, RequestRedistributionInput } from "@/hooks/useDeadStock";
import { toast } from "sonner";
import { ArrowRightLeft, ShieldAlert } from "lucide-react";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: DeadStockItem | null;
  opportunity: RedistributionOpportunity | null;
  onConfirm: (input: RequestRedistributionInput) => Promise<any>;
}

export function RedistributionModal({
  open,
  onOpenChange,
  item,
  opportunity,
  onConfirm,
}: Props) {
  const [quantity, setQuantity] = useState<number>(0);
  const [justification, setJustification] = useState<string>("");
  const [submitting, setSubmitting] = useState<boolean>(false);

  const handleOpen = (newOpen: boolean) => {
    if (newOpen && opportunity) {
      setQuantity(opportunity.suggestedTransferQuantity);
      setJustification(opportunity.justification);
    }
    onOpenChange(newOpen);
  };

  const handleExecute = async () => {
    if (!item || !opportunity) return;

    if (quantity <= 0) {
      toast.error("A quantidade a transferir deve ser maior que zero.");
      return;
    }

    if (quantity > item.availableQuantity) {
      toast.error(`A quantidade solicitada (${quantity}) excede o saldo elegível (${item.availableQuantity} un).`);
      return;
    }

    if (!opportunity.isSameCompany) {
      toast.error("Remanejamento bloqueado: Esta operação requer fluxo comercial de Venda Intercompany devido a raízes de CNPJ distintas.");
      return;
    }

    setSubmitting(true);
    try {
      await onConfirm({
        productId: item.productId,
        sourceBranchId: item.branchId,
        targetBranchId: opportunity.targetBranchId,
        quantity,
        justification,
      });

      toast.success("Solicitação de transferência gerada com sucesso!");
      onOpenChange(false);
    } catch (err: any) {
      toast.error(err.message || "Erro ao processar transferência");
    } finally {
      setSubmitting(false);
    }
  };

  if (!item || !opportunity) return null;

  return (
    <Dialog open={open} onOpenChange={handleOpen}>
      <DialogContent className="sm:max-w-[550px] p-0 overflow-hidden bg-background">
        <DialogHeader className="px-6 py-4 border-b bg-muted/20">
          <DialogTitle className="text-lg font-semibold flex items-center gap-2">
            <ArrowRightLeft className="h-5 w-5 text-primary" />
            Remanejamento de Estoque Ocioso
          </DialogTitle>
          <p className="text-xs text-muted-foreground mt-1">
            {item.productName} ({item.productSku || "Sem SKU"})
          </p>
        </DialogHeader>

        <div className="p-6 space-y-4">
          <div className="rounded-lg border p-3 bg-muted/10 space-y-2 text-xs">
            <div className="flex justify-between">
              <span className="text-muted-foreground">Origem (Sobra/Parado):</span>
              <strong className="text-foreground">{item.branchName}</strong>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Destino (Demanda):</span>
              <strong className="text-foreground">{opportunity.targetBranchName}</strong>
            </div>
            <div className="flex justify-between items-center pt-1 border-t">
              <span className="text-muted-foreground">Classificação Fiscal:</span>
              <Badge variant="outline" className={opportunity.isSameCompany ? "text-emerald-600 border-emerald-500/30" : "text-amber-600 border-amber-500/30"}>
                {opportunity.isSameCompany ? "Mesmo Titular (Transferência)" : "CNPJ Diferente (Venda Intercompany Exigida)"}
              </Badge>
            </div>
          </div>

          {!opportunity.isSameCompany && (
            <div className="rounded-lg border border-amber-500/30 bg-amber-500/5 p-3 flex gap-2 text-xs text-amber-700 dark:text-amber-400">
              <ShieldAlert className="h-4 w-4 shrink-0 text-amber-500" />
              <span>
                As filiais pertencem a pessoas jurídicas diferentes. A transferência física direta não é permitida sem faturamento comercial intercompany com emissão de NF-e correspondente.
              </span>
            </div>
          )}

          <div className="space-y-1.5">
            <Label>Quantidade a Remanejar</Label>
            <Input
              type="number"
              min="1"
              max={item.availableQuantity}
              step="any"
              value={quantity}
              onChange={(e) => setQuantity(Number(e.target.value))}
            />
            <p className="text-xs text-muted-foreground">
              Disponível na origem: <strong>{item.availableQuantity} un</strong> | Sugerido: <strong>{opportunity.suggestedTransferQuantity} un</strong>
            </p>
          </div>

          <div className="space-y-1.5">
            <Label>Justificativa Registrada em Auditoria</Label>
            <Textarea
              rows={2}
              value={justification}
              onChange={(e) => setJustification(e.target.value)}
            />
          </div>
        </div>

        <DialogFooter className="px-6 py-3 border-t bg-muted/10">
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            Cancelar
          </Button>
          <Button
            disabled={submitting || !opportunity.isSameCompany}
            onClick={handleExecute}
          >
            {submitting ? "Processando..." : "Confirmar Solicitação de Transferência"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
