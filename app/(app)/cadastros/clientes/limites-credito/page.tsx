"use client";

import { useEffect, useState, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import {
  CreditCard,
  ShieldAlert,
  ShieldCheck,
  AlertTriangle,
  RefreshCcw,
  Search,
  Filter,
  Lock,
  Send,
  UserCheck,
  TrendingUp,
  FileText,
  Building2,
  ChevronRight,
  Info
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

type CustomerCreditProfile = {
  tenantId: string;
  customerId: string;
  approvedCreditLimit: number;
  currentExposure: number;
  reservedExposure: number;
  availableCredit: number;
  score: number;
  modelVersion: string;
  riskClass: string;
  status: string;
  lastEvaluatedAt: string;
};

type LimitRevision = {
  id: string;
  previousLimit: number;
  newLimit: number;
  changeReason: string;
  origin: string;
  effectiveAt: string;
};

export default function CreditRiskCockpitPage() {
  const { theme } = useTheme();
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState("");
  const [selectedCustomerId, setSelectedCustomerId] = useState<string>("c1b2c3d4-e5f6-7890-1234-567890abcdef");

  const [profile, setProfile] = useState<CustomerCreditProfile | null>(null);
  const [limitHistory, setLimitHistory] = useState<LimitRevision[]>([]);

  // Modais de Governança
  const [limitModalOpen, setLimitModalOpen] = useState(false);
  const [newLimitInput, setNewLimitInput] = useState("");
  const [limitReasonInput, setLimitReasonInput] = useState("");
  const [submittingLimit, setSubmittingLimit] = useState(false);

  const mockTenantId = "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const fetchProfileData = async (cust = selectedCustomerId) => {
    setLoading(true);
    try {
      const res = await fetch(`/api/v1/customers/${cust}/credit/profile?tenantId=${mockTenantId}`);
      if (res.ok) {
        const json = await res.json();
        setProfile(json);
      } else {
        // Fallback Mock para ambiente de teste de UI
        setProfile({
          tenantId: mockTenantId,
          customerId: cust,
          approvedCreditLimit: 5000,
          currentExposure: 1800,
          reservedExposure: 500,
          availableCredit: 2700,
          score: 742,
          modelVersion: "v1.0-FINANCIAL-DETERMINISTIC",
          riskClass: "LOW",
          status: "ACTIVE",
          lastEvaluatedAt: new Date().toISOString()
        });
      }

      const resHist = await fetch(`/api/v1/customers/${cust}/credit/limit-history?tenantId=${mockTenantId}`);
      if (resHist.ok) {
        const histJson = await resHist.json();
        setLimitHistory(histJson);
      } else {
        setLimitHistory([
          {
            id: "rev-1",
            previousLimit: 3000,
            newLimit: 5000,
            changeReason: "Aumento automático por bom histórico financeiro",
            origin: "SYSTEM",
            effectiveAt: new Date(Date.now() - 86400000 * 30).toISOString()
          }
        ]);
      }
    } catch (err) {
      toast.error("Falha ao conectar com o serviço de crédito.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProfileData();
  }, [selectedCustomerId]);

  const handleRecalculateScore = async () => {
    try {
      const res = await fetch(`/api/v1/customers/${selectedCustomerId}/credit/recalculate-score?tenantId=${mockTenantId}`, {
        method: "POST"
      });
      if (res.ok) {
        toast.success("Score comportamental recalculado e log auditável registrado!");
        fetchProfileData();
      } else {
        toast.error("Falha ao recalcular score.");
      }
    } catch (err) {
      toast.error("Erro ao solicitar recálculo de score.");
    }
  };

  const handleSubmitLimitChange = async () => {
    const amount = parseFloat(newLimitInput);
    if (isNaN(amount) || amount <= 0) {
      toast.error("Informe um novo limite válido.");
      return;
    }
    if (!limitReasonInput.trim()) {
      toast.error("Motivo da alteração de limite é obrigatório.");
      return;
    }

    setSubmittingLimit(true);
    try {
      const res = await fetch(
        `/api/v1/customers/${selectedCustomerId}/credit/limit-changes/submit-for-approval?tenantId=${mockTenantId}&newLimit=${amount}&reason=${encodeURIComponent(limitReasonInput)}`,
        { method: "POST" }
      );

      if (res.ok) {
        toast.success("Solicitação de alteração de limite enviada para a Governança de Alçadas!");
        setLimitModalOpen(false);
        setNewLimitInput("");
        setLimitReasonInput("");
      } else {
        toast.error("Falha ao solicitar alteração de limite.");
      }
    } catch (err) {
      toast.error("Erro de comunicação.");
    } finally {
      setSubmittingLimit(false);
    }
  };

  const utilizationPercent = useMemo(() => {
    if (!profile || profile.approvedCreditLimit === 0) return 0;
    return Math.min(100, ((profile.currentExposure + profile.reservedExposure) / profile.approvedCreditLimit) * 100);
  }, [profile]);

  return (
    <div className="p-6 space-y-6 max-w-[1600px] mx-auto">
      <Breadcrumbs
        items={[
          { label: "Cadastros", href: "/cadastros" },
          { label: "Clientes", href: "/cadastros/clientes" },
          { label: "Limites de Crédito & Risco" }
        ]}
      />

      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <PageTitle title="Gestão de Crédito & Risco de Clientes" />
          <p className="text-sm text-muted-foreground mt-1">
            Análise de risco comportamental, reservas transacionais anti-overbooking e alçadas de decisão corporativas.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={handleRecalculateScore}
            className="h-9 gap-2"
          >
            <RefreshCcw className="w-3.5 h-3.5" />
            Recalcular Score Auditável
          </Button>

          <Button
            size="sm"
            onClick={() => setLimitModalOpen(true)}
            className="h-9 gap-2 bg-indigo-600 hover:bg-indigo-700 text-white"
          >
            <Send className="w-3.5 h-3.5" />
            Solicitar Alteração de Limite
          </Button>
        </div>
      </div>

      {/* RESUMO EXECUTIVO DE CRÉDITO E EXPOSIÇÃO */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Limite Aprovado Corporativo</span>
            <CreditCard className="w-4 h-4 text-indigo-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              R$ {profile?.approvedCreditLimit.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Escopo Tenant-Wide Consolidado</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Exposição em Recebíveis</span>
            <Building2 className="w-4 h-4 text-amber-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-amber-600 dark:text-amber-400">
              R$ {profile?.currentExposure.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Títulos a vencer e vencidos</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Reservas Ativas (PDV)</span>
            <Lock className="w-4 h-4 text-blue-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-blue-600 dark:text-blue-400">
              R$ {profile?.reservedExposure.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Carrinhos / Vendas em andamento</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Crédito Disponível Real</span>
            <ShieldCheck className="w-4 h-4 text-emerald-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-emerald-600 dark:text-emerald-400">
              R$ {profile?.availableCredit.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Margem livre para novas vendas</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Credit Score Comportamental</span>
            <UserCheck className="w-4 h-4 text-purple-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              {profile?.score} <span className="text-xs font-normal text-muted-foreground">({profile?.riskClass})</span>
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Versão: {profile?.modelVersion}</div>
        </div>
      </div>

      {/* BARRA DE UTILIZAÇÃO E ESTADO DE RISCO */}
      <div className="bg-card border border-border rounded-2xl p-5 space-y-3">
        <div className="flex items-center justify-between text-xs font-semibold">
          <span>Índice de Utilização do Limite: {utilizationPercent.toFixed(1)}%</span>
          <span className={utilizationPercent >= 80 ? "text-rose-500 font-bold" : "text-emerald-500 font-bold"}>
            {utilizationPercent >= 80 ? "ALTA UTILIZAÇÃO / ATENÇÃO" : "DENTRO DA MARGEM DA POLÍTICA"}
          </span>
        </div>
        <div className="w-full bg-muted h-2.5 rounded-full overflow-hidden">
          <div
            className={`h-full transition-all duration-500 ${
              utilizationPercent >= 90
                ? "bg-rose-500"
                : utilizationPercent >= 75
                ? "bg-amber-500"
                : "bg-emerald-500"
            }`}
            style={{ width: `${utilizationPercent}%` }}
          />
        </div>
      </div>

      {/* HISTÓRICO IMUTÁVEL DE REVISÕES DE LIMITE */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <div className="flex items-center justify-between border-b border-border pb-4">
          <div>
            <h3 className="text-base font-semibold">Histórico Imutável de Revisões de Limite</h3>
            <p className="text-xs text-muted-foreground mt-0.5">
              Registro append-only de alterações aprovadas com justificativa e governança.
            </p>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-border text-muted-foreground bg-muted/40">
                <th className="p-3">Data de Vigência</th>
                <th className="p-3">Limite Anterior</th>
                <th className="p-3">Novo Limite Aprovado</th>
                <th className="p-3">Variação</th>
                <th className="p-3">Origem</th>
                <th className="p-3">Motivo / Justificativa</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {limitHistory.map((rev, idx) => (
                <tr key={idx} className="hover:bg-muted/30 transition-colors">
                  <td className="p-3">{new Date(rev.effectiveAt).toLocaleDateString("pt-BR")}</td>
                  <td className="p-3">R$ {rev.previousLimit.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</td>
                  <td className="p-3 font-bold text-indigo-500">R$ {rev.newLimit.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</td>
                  <td className="p-3 font-medium text-emerald-500">
                    + R$ {(rev.newLimit - rev.previousLimit).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </td>
                  <td className="p-3 font-mono">{rev.origin}</td>
                  <td className="p-3 text-muted-foreground">{rev.changeReason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* MODAL DE SOLICITAÇÃO DE ALTERAÇÃO DE LIMITE VIA ALÇADAS */}
      {limitModalOpen && (
        <div className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4">
          <div className="bg-card w-full max-w-lg p-6 rounded-2xl space-y-5 shadow-2xl border border-border">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <h3 className="text-base font-semibold">Solicitar Alteração de Limite de Crédito</h3>
              <Button variant="ghost" size="sm" onClick={() => setLimitModalOpen(false)}>✕</Button>
            </div>

            <div className="space-y-4 text-xs">
              <div className="p-3 bg-muted/40 rounded-xl space-y-1">
                <span className="text-muted-foreground block">Limite Atual Aprovado</span>
                <span className="text-lg font-bold text-foreground">
                  R$ {profile?.approvedCreditLimit.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </span>
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Novo Limite Desejado (R$)</label>
                <input
                  type="number"
                  placeholder="Ex: 8500.00"
                  value={newLimitInput}
                  onChange={e => setNewLimitInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Motivo / Justificativa Obrigatória</label>
                <textarea
                  placeholder="Informe a justificativa comercial ou financeira para a alteração..."
                  value={limitReasonInput}
                  onChange={e => setLimitReasonInput(e.target.value)}
                  className="w-full h-20 p-3 bg-background border border-border rounded-lg text-xs resize-none"
                />
              </div>

              <div className="p-3.5 bg-indigo-500/10 border border-indigo-500/20 text-indigo-600 dark:text-indigo-400 rounded-xl space-y-1">
                <span className="font-semibold block">Governança de Alçadas</span>
                <p className="text-[11px] leading-relaxed">
                  Esta solicitação não altera diretamente o banco de dados. Uma aprovação do tipo <code>CREDIT_LIMIT_CHANGE</code> será criada na Central de Alçadas.
                </p>
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-border">
              <Button variant="outline" size="sm" onClick={() => setLimitModalOpen(false)}>
                Cancelar
              </Button>
              <Button
                size="sm"
                onClick={handleSubmitLimitChange}
                disabled={submittingLimit}
                className="bg-indigo-600 hover:bg-indigo-700 text-white gap-1.5"
              >
                <Send className="w-3.5 h-3.5" />
                {submittingLimit ? "Enviando..." : "Enviar para Aprovação"}
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
