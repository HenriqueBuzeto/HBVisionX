"use client";

import { useEffect, useState } from "react";
import { AlertCircle, ShieldAlert, CheckCircle2, Lock, Send, RefreshCcw } from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";

type CreditDecision = "APPROVED" | "BLOCKED" | "REQUIRES_APPROVAL" | "MANUAL_REVIEW";

type CreditEvaluationResult = {
  decision: CreditDecision;
  reasonCodes: string[];
  approvedLimit: number;
  currentExposure: number;
  reservedExposure: number;
  availableCredit: number;
  requestedCreditAmount: number;
  projectedExposure: number;
  excessAmount: number;
  score: number;
  riskClass: string;
  policyVersion: string;
  requiresApproval: boolean;
};

export function PdvCreditGuard({
  tenantId,
  customerId,
  branchId,
  requestedAmount,
  paymentMethodCode,
  saleDraftId,
  onReservationCreated
}: {
  tenantId: string;
  customerId: string;
  branchId?: string;
  requestedAmount: number;
  paymentMethodCode: string;
  saleDraftId: string;
  onReservationCreated: (reservationId: string) => void;
}) {
  const [evaluating, setEvaluating] = useState(false);
  const [reserving, setReserving] = useState(false);
  const [submittingApproval, setSubmittingApproval] = useState(false);
  const [result, setResult] = useState<CreditEvaluationResult | null>(null);

  const isCreditMethod = paymentMethodCode === "CARNE_PROPRIO" || paymentMethodCode === "BOLETO_FATURADO" || paymentMethodCode === "CREDIARIO_PROPRIO";

  const evaluateCredit = async () => {
    if (!isCreditMethod) return;

    setEvaluating(true);
    try {
      const res = await fetch(`/api/v1/customers/${customerId}/credit/evaluate`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId,
          customerId,
          branchId,
          requestedCreditAmount: requestedAmount,
          paymentMethodCode,
          saleDraftId,
          idempotencyKey: `IDEM-EVAL-${saleDraftId}`
        })
      });

      if (res.ok) {
        const json = await res.json();
        setResult(json);
      } else {
        toast.error("Falha ao avaliar crédito do cliente no motor de risco.");
      }
    } catch (err) {
      toast.error("Erro de comunicação com o serviço de crédito.");
    } finally {
      setEvaluating(false);
    }
  };

  useEffect(() => {
    evaluateCredit();
  }, [customerId, requestedAmount, paymentMethodCode]);

  const handleCreateReservation = async () => {
    setReserving(true);
    try {
      const res = await fetch(`/api/v1/customers/${customerId}/credit/reservations`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId,
          customerId,
          branchId,
          amount: requestedAmount,
          saleDraftId,
          idempotencyKey: `IDEM-RES-${saleDraftId}`,
          expirationMinutes: 15
        })
      });

      if (res.ok) {
        const json = await res.json();
        toast.success("Reserva transacional de crédito criada com sucesso (Anti-Overbooking)!");
        onReservationCreated(json.reservationId);
      } else if (res.status === 409) {
        toast.error("Conflito de concorrência/exposição alterada. Atualizando avaliação...");
        evaluateCredit();
      } else {
        toast.error("Não foi possível criar a reserva de crédito.");
      }
    } catch (err) {
      toast.error("Erro ao criar reserva de crédito.");
    } finally {
      setReserving(false);
    }
  };

  const handleSubmitException = async () => {
    setSubmittingApproval(true);
    try {
      const res = await fetch(
        `/api/v1/customers/${customerId}/credit/exceptions/submit-for-approval?tenantId=${tenantId}&branchId=${branchId || ""}&requestedAmount=${requestedAmount}&saleDraftId=${saleDraftId}`,
        { method: "POST" }
      );

      if (res.ok) {
        toast.success("Solicitação de exceção enviada para a Governança de Alçadas com sucesso!");
        evaluateCredit();
      } else {
        toast.error("Falha ao enviar exceção para aprovação.");
      }
    } catch (err) {
      toast.error("Erro ao processar solicitação.");
    } finally {
      setSubmittingApproval(false);
    }
  };

  if (!isCreditMethod) {
    return (
      <div className="bg-emerald-500/10 border border-emerald-500/20 text-emerald-600 dark:text-emerald-400 p-3.5 rounded-xl flex items-center justify-between text-xs font-semibold">
        <div className="flex items-center gap-2">
          <CheckCircle2 className="w-4 h-4 text-emerald-500" />
          <span>Venda à vista / Liquidação imediata — Não consome limite de crédito.</span>
        </div>
      </div>
    );
  }

  if (evaluating) {
    return (
      <div className="p-4 bg-card border border-border rounded-xl flex items-center justify-between text-xs text-muted-foreground">
        <div className="flex items-center gap-2">
          <RefreshCcw className="w-4 h-4 animate-spin text-primary" />
          <span>Consultando motor de risco e saldo disponível de crédito...</span>
        </div>
      </div>
    );
  }

  if (!result) return null;

  return (
    <div className="space-y-3">
      {result.decision === "APPROVED" && (
        <div className="bg-emerald-500/10 border border-emerald-500/30 text-emerald-600 dark:text-emerald-400 p-4 rounded-xl space-y-3">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-2 text-xs font-bold">
              <CheckCircle2 className="w-4 h-4 text-emerald-500" />
              <span>Crédito Aprovado para a Venda</span>
            </div>
            <span className="text-[11px] font-mono bg-emerald-500/20 px-2 py-0.5 rounded-full">
              Score: {result.score} ({result.riskClass})
            </span>
          </div>

          <div className="grid grid-cols-3 gap-2 text-[11px] border-t border-emerald-500/20 pt-2">
            <div>
              <span className="text-muted-foreground block">Limite Aprovado</span>
              <span className="font-semibold">R$ {result.approvedLimit.toLocaleString("pt-BR")}</span>
            </div>
            <div>
              <span className="text-muted-foreground block">Crédito Disponível</span>
              <span className="font-semibold text-emerald-500">R$ {result.availableCredit.toLocaleString("pt-BR")}</span>
            </div>
            <div>
              <span className="text-muted-foreground block">Valor Solicitado</span>
              <span className="font-semibold">R$ {result.requestedCreditAmount.toLocaleString("pt-BR")}</span>
            </div>
          </div>

          <Button
            size="sm"
            onClick={handleCreateReservation}
            disabled={reserving}
            className="w-full h-8 text-xs bg-emerald-600 hover:bg-emerald-700 text-white gap-1.5"
          >
            <Lock className="w-3.5 h-3.5" />
            {reserving ? "Reservando Limite..." : "Criar Reserva Transacional Anti-Overbooking"}
          </Button>
        </div>
      )}

      {result.decision === "BLOCKED" && (
        <div className="bg-rose-500/10 border border-rose-500/30 text-rose-600 dark:text-rose-400 p-4 rounded-xl space-y-2">
          <div className="flex items-center gap-2 text-xs font-bold">
            <ShieldAlert className="w-4 h-4 text-rose-500" />
            <span>Crédito Bloqueado pelo Motor de Risco</span>
          </div>
          <p className="text-[11px] text-muted-foreground">
            O cadastro do cliente encontra-se suspenso ou bloqueado administrativamente. Vendas a prazo estão vedadas.
          </p>
        </div>
      )}

      {(result.decision === "REQUIRES_APPROVAL" || result.decision === "MANUAL_REVIEW") && (
        <div className="bg-amber-500/10 border border-amber-500/30 text-amber-600 dark:text-amber-400 p-4 rounded-xl space-y-3">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-2 text-xs font-bold">
              <AlertCircle className="w-4 h-4 text-amber-500" />
              <span>Exceção de Crédito Necessária ({result.decision})</span>
            </div>
            <span className="text-[11px] font-mono bg-amber-500/20 px-2 py-0.5 rounded-full">
              Excesso: R$ {result.excessAmount.toLocaleString("pt-BR")}
            </span>
          </div>

          <p className="text-[11px] text-muted-foreground">
            {result.reasonCodes.includes("LIMIT_EXCEEDED")
              ? "O valor da venda excede o limite disponível do cliente."
              : "Inadimplência prévia ou score abaixo do patamar de aprovação automática."}
          </p>

          <Button
            size="sm"
            onClick={handleSubmitException}
            disabled={submittingApproval}
            className="w-full h-8 text-xs bg-amber-600 hover:bg-amber-700 text-white gap-1.5"
          >
            <Send className="w-3.5 h-3.5" />
            {submittingApproval ? "Enviando..." : "Solicitar Exceção para Alçadas"}
          </Button>
        </div>
      )}
    </div>
  );
}
