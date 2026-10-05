"use client";

import { useEffect, useState } from "react";
import {
  ShieldAlert,
  ShieldCheck,
  AlertTriangle,
  Lock,
  RefreshCcw,
  Send,
  HelpCircle,
  Percent,
  DollarSign
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { toast } from "sonner";

export type PricingItemInput = {
  itemId: string;
  itemDescription: string;
  lineType: number; // 1: Product, 2: Frame, 3: Lens, etc.
  unitGrossPrice: number;
  quantity: number;
  itemDiscount: number;
  specificCostBasis?: number;
};

export type PricingPaymentPlanInput = {
  paymentMethod: string;
  installmentCount: number;
  acquirer?: string;
};

export type PricingSimulationResult = {
  grossListPrice: number;
  totalDiscountAmount: number;
  netSellingPrice: number;
  estimatedCostBasis: number;
  estimatedTaxes: number;
  estimatedCommission: number;
  estimatedPaymentCosts: number;
  projectedContributionAmount: number;
  projectedMarginPercent: number;
  maximumAllowedDiscountAmount: number;
  maximumAllowedDiscountPercent: number;
  decision: "APPROVED" | "WARNING" | "REQUIRES_APPROVAL" | "BELOW_COST_REQUIRES_HIGH_APPROVAL" | "BLOCKED";
  reasonCodes: string[];
  inputHash: string;
};

interface PricingGuardProps {
  tenantId: string;
  branchId: string;
  customerId: string;
  saleDraftId?: string;
  items: PricingItemInput[];
  paymentPlan: PricingPaymentPlanInput;
  orderDiscount: number;
  onSimulationUpdated?: (result: PricingSimulationResult) => void;
  onApprovalRequested?: () => void;
}

export function PricingGuard({
  tenantId,
  branchId,
  customerId,
  saleDraftId,
  items,
  paymentPlan,
  orderDiscount,
  onSimulationUpdated,
  onApprovalRequested
}: PricingGuardProps) {
  const [loading, setLoading] = useState(false);
  const [simulation, setSimulation] = useState<PricingSimulationResult | null>(null);
  const [submittingApproval, setSubmittingApproval] = useState(false);

  const runSimulation = async () => {
    if (!items || items.length === 0) return;
    setLoading(true);

    try {
      const res = await fetch(`/api/v1/branches/${branchId}/pricing/simulate?tenantId=${tenantId}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId,
          branchId,
          customerId,
          saleDraftId,
          items,
          paymentPlan,
          orderDiscount
        })
      });

      if (res.ok) {
        const json: PricingSimulationResult = await res.json();
        setSimulation(json);
        if (onSimulationUpdated) onSimulationUpdated(json);
      } else {
        toast.error("Falha ao simular margem comercial no PDV.");
      }
    } catch (err) {
      toast.error("Erro de comunicação ao simular margem.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    runSimulation();
  }, [items, paymentPlan, orderDiscount, customerId]);

  const handleRequestApproval = async () => {
    if (!simulation) return;
    setSubmittingApproval(true);

    try {
      const res = await fetch(`/api/v1/branches/${branchId}/pricing/discount-exceptions/submit-for-approval?tenantId=${tenantId}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId,
          branchId,
          customerId,
          saleDraftId,
          items,
          paymentPlan,
          orderDiscount
        })
      });

      if (res.ok) {
        toast.success("Solicitação de exceção enviada para a Governança com sucesso!");
        if (onApprovalRequested) onApprovalRequested();
      } else {
        toast.error("Erro ao enviar solicitação para a Governança.");
      }
    } catch (err) {
      toast.error("Erro de comunicação.");
    } finally {
      setSubmittingApproval(false);
    }
  };

  if (!simulation) return null;

  const getDecisionBadge = () => {
    switch (simulation.decision) {
      case "APPROVED":
        return <span className="bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/30 px-2.5 py-1 rounded-full text-xs font-bold flex items-center gap-1"><ShieldCheck className="w-3.5 h-3.5" /> DENTRO DA POLÍTICA</span>;
      case "WARNING":
        return <span className="bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/30 px-2.5 py-1 rounded-full text-xs font-bold flex items-center gap-1"><AlertTriangle className="w-3.5 h-3.5" /> ATENÇÃO À MARGEM</span>;
      case "REQUIRES_APPROVAL":
        return <span className="bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/30 px-2.5 py-1 rounded-full text-xs font-bold flex items-center gap-1"><ShieldAlert className="w-3.5 h-3.5" /> ALÇADA NECESSÁRIA</span>;
      case "BELOW_COST_REQUIRES_HIGH_APPROVAL":
        return <span className="bg-purple-500/10 text-purple-600 dark:text-purple-400 border border-purple-500/30 px-2.5 py-1 rounded-full text-xs font-bold flex items-center gap-1"><Lock className="w-3.5 h-3.5" /> ABAIXO DO CUSTO</span>;
      default:
        return <span className="bg-red-500/10 text-red-600 dark:text-red-400 border border-red-500/30 px-2.5 py-1 rounded-full text-xs font-bold">BLOQUEADO</span>;
    }
  };

  return (
    <div className="bg-card border border-border rounded-2xl p-5 space-y-4 shadow-sm">
      <div className="flex items-center justify-between border-b border-border pb-3">
        <div className="flex items-center gap-2">
          <h4 className="text-sm font-semibold">Termômetro de Margem Comercial (PDV Realtime)</h4>
          {loading && <RefreshCcw className="w-3.5 h-3.5 animate-spin text-muted-foreground" />}
        </div>
        {getDecisionBadge()}
      </div>

      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-xs">
        <div className="p-3 bg-muted/40 rounded-xl space-y-1">
          <span className="text-muted-foreground block">Preço Líquido</span>
          <span className="font-bold text-sm text-foreground">R$ {simulation.netSellingPrice.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</span>
        </div>

        <div className="p-3 bg-muted/40 rounded-xl space-y-1">
          <span className="text-muted-foreground block">Custo Projetado</span>
          <span className="font-semibold text-sm">R$ {simulation.estimatedCostBasis.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</span>
        </div>

        <div className="p-3 bg-muted/40 rounded-xl space-y-1">
          <span className="text-muted-foreground block">Contribuição (R$)</span>
          <span className={`font-bold text-sm ${simulation.projectedContributionAmount >= 0 ? "text-emerald-600 dark:text-emerald-400" : "text-rose-600 dark:text-rose-400"}`}>
            R$ {simulation.projectedContributionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
          </span>
        </div>

        <div className="p-3 bg-muted/40 rounded-xl space-y-1">
          <span className="text-muted-foreground block">Margem Liquida (%)</span>
          <span className="font-bold text-sm text-indigo-600 dark:text-indigo-400">
            {simulation.projectedMarginPercent.toFixed(2)}%
          </span>
        </div>
      </div>

      {/* DETALHAMENTO DE DEDUÇÕES E DESCONTO MÁXIMO PERMITIDO */}
      <div className="p-3.5 bg-muted/20 border border-border rounded-xl text-xs space-y-2">
        <div className="flex justify-between text-muted-foreground">
          <span>Tributos (10% est.): R$ {simulation.estimatedTaxes.toFixed(2)}</span>
          <span>Comissão (5% est.): R$ {simulation.estimatedCommission.toFixed(2)}</span>
          <span>MDR / Custo Pagto: R$ {simulation.estimatedPaymentCosts.toFixed(2)}</span>
        </div>

        <div className="flex justify-between pt-1 border-t border-border font-semibold text-foreground">
          <span>Desconto Adicional Máximo Sem Alçada:</span>
          <span className="text-emerald-600 dark:text-emerald-400 font-bold">
            R$ {simulation.maximumAllowedDiscountAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })} ({simulation.maximumAllowedDiscountPercent.toFixed(1)}%)
          </span>
        </div>
      </div>

      {simulation.decision !== "APPROVED" && (
        <div className="pt-2 flex justify-end">
          <Button
            size="sm"
            onClick={handleRequestApproval}
            disabled={submittingApproval}
            className="bg-indigo-600 hover:bg-indigo-700 text-white text-xs gap-1.5 h-8"
          >
            <Send className="w-3.5 h-3.5" />
            {submittingApproval ? "Enviando..." : "Solicitar Exceção de Desconto"}
          </Button>
        </div>
      )}
    </div>
  );
}
