"use client";

import { useState } from "react";
import { toast } from "sonner";
import { Send, FileText, CheckCircle2, ShieldAlert } from "lucide-react";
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
import { Checkbox } from "@/components/ui/checkbox";
import { useOpticalConditionals, OpticalConditionalDetail } from "@/hooks/useOpticalConditionals";

interface DispatchModalProps {
  conditional: OpticalConditionalDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export function DispatchModal({ conditional, isOpen, onClose, onSuccess }: DispatchModalProps) {
  const { dispatchConditional } = useOpticalConditionals();
  const [termAccepted, setTermAccepted] = useState(false);
  const [signerDocument, setSignerDocument] = useState("");

  const handleDispatch = async () => {
    if (!conditional) return;
    if (!termAccepted) {
      toast.error("É obrigatório confirmar a aceitação do termo de responsabilidade.");
      return;
    }

    try {
      // Gera hash de auditoria do termo assinado
      const hash = `TERMO_CONDICIONAL_${conditional.id}_${Date.now()}`;
      await dispatchConditional.mutateAsync({
        id: conditional.id,
        termAcceptedHash: hash
      });
      toast.success("Condicional despachada com sucesso! Saída física registrada no Ledger.");
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao despachar condicional.");
    }
  };

  if (!conditional) return null;

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Send className="h-5 w-5 text-blue-600" />
            Despachar Armações para o Cliente
          </DialogTitle>
          <DialogDescription>
            Condicional {conditional.conditionalNumber} - {conditional.customerName}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-blue-500/10 border border-blue-500/20 text-blue-900 dark:text-blue-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <FileText className="h-4 w-4" />
              Impacto no Estoque
            </div>
            <p className="text-[11px] leading-relaxed">
              Ao confirmar o despacho, <strong>{conditional.items.reduce((acc, i) => acc + i.deliveredQuantity, 0)} armações</strong> terão
              saída física imediata do depósito <em>{conditional.warehouseName}</em> via Ledger oficial (CONDITIONAL_OUT).
            </p>
          </div>

          <div className="space-y-2">
            <Label>CPF / Documento do Portador que retirou as armações</Label>
            <Input
              placeholder={conditional.customerDocument || "CPF do cliente ou autorizado"}
              value={signerDocument}
              onChange={e => setSignerDocument(e.target.value)}
            />
          </div>

          <div className="flex items-start gap-2.5 p-3 border rounded-lg bg-card">
            <Checkbox
              id="term-check"
              checked={termAccepted}
              onCheckedChange={checked => setTermAccepted(!!checked)}
            />
            <div className="space-y-1">
              <Label htmlFor="term-check" className="font-semibold cursor-pointer">
                Termo de Responsabilidade Assinado
              </Label>
              <p className="text-[11px] text-muted-foreground leading-relaxed">
                Declaro que o cliente assinou o termo de guarda e devolução com prazo de vencimento em{" "}
                <strong>{new Date(conditional.dueDate).toLocaleDateString()}</strong>.
              </p>
            </div>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-blue-600 hover:bg-blue-700"
            disabled={!termAccepted || dispatchConditional.isPending}
            onClick={handleDispatch}
          >
            {dispatchConditional.isPending ? "Despachando..." : "Confirmar Saída Física"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
