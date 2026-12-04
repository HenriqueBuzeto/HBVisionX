"use client";

import { useState } from "react";
import { toast } from "sonner";
import { Send, FileText, CheckCircle2, ShieldCheck, AlertCircle } from "lucide-react";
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
import { useConsignmentAgreements, ConsignmentAgreementDetail } from "@/hooks/useConsignmentAgreements";

interface ActivateModalProps {
  agreement: ConsignmentAgreementDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export function ConsignmentActivateModal({ agreement, isOpen, onClose, onSuccess }: ActivateModalProps) {
  const { activateConsignment } = useConsignmentAgreements();
  const [fiscalKey, setFiscalKey] = useState("");

  if (!agreement) return null;

  const isInbound = agreement.modality === "INBOUND_CONSIGNMENT";
  const totalQty = agreement.items.reduce((acc, i) => acc + i.agreedQuantity, 0);

  const handleActivate = async () => {
    try {
      await activateConsignment.mutateAsync({
        id: agreement.id,
        fiscalDocumentKey: fiscalKey.trim() || undefined
      });

      toast.success(
        isInbound
          ? "Mercadorias recebidas e custódia registrada no Ledger com sucesso!"
          : "Remessa expedida e saldo próprio transferido para posse do parceiro!"
      );
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao ativar contrato de consignação.");
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Send className="h-5 w-5 text-blue-600" />
            {isInbound ? "Recebimento Físico de Mercadorias" : "Expedição de Remessa Consignada"}
          </DialogTitle>
          <DialogDescription>
            Contrato {agreement.agreementNumber} • {isInbound ? agreement.supplierName : agreement.partnerBranchName}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-blue-500/10 border border-blue-500/20 text-blue-900 dark:text-blue-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <CheckCircle2 className="h-4 w-4" />
              Impacto no Ledger de Estoque
            </div>
            <p className="text-[11px] leading-relaxed">
              {isInbound ? (
                <>
                  Entrada de <strong>{totalQty} unidades</strong> no depósito <em>{agreement.warehouseName}</em>.
                  O estoque é classificado como <strong>custódia de terceiros</strong>, sem incremento no patrimônio próprio.
                </>
              ) : (
                <>
                  Saída física de <strong>{totalQty} unidades</strong> do depósito <em>{agreement.warehouseName}</em>.
                  As mercadorias continuam registradas no <strong>ativo da empresa</strong> em poder de terceiros.
                </>
              )}
            </p>
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Chave de Acesso da NF-e (Opcional / Conforme SEFAZ)</Label>
            <Input
              placeholder="44 dígitos da NF-e de remessa ou entrada..."
              className="font-mono text-xs"
              value={fiscalKey}
              maxLength={44}
              onChange={e => setFiscalKey(e.target.value)}
            />
            <p className="text-[10px] text-muted-foreground">
              A chave informada será submetida às regras de autorização fiscal da operação.
            </p>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-blue-600 hover:bg-blue-700"
            disabled={activateConsignment.isPending}
            onClick={handleActivate}
          >
            {activateConsignment.isPending ? "Processando..." : isInbound ? "Confirmar Recebimento" : "Confirmar Expedição"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
