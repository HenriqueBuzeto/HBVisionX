import { useState } from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { useSubmitForApproval } from "../hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";
import { ShieldCheck } from "lucide-react";

interface SubmitApprovalModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  reconciliationId: string;
  version: number;
  onSuccess?: () => void;
}

export function SubmitApprovalModal({
  open,
  onOpenChange,
  reconciliationId,
  version,
  onSuccess
}: SubmitApprovalModalProps) {
  const submitMutation = useSubmitForApproval(reconciliationId);

  const handleSubmit = () => {
    submitMutation.mutate(version, {
      onSuccess: () => {
        toast.success("Conferência aprovada com sucesso!", {
          description: "Os lançamentos de contas a pagar e estoque estão sendo gerados."
        });
        onOpenChange(false);
        if (onSuccess) onSuccess();
      },
      onError: (err: any) => {
        if (err.status === 409) {
          toast.error("Conflito de Versão", {
            description: "Os dados foram alterados por outro usuário. Recarregue a página."
          });
        } else {
          toast.error("Erro ao aprovar conferência.", {
            description: err.detail || err.message
          });
        }
      }
    });
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[425px]">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2 text-emerald-600">
            <ShieldCheck className="h-5 w-5" />
            Gerar Contas a Pagar e Estoque
          </DialogTitle>
          <DialogDescription>
            Confirma a submissão desta conferência? Ao aprovar, o sistema irá atualizar o saldo de estoque e criar os títulos no financeiro.
          </DialogDescription>
        </DialogHeader>

        <div className="py-4">
          <p className="text-sm font-medium text-muted-foreground">
            Atenção: Esta ação é irreversível e bloqueará edições futuras.
          </p>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)} disabled={submitMutation.isPending}>
            Cancelar
          </Button>
          <Button onClick={handleSubmit} disabled={submitMutation.isPending} className="bg-emerald-600 hover:bg-emerald-700 text-white">
            {submitMutation.isPending ? "Aprovando..." : "Confirmar Aprovação Final"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
