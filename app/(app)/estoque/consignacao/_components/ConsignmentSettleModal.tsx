"use client";

import { useState } from "react";
import { toast } from "sonner";
import { DollarSign, CheckCircle2, ShieldCheck, AlertCircle } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { useConsignmentAgreements, ConsignmentAgreementDetail } from "@/hooks/useConsignmentAgreements";

interface SettleModalProps {
  agreement: ConsignmentAgreementDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export function ConsignmentSettleModal({ agreement, isOpen, onClose, onSuccess }: SettleModalProps) {
  const { settleConsignment } = useConsignmentAgreements();
  const [fiscalKey, setFiscalKey] = useState("");
  const [notes, setNotes] = useState("");

  if (!agreement) return null;

  const totalSoldValue = agreement.items.reduce((acc, i) => acc + i.soldQuantity * i.unitAgreedPrice, 0);
  const commissionVal = (totalSoldValue * agreement.commissionPercentage) / 100;
  const netPayableOrReceivable = totalSoldValue - commissionVal;

  const isInbound = agreement.modality === "INBOUND_CONSIGNMENT";

  const handleSettle = async () => {
    try {
      await settleConsignment.mutateAsync({
        id: agreement.id,
        fiscalDocumentKey: fiscalKey.trim() || undefined,
        notes: notes.trim() || undefined
      });

      toast.success(
        isInbound
          ? "Acerto financeiro concluído! Título gerado no Contas a Pagar."
          : "Acerto financeiro concluído! Título gerado no Contas a Receber."
      );
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao liquidar acerto financeiro.");
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <DollarSign className="h-5 w-5 text-emerald-600" />
            Acerto Financeiro de Consignação
          </DialogTitle>
          <DialogDescription>
            Contrato {agreement.agreementNumber} • {isInbound ? agreement.supplierName : agreement.partnerBranchName}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          {/* Demonstrativo Financeiro */}
          <div className="p-3 bg-muted/40 border rounded-lg space-y-2">
            <div className="font-semibold text-xs flex items-center justify-between border-b pb-1.5">
              <span>Demonstrativo de Liquidação</span>
              <span className="font-mono text-muted-foreground">{agreement.commissionPercentage}% comissão</span>
            </div>
            <div className="flex justify-between items-center text-muted-foreground">
              <span>Total de Mercadorias Vendidas:</span>
              <span className="font-semibold text-foreground">R$ {totalSoldValue.toFixed(2)}</span>
            </div>
            <div className="flex justify-between items-center text-muted-foreground">
              <span>Comissão Pactuada:</span>
              <span className="font-semibold text-emerald-600">- R$ {commissionVal.toFixed(2)}</span>
            </div>
            <div className="flex justify-between items-center pt-1.5 border-t font-bold text-sm">
              <span className="text-foreground">
                {isInbound ? "Líquido a Pagar (Contas a Pagar):" : "Líquido a Receber (Contas a Receber):"}
              </span>
              <span className="text-primary text-base">R$ {netPayableOrReceivable.toFixed(2)}</span>
            </div>
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Chave da NF-e de Venda / Compra (Opcional)</Label>
            <Input
              placeholder="44 dígitos da NF-e..."
              className="font-mono text-xs"
              value={fiscalKey}
              maxLength={44}
              onChange={e => setFiscalKey(e.target.value)}
            />
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Observações do Acerto</Label>
            <Textarea
              placeholder="Instruções de pagamento, dados bancários ou referências..."
              rows={2}
              value={notes}
              onChange={e => setNotes(e.target.value)}
            />
          </div>

          <div className="p-2.5 bg-blue-500/10 border border-blue-500/20 text-blue-900 dark:text-blue-300 rounded-lg flex items-start gap-2">
            <CheckCircle2 className="h-4 w-4 shrink-0 mt-0.5" />
            <div className="text-[11px] leading-relaxed">
              O backend criará o título financeiro real vinculado com rastreabilidade auditável e chave única de idempotência.
            </div>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-emerald-600 hover:bg-emerald-700"
            disabled={settleConsignment.isPending}
            onClick={handleSettle}
          >
            {settleConsignment.isPending ? "Processando..." : "Confirmar Acerto Financeiro"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
