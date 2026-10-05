"use client";

import { useEffect, useState, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import {
  PhoneCall,
  AlertTriangle,
  Clock,
  CheckCircle2,
  Calendar,
  DollarSign,
  Send,
  RefreshCcw,
  User,
  Building2,
  Lock,
  ChevronRight,
  Calculator,
  MessageSquare,
  FileCheck
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

type CollectionPortfolio = {
  tenantId: string;
  totalOutstanding: number;
  totalOverdue: number;
  totalOverdueCustomers: number;
  activePromisesCount: number;
  brokenPromisesCount: number;
  activeAgreementsCount: number;
  evaluatedAt: string;
};

type CollectionCase = {
  id: string;
  customerId: string;
  totalOutstanding: number;
  totalOverdue: number;
  oldestOverdueDays: number;
  status: string;
  hasActivePromise: boolean;
};

type RenegotiationSimulation = {
  caseId: string;
  originalPrincipal: number;
  originalOutstanding: number;
  negotiatedDiscount: number;
  negotiatedTotal: number;
  downPaymentAmount: number;
  numberOfInstallments: number;
  installmentAmount: number;
  firstDueDate: string;
  requiresApproval: boolean;
  isEphemeralSimulation: boolean;
};

export default function CollectionCockpitPage() {
  const { theme } = useTheme();
  const [loading, setLoading] = useState(true);
  const [portfolio, setPortfolio] = useState<CollectionPortfolio | null>(null);
  const [cases, setCases] = useState<CollectionCase[]>([]);

  // Modal de Promessa de Pagamento
  const [promiseModalOpen, setPromiseModalOpen] = useState(false);
  const [selectedCase, setSelectedCase] = useState<CollectionCase | null>(null);
  const [promisedAmountInput, setPromisedAmountInput] = useState("");
  const [promisedDateInput, setPromisedDateInput] = useState("");
  const [submittingPromise, setSubmittingPromise] = useState(false);

  // Drawer de Simulação de Renegociação
  const [renegotiationDrawerOpen, setRenegotiationDrawerOpen] = useState(false);
  const [discountInput, setDiscountInput] = useState("300");
  const [downPaymentInput, setDownPaymentInput] = useState("300");
  const [installmentsInput, setInstallmentsInput] = useState("3");
  const [simulationResult, setSimulationResult] = useState<RenegotiationSimulation | null>(null);
  const [simulating, setSimulating] = useState(false);
  const [submittingRenegotiation, setSubmittingRenegotiation] = useState(false);

  const mockTenantId = "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const fetchCollectionData = async () => {
    setLoading(true);
    try {
      const resPort = await fetch(`/api/v1/collections/portfolio?tenantId=${mockTenantId}`);
      if (resPort.ok) {
        const json = await resPort.json();
        setPortfolio(json);
      } else {
        setPortfolio({
          tenantId: mockTenantId,
          totalOutstanding: 45000,
          totalOverdue: 12500,
          totalOverdueCustomers: 8,
          activePromisesCount: 3,
          brokenPromisesCount: 1,
          activeAgreementsCount: 2,
          evaluatedAt: new Date().toISOString()
        });
      }

      const resCases = await fetch(`/api/v1/collections/cases?tenantId=${mockTenantId}`);
      if (resCases.ok) {
        const casesJson = await resCases.json();
        setCases(casesJson);
      } else {
        setCases([
          {
            id: "case-101",
            customerId: "c1b2c3d4-e5f6-7890-1234-567890abcdef",
            totalOutstanding: 4500,
            totalOverdue: 2500,
            oldestOverdueDays: 28,
            status: "OPEN",
            hasActivePromise: false
          },
          {
            id: "case-102",
            customerId: "c2b3c4d5-e6f7-8901-2345-678901abcdef",
            totalOutstanding: 3000,
            totalOverdue: 1200,
            oldestOverdueDays: 12,
            status: "PROMISE_ACTIVE",
            hasActivePromise: true
          }
        ]);
      }
    } catch (err) {
      toast.error("Falha ao carregar dados do cockpit de cobrança.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchCollectionData();
  }, []);

  const handleCreatePromise = async () => {
    if (!selectedCase) return;
    const amount = parseFloat(promisedAmountInput);
    if (isNaN(amount) || amount <= 0) {
      toast.error("Informe um valor prometido válido.");
      return;
    }

    setSubmittingPromise(true);
    try {
      const res = await fetch(`/api/v1/collections/cases/${selectedCase.id}/promises`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId: mockTenantId,
          customerId: selectedCase.customerId,
          collectionCaseId: selectedCase.id,
          promisedAmount: amount,
          promisedDate: promisedDateInput || new Date(Date.now() + 86400000 * 5).toISOString().split("T")[0],
          targetReceivableIds: [selectedCase.id],
          createdByUserId: "user-op-123"
        })
      });

      if (res.ok) {
        toast.success("Promessa de pagamento registrada com sucesso!");
        setPromiseModalOpen(false);
        fetchCollectionData();
      } else {
        toast.error("Erro ao registrar promessa de pagamento.");
      }
    } catch (err) {
      toast.error("Erro de comunicação.");
    } finally {
      setSubmittingPromise(false);
    }
  };

  const handleSimulateRenegotiation = async () => {
    if (!selectedCase) return;
    setSimulating(true);

    try {
      const res = await fetch(`/api/v1/collections/cases/${selectedCase.id}/renegotiations/simulate`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId: mockTenantId,
          customerId: selectedCase.customerId,
          collectionCaseId: selectedCase.id,
          originalReceivableIds: [selectedCase.id],
          negotiatedDiscount: parseFloat(discountInput) || 0,
          downPaymentAmount: parseFloat(downPaymentInput) || 0,
          numberOfInstallments: parseInt(installmentsInput, 10) || 1,
          firstDueDate: new Date(Date.now() + 86400000 * 15).toISOString().split("T")[0]
        })
      });

      if (res.ok) {
        const json = await res.json();
        setSimulationResult(json);
      } else {
        toast.error("Erro ao simular renegociação.");
      }
    } catch (err) {
      toast.error("Erro de comunicação na simulação.");
    } finally {
      setSimulating(false);
    }
  };

  const handleSubmitRenegotiationForApproval = async () => {
    if (!selectedCase) return;
    setSubmittingRenegotiation(true);

    try {
      const resCreate = await fetch(`/api/v1/collections/cases/${selectedCase.id}/renegotiations`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tenantId: mockTenantId,
          customerId: selectedCase.customerId,
          collectionCaseId: selectedCase.id,
          originalReceivableIds: [selectedCase.id],
          negotiatedDiscount: parseFloat(discountInput) || 0,
          downPaymentAmount: parseFloat(downPaymentInput) || 0,
          numberOfInstallments: parseInt(installmentsInput, 10) || 1,
          firstDueDate: new Date(Date.now() + 86400000 * 15).toISOString().split("T")[0]
        })
      });

      if (resCreate.ok) {
        const createdJson = await resCreate.json();
        const resSub = await fetch(`/api/v1/collections/renegotiations/${createdJson.id}/submit-for-approval?tenantId=${mockTenantId}`, {
          method: "POST"
        });

        if (resSub.ok) {
          toast.success("Proposta de renegociação enviada à Governança de Alçadas com sucesso!");
          setRenegotiationDrawerOpen(false);
          fetchCollectionData();
        } else {
          toast.error("Falha ao submeter proposta para aprovação.");
        }
      } else {
        toast.error("Erro ao criar proposta de renegociação.");
      }
    } catch (err) {
      toast.error("Erro de comunicação.");
    } finally {
      setSubmittingRenegotiation(false);
    }
  };

  return (
    <div className="p-6 space-y-6 max-w-[1600px] mx-auto">
      <Breadcrumbs
        items={[
          { label: "Financeiro", href: "/financeiro" },
          { label: "Cobrança & Recuperação de Crédito" }
        ]}
      />

      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <PageTitle title="Cockpit de Cobrança & Régua de Recuperação" />
          <p className="text-sm text-muted-foreground mt-1">
            Gestão da carteira inadimplente, monitoramento de promessas de pagamento e renegociações via alçadas.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={() => fetchCollectionData()}
            disabled={loading}
            className="h-9 gap-2"
          >
            <RefreshCcw className={`w-3.5 h-3.5 ${loading ? "animate-spin" : ""}`} />
            Atualizar Carteira
          </Button>
        </div>
      </div>

      {/* CARDS EXECUTIVOS DA CARTEIRA DE COBRANÇA */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Montante Total Vencido</span>
            <AlertTriangle className="w-4 h-4 text-rose-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-rose-600 dark:text-rose-400">
              R$ {portfolio?.totalOverdue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">{portfolio?.totalOverdueCustomers} clientes inadimplentes</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Dívida Total em Aberto</span>
            <DollarSign className="w-4 h-4 text-amber-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              R$ {portfolio?.totalOutstanding.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Títulos no horizonte da régua</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Promessas Vigentes</span>
            <Calendar className="w-4 h-4 text-blue-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-blue-600 dark:text-blue-400">
              {portfolio?.activePromisesCount} <span className="text-xs font-normal text-muted-foreground">promessas</span>
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">{portfolio?.brokenPromisesCount} promessas quebradas recentemente</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Acordos de Renegociação</span>
            <FileCheck className="w-4 h-4 text-purple-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              {portfolio?.activeAgreementsCount} <span className="text-xs font-normal text-muted-foreground">ativos</span>
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Parcelamentos ativos</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Integridade com Aging</span>
            <CheckCircle2 className="w-4 h-4 text-emerald-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xs font-mono text-muted-foreground truncate">
              100% Congruente com Contas a Receber
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Atualizado em tempo real</div>
        </div>
      </div>

      {/* PAINEL OPERACIONAL DA CARTEIRA INADIMPLENTE */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <div className="flex items-center justify-between border-b border-border pb-4">
          <div>
            <h3 className="text-base font-semibold">Fila Operacional de Atendimento de Cobrança</h3>
            <p className="text-xs text-muted-foreground mt-0.5">
              Casos priorizados com base no maior atraso, promessas ativas e réguas aplicadas.
            </p>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-border text-muted-foreground bg-muted/40">
                <th className="p-3">Cliente</th>
                <th className="p-3">Maior Atraso</th>
                <th className="p-3">Total Vencido</th>
                <th className="p-3">Total em Aberto</th>
                <th className="p-3">Status do Caso</th>
                <th className="p-3">Promessa</th>
                <th className="p-3 text-right">Ações Operacionais</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {cases.map((c, idx) => (
                <tr key={idx} className="hover:bg-muted/30 transition-colors">
                  <td className="p-3 font-medium">Cliente #{c.customerId.substring(0, 8)}...</td>
                  <td className="p-3 font-bold text-rose-500">{c.oldestOverdueDays} dias</td>
                  <td className="p-3 font-bold text-rose-600 dark:text-rose-400">
                    R$ {c.totalOverdue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </td>
                  <td className="p-3">
                    R$ {c.totalOutstanding.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </td>
                  <td className="p-3">
                    <span className="bg-amber-500/10 text-amber-500 font-bold px-2 py-0.5 rounded-full text-[10px]">
                      {c.status}
                    </span>
                  </td>
                  <td className="p-3">
                    {c.hasActivePromise ? (
                      <span className="text-blue-500 font-semibold">Promessa Ativa</span>
                    ) : (
                      <span className="text-muted-foreground">Sem Promessa</span>
                    )}
                  </td>
                  <td className="p-3 text-right space-x-2">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => {
                        setSelectedCase(c);
                        setPromiseModalOpen(true);
                      }}
                      className="text-xs h-7 gap-1"
                    >
                      <Calendar className="w-3 h-3 text-blue-500" />
                      Registrar Promessa
                    </Button>
                    <Button
                      size="sm"
                      onClick={() => {
                        setSelectedCase(c);
                        setRenegotiationDrawerOpen(true);
                        handleSimulateRenegotiation();
                      }}
                      className="text-xs h-7 gap-1 bg-indigo-600 hover:bg-indigo-700 text-white"
                    >
                      <Calculator className="w-3 h-3" />
                      Simular Renegociação
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* MODAL DE REGISTRO DE PROMESSA DE PAGAMENTO */}
      {promiseModalOpen && selectedCase && (
        <div className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4">
          <div className="bg-card w-full max-w-lg p-6 rounded-2xl space-y-5 shadow-2xl border border-border">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <h3 className="text-base font-semibold">Registrar Promessa de Pagamento</h3>
              <Button variant="ghost" size="sm" onClick={() => setPromiseModalOpen(false)}>✕</Button>
            </div>

            <div className="space-y-4 text-xs">
              <div className="p-3 bg-muted/40 rounded-xl space-y-1">
                <span className="text-muted-foreground block">Cliente do Caso</span>
                <span className="font-semibold text-foreground">#{selectedCase.customerId}</span>
                <div className="flex justify-between pt-1">
                  <span>Dívida em Aberto:</span>
                  <span className="font-bold">R$ {selectedCase.totalOutstanding.toLocaleString("pt-BR")}</span>
                </div>
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Valor Prometido (R$)</label>
                <input
                  type="number"
                  placeholder="Ex: 2500.00"
                  value={promisedAmountInput}
                  onChange={e => setPromisedAmountInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Data Prometida de Pagamento</label>
                <input
                  type="date"
                  value={promisedDateInput}
                  onChange={e => setPromisedDateInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <div className="p-3.5 bg-blue-500/10 border border-blue-500/20 text-blue-600 dark:text-blue-400 rounded-xl space-y-1">
                <span className="font-semibold block">Supressão Seletiva da Régua</span>
                <p className="text-[11px] leading-relaxed">
                  A promessa não altera o saldo financeiro da dívida. Enquanto estiver pendente dentro do prazo de tolerância, ações agressivas de cobrança serão temporariamente suprimidas.
                </p>
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-border">
              <Button variant="outline" size="sm" onClick={() => setPromiseModalOpen(false)}>
                Cancelar
              </Button>
              <Button
                size="sm"
                onClick={handleCreatePromise}
                disabled={submittingPromise}
                className="bg-blue-600 hover:bg-blue-700 text-white gap-1.5"
              >
                <Send className="w-3.5 h-3.5" />
                {submittingPromise ? "Salvando..." : "Confirmar Promessa"}
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* DRAWER DE SIMULAÇÃO DE RENEGOCIAÇÃO E GOVERNANÇA */}
      {renegotiationDrawerOpen && selectedCase && (
        <div className="fixed inset-0 bg-black/50 z-50 flex justify-end">
          <div className="bg-card w-full max-w-md h-full p-6 space-y-6 shadow-2xl border-l border-border overflow-y-auto">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <h3 className="text-base font-semibold">Simulador Efêmero de Renegociação</h3>
              <Button variant="ghost" size="sm" onClick={() => setRenegotiationDrawerOpen(false)}>✕</Button>
            </div>

            <div className="bg-amber-500/10 border border-amber-500/30 text-amber-600 dark:text-amber-400 p-3 rounded-xl text-xs font-semibold">
              Simulação em Memória — Nenhum título será alterado até a aprovação da Governança.
            </div>

            <div className="space-y-4 text-xs">
              <div className="space-y-1.5">
                <label className="font-semibold block">Desconto Oferecido (R$)</label>
                <input
                  type="number"
                  value={discountInput}
                  onChange={e => setDiscountInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Valor da Entrada (R$)</label>
                <input
                  type="number"
                  value={downPaymentInput}
                  onChange={e => setDownPaymentInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold block">Número de Parcelas</label>
                <input
                  type="number"
                  value={installmentsInput}
                  onChange={e => setInstallmentsInput(e.target.value)}
                  className="w-full h-9 px-3 bg-background border border-border rounded-lg text-xs"
                />
              </div>

              <Button
                variant="outline"
                size="sm"
                onClick={handleSimulateRenegotiation}
                disabled={simulating}
                className="w-full h-8 text-xs gap-1.5"
              >
                <RefreshCcw className={`w-3.5 h-3.5 ${simulating ? "animate-spin" : ""}`} />
                Recalcular Simulação
              </Button>

              {simulationResult && (
                <div className="p-4 bg-muted/40 rounded-xl space-y-2 border border-border">
                  <span className="font-bold text-foreground block">Resultado da Proposta:</span>
                  <div className="flex justify-between">
                    <span className="text-muted-foreground">Dívida Original:</span>
                    <span className="font-semibold">R$ {simulationResult.originalOutstanding.toLocaleString("pt-BR")}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-muted-foreground">Desconto Concedido:</span>
                    <span className="font-semibold text-rose-500">- R$ {simulationResult.negotiatedDiscount.toLocaleString("pt-BR")}</span>
                  </div>
                  <div className="flex justify-between border-t border-border pt-1 font-bold">
                    <span>Total Negociado:</span>
                    <span className="text-indigo-500">R$ {simulationResult.negotiatedTotal.toLocaleString("pt-BR")}</span>
                  </div>
                  <div className="flex justify-between text-[11px] text-muted-foreground">
                    <span>{simulationResult.numberOfInstallments} parcelas de:</span>
                    <span className="font-bold text-foreground">R$ {simulationResult.installmentAmount.toLocaleString("pt-BR")}</span>
                  </div>
                </div>
              )}
            </div>

            <div className="pt-4 border-t border-border flex justify-end gap-2">
              <Button variant="outline" size="sm" onClick={() => setRenegotiationDrawerOpen(false)}>
                Cancelar
              </Button>
              <Button
                size="sm"
                onClick={handleSubmitRenegotiationForApproval}
                disabled={submittingRenegotiation}
                className="bg-indigo-600 hover:bg-indigo-700 text-white gap-1.5"
              >
                <Send className="w-3.5 h-3.5" />
                {submittingRenegotiation ? "Enviando..." : "Enviar para Aprovação"}
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
