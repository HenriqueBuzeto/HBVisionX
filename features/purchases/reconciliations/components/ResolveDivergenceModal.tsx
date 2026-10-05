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
import { PurchaseReconciliationDivergence } from "../types/purchase-reconciliation";
import { useResolveDivergence } from "../hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";
import { formatBRL } from "@/lib/finance/money";
import { CheckCircle2, AlertOctagon } from "lucide-react";

interface ResolveDivergenceModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  reconciliationId: string;
  divergence: PurchaseReconciliationDivergence | null;
  onSuccess?: () => void;
}

export function ResolveDivergenceModal({
  open,
  onOpenChange,
  reconciliationId,
  divergence,
  onSuccess
}: ResolveDivergenceModalProps) {
  const [reason, setReason] = useState("");
  const [resolutionType, setResolutionType] = useState("ADJUST_TO_ACTUAL");

  const resolveMutation = useResolveDivergence(reconciliationId, divergence?.id || "");

  if (!divergence) return null;

  const handleResolve = () => {
    if (!reason.trim()) {
      toast.error("Por favor, preencha a justificativa.");
      return;
    }

    resolveMutation.mutate(
      {
        version: divergence.sourceVersion,
        resolutionType,
        reason
      },
      {
        onSuccess: () => {
          toast.success("Divergência resolvida com sucesso.");
          onOpenChange(false);
          setReason("");
          if (onSuccess) onSuccess();
        },
        onError: (err: any) => {
          if (err.status === 409) {
            toast.error("Conflito de Versão", {
              description: "Os dados da divergência foram alterados por outro usuário. Recarregue a página."
            });
          } else {
            toast.error("Erro ao resolver divergência.", {
              description: err.detail || err.message
            });
          }
        }
      }
    );
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[425px]">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <CheckCircle2 className="h-5 w-5 text-emerald-500" />
            Resolver Divergência
          </DialogTitle>
          <DialogDescription>
            Defina como esta divergência ({divergence.code}) deve ser tratada no sistema financeiro/estoque.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          <div className="bg-muted/30 p-3 rounded-lg border text-sm space-y-2">
            <div className="flex justify-between">
              <span className="text-muted-foreground">Valor Esperado:</span>
              <span className="font-bold">{formatBRL(divergence.expectedValue * 100)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-muted-foreground">Valor Real (XML/Físico):</span>
              <span className="font-bold">{formatBRL(divergence.actualValue * 100)}</span>
            </div>
            <div className="flex justify-between text-rose-500 pt-2 border-t mt-2">
              <span className="font-semibold">Diferença:</span>
              <span className="font-bold">{formatBRL(divergence.absoluteDifference * 100)}</span>
            </div>
          </div>

          <div className="space-y-2">
            <label className="text-sm font-semibold">Tipo de Resolução</label>
            <select 
              className="flex h-10 w-full items-center justify-between rounded-md border border-input bg-background px-3 py-2 text-sm ring-offset-background placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              value={resolutionType}
              onChange={(e) => setResolutionType(e.target.value)}
            >
              <option value="ADJUST_TO_ACTUAL">Ajustar Sistema para o Valor Real</option>
              <option value="IGNORE_DIFFERENCE">Ignorar Diferença (Perda)</option>
              <option value="CHARGE_SUPPLIER">Debitar Fornecedor</option>
            </select>
          </div>

          <div className="space-y-2">
            <label className="text-sm font-semibold">Justificativa da Resolução</label>
            <textarea
              className="flex min-h-[80px] w-full rounded-md border border-input bg-background px-3 py-2 text-sm ring-offset-background placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              placeholder="Ex: Valor realizado acordado via e-mail com o fornecedor..."
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)} disabled={resolveMutation.isPending}>
            Cancelar
          </Button>
          <Button onClick={handleResolve} disabled={resolveMutation.isPending}>
            {resolveMutation.isPending ? "Salvando..." : "Confirmar Resolução"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
