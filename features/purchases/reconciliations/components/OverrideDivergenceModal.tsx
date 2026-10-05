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
import { useOverrideDivergence } from "../hooks/usePurchaseReconciliationWorkflow";
import { toast } from "sonner";
import { AlertTriangle, AlertOctagon } from "lucide-react";

interface OverrideDivergenceModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  reconciliationId: string;
  divergence: PurchaseReconciliationDivergence | null;
  onSuccess?: () => void;
}

export function OverrideDivergenceModal({
  open,
  onOpenChange,
  reconciliationId,
  divergence,
  onSuccess
}: OverrideDivergenceModalProps) {
  const [justification, setJustification] = useState("");
  const [reasonCode, setReasonCode] = useState("MANAGEMENT_DECISION");
  const [confirmRiskAcceptance, setConfirmRiskAcceptance] = useState(false);

  const overrideMutation = useOverrideDivergence(reconciliationId, divergence?.id || "");

  if (!divergence) return null;

  const handleOverride = () => {
    if (!justification.trim()) {
      toast.error("Justificativa obrigatória para Override.");
      return;
    }
    
    if (!confirmRiskAcceptance) {
      toast.error("Você deve confirmar a assunção de risco.");
      return;
    }

    overrideMutation.mutate(
      {
        version: divergence.sourceVersion,
        reasonCode,
        justification,
        confirmRiskAcceptance
      },
      {
        onSuccess: () => {
          toast.success("Divergência aceita por Override. Auditoria gerada.");
          onOpenChange(false);
          setJustification("");
          setConfirmRiskAcceptance(false);
          if (onSuccess) onSuccess();
        },
        onError: (err: any) => {
          if (err.status === 409) {
            toast.error("Conflito de Versão", {
              description: "Os dados foram alterados por outro usuário. Recarregue a página."
            });
          } else {
            toast.error("Erro ao aceitar divergência.", {
              description: err.detail || err.message
            });
          }
        }
      }
    );
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[450px]">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2 text-rose-600">
            <AlertOctagon className="h-5 w-5" />
            Override de Divergência
          </DialogTitle>
          <DialogDescription className="text-rose-600/80">
            Atenção: Você está ignorando um bloqueio do sistema (código {divergence.code}). Esta ação será registrada no log de auditoria permanente com a sua assinatura.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          <div className="bg-rose-500/10 p-3 rounded-lg border border-rose-500/20 text-sm space-y-2 text-rose-900 dark:text-rose-300">
            <div className="flex items-start gap-2">
              <AlertTriangle className="h-4 w-4 mt-0.5 shrink-0" />
              <p>O aceite manual sem resolução afeta relatórios de margem e confiabilidade de estoque.</p>
            </div>
          </div>

          <div className="space-y-2">
            <label className="text-sm font-semibold">Motivo do Override</label>
            <select 
              className="flex h-10 w-full items-center justify-between rounded-md border border-input bg-background px-3 py-2 text-sm ring-offset-background placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              value={reasonCode}
              onChange={(e) => setReasonCode(e.target.value)}
            >
              <option value="MANAGEMENT_DECISION">Decisão Gerencial</option>
              <option value="AGREEMENT_WITH_SUPPLIER">Acordo Direto com Fornecedor</option>
              <option value="URGENT_INVENTORY_RELEASE">Liberação Urgente de Estoque</option>
              <option value="KNOWN_SYSTEM_ISSUE">Problema Sistêmico Conhecido</option>
            </select>
          </div>

          <div className="space-y-2">
            <label className="text-sm font-semibold">Justificativa Detalhada (Obrigatório para Auditoria)</label>
            <textarea
              className="flex min-h-[80px] w-full rounded-md border border-input bg-background px-3 py-2 text-sm ring-offset-background placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              placeholder="Descreva o contexto, quem autorizou e os impactos assumidos..."
              value={justification}
              onChange={(e) => setJustification(e.target.value)}
            />
          </div>

          <div className="flex items-start gap-3 mt-4">
            <input 
              type="checkbox" 
              id="confirmRisk" 
              className="mt-1 h-4 w-4 shrink-0 rounded-sm border-primary ring-offset-background focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50"
              checked={confirmRiskAcceptance}
              onChange={(e) => setConfirmRiskAcceptance(e.target.checked)}
            />
            <label htmlFor="confirmRisk" className="text-sm font-medium leading-none peer-disabled:cursor-not-allowed peer-disabled:opacity-70">
              Declaro que compreendo os riscos contábeis e fiscais de ignorar esta divergência e assumo a responsabilidade pela liberação.
            </label>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)} disabled={overrideMutation.isPending}>
            Cancelar
          </Button>
          <Button onClick={handleOverride} disabled={overrideMutation.isPending} className="bg-rose-600 hover:bg-rose-700 text-white">
            {overrideMutation.isPending ? "Registrando Override..." : "Confirmar e Assumir Risco"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
