"use client";

import { useState } from "react";
import { toast } from "sonner";
import { Ban, AlertTriangle } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { Label } from "@/components/ui/label";
import { useConsignmentAgreements, ConsignmentAgreementDetail } from "@/hooks/useConsignmentAgreements";

interface CancelModalProps {
  agreement: ConsignmentAgreementDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export function ConsignmentCancelModal({ agreement, isOpen, onClose, onSuccess }: CancelModalProps) {
  const { cancelConsignment } = useConsignmentAgreements();
  const [reason, setReason] = useState("");

  if (!agreement) return null;

  const totalSold = agreement.items.reduce((acc, i) => acc + i.soldQuantity, 0);

  const handleCancel = async () => {
    try {
      await cancelConsignment.mutateAsync({
        id: agreement.id,
        reason: reason.trim() || undefined
      });

      toast.success("Contrato de consignação cancelado com sucesso.");
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao cancelar contrato.");
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2 text-destructive">
            <Ban className="h-5 w-5" />
            Cancelar Contrato de Consignação
          </DialogTitle>
          <DialogDescription>
            Contrato {agreement.agreementNumber}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-destructive/10 border border-destructive/20 text-destructive rounded-lg flex items-start gap-2">
            <AlertTriangle className="h-4 w-4 shrink-0 mt-0.5" />
            <div className="leading-relaxed">
              <strong>Atenção:</strong> O cancelamento é irreversível.
              {totalSold > 0 ? (
                <span className="block mt-1 font-semibold">
                  Aviso: Este contrato possui vendas registradas ({totalSold} un). O cancelamento só será permitido se não houver títulos pendentes.
                </span>
              ) : (
                <span className="block mt-1">
                  Qualquer saldo físico ainda em custódia deverá ser previamente devolvido ou baixado no estoque.
                </span>
              )}
            </div>
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Motivo do Cancelamento</Label>
            <Textarea
              placeholder="Descreva a justificativa para auditoria..."
              rows={3}
              value={reason}
              onChange={e => setReason(e.target.value)}
            />
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Voltar
          </Button>
          <Button
            size="sm"
            variant="destructive"
            disabled={cancelConsignment.isPending}
            onClick={handleCancel}
          >
            {cancelConsignment.isPending ? "Cancelando..." : "Confirmar Cancelamento"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
