"use client";

import { useEffect, useState, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import {
  Wallet,
  AlertTriangle,
  Building2,
  Calendar,
  Clock,
  ShieldCheck,
  TrendingDown,
  TrendingUp,
  ArrowUpRight,
  ArrowDownRight,
  RefreshCcw,
  CheckCircle2,
  Info,
  Send,
  AlertCircle,
  Zap,
  Lock,
  ChevronRight,
  Sliders,
  Filter
} from "lucide-react";
import { toast } from "sonner";
import {
  AreaChart,
  Area,
  BarChart,
  Bar,
  LineChart,
  Line,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import Link from "next/link";
import { useSecurity } from "@/components/providers/SecurityProvider";

type DailyLiquidityPoint = {
  date: string;
  dayIndex: number;
  horizon: number;
  openingBalance: number;
  confirmedInflows: number;
  highConfidenceInflows: number;
  probableInflows: number;
  scenarioInflows: number;
  committedOutflows: number;
  expectedOutflows: number;
  liquidityConfirmed: number;
  liquidityExpected: number;
  liquidityStressed: number;
  targetMinimumCash: number;
  netDeficitOrSurplus: number;
  status: "HEALTHY" | "WARNING" | "DEFICIT" | "CRITICAL";
};

type TransferRecommendation = {
  sourceAccountId: string;
  destinationAccountId: string;
  sourceBranchId: string | null;
  destinationBranchId: string | null;
  recommendedAmount: number;
  expectedImpactDate: string;
  reasonCode: string;
  explanation: string;
  projectedDeficitBefore: number;
  projectedDeficitAfter: number;
  recommendationScore: number;
  status: string;
};

type LiquidityEngineResult = {
  tenantId: string;
  branchId: string | null;
  asOfDate: string;
  cutoffAt: string;
  snapshotDataHash: string;
  currentBankBalance: number;
  currentPhysicalCashBalance: number;
  currentImmediateAvailability: number;
  effectiveMinimumCashPolicy: number;
  dailyCurve: DailyLiquidityPoint[];
  recommendations: TransferRecommendation[];
  isStressSimulation: boolean;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function TreasuryLiquidityCockpitPage() {
  return (
    <RouteGuard permission="finance.cashflow.view">
      <TreasuryLiquidityCockpitContent />
    </RouteGuard>
  );
}

function TreasuryLiquidityCockpitContent() {
  const { theme } = useTheme();
  const { user, branches, isTenantDirector } = useSecurity();
  const [loading, setLoading] = useState(true);
  const [submittingId, setSubmittingId] = useState<string | null>(null);
  const [horizonDays, setHorizonDays] = useState<number>(30);
  const [scopeMode, setScopeMode] = useState<"BRANCH" | "CORPORATE">("BRANCH");
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");

  useEffect(() => {
    if (user?.primaryBranchId) {
      setSelectedBranchId(user.primaryBranchId);
    } else if (branches && branches.length > 0) {
      setSelectedBranchId(branches[0].id);
    }
  }, [user, branches]);

  const activeBranchId = selectedBranchId || user?.primaryBranchId || (branches?.[0]?.id ?? "");

  // Parâmetros de Estresse
  const [isStressActive, setIsStressActive] = useState(false);
  const [acquirerShock, setAcquirerShock] = useState(0);
  const [delinquencyShock, setDelinquencyShock] = useState(0);

  // Drawer de Explicabilidade
  const [selectedRecommendation, setSelectedRecommendation] = useState<TransferRecommendation | null>(null);

  const [data, setData] = useState<LiquidityEngineResult | null>(null);

  const fetchLiquidityData = async (stress = isStressActive) => {
    if (!activeBranchId && scopeMode === "BRANCH") return;
    setLoading(true);
    try {
      if (stress) {
        const res = await fetch(`/api/v1/branches/${activeBranchId}/treasury/liquidity/stress-test`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            branchId: scopeMode === "BRANCH" ? activeBranchId : null,
            asOfDate: new Date().toISOString().split("T")[0],
            projectionDays: horizonDays,
            stressRequest: {
              acquirerRetentionShockPercent: acquirerShock,
              additionalDelinquencyShockPercent: delinquencyShock,
              expenseAccelerationPercent: 0
            }
          })
        });
        if (res.ok) {
          const json = await res.json();
          setData(json);
        } else {
          toast.error("Erro ao simular estresse de liquidez.");
        }
      } else {
        const targetBranchId = scopeMode === "BRANCH" ? activeBranchId : (branches?.[0]?.id || activeBranchId);
        const url = `/api/v1/branches/${targetBranchId}/treasury/liquidity/forecast?horizonDays=${horizonDays}`;

        const res = await fetch(url);
        if (res.ok) {
          const json = await res.json();
          setData(json);
        } else {
          toast.error("Erro ao carregar projeção de tesouraria.");
        }
      }
    } catch (err) {
      toast.error("Falha de conexão com a API de tesouraria.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchLiquidityData();
  }, [activeBranchId, horizonDays, scopeMode]);

  const handleSubmitForApproval = async (rec: TransferRecommendation) => {
    setSubmittingId(rec.sourceAccountId);
    try {
      const targetBranchId = activeBranchId || (branches?.[0]?.id ?? "");
      const res = await fetch(
        `/api/v1/branches/${targetBranchId}/treasury/liquidity/transfers/recommendations/${rec.sourceAccountId}/submit-for-approval`,
        { method: "POST" }
      );
      if (res.ok) {
        toast.success("Solicitação enviada para a Governança de Alçadas com sucesso!");
        fetchLiquidityData();
      } else {
        toast.error("Falha ao enviar recomendação para aprovação.");
      }
    } catch (err) {
      toast.error("Erro ao processar solicitação.");
    } finally {
      setSubmittingId(null);
    }
  };

  // KPI da Menor Liquidez Projetada
  const lowestLiquidityPoint = useMemo(() => {
    if (!data || !data.dailyCurve.length) return null;
    return data.dailyCurve.reduce((lowest, curr) =>
      curr.liquidityExpected < lowest.liquidityExpected ? curr : lowest, data.dailyCurve[0]);
  }, [data]);

  const firstGapPoint = useMemo(() => {
    if (!data || !data.dailyCurve.length) return null;
    return data.dailyCurve.find(d => d.netDeficitOrSurplus < 0);
  }, [data]);

  return (
    <div className="p-6 space-y-6 max-w-[1600px] mx-auto">
      <Breadcrumbs
        items={[
          { label: "Financeiro", href: "/financeiro" },
          { label: "Tesouraria & Liquidez" }
        ]}
      />

      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <PageTitle title="Tesouraria Estratégica & Gestão de Liquidez" />
          <p className="text-sm text-muted-foreground mt-1">
            Projeção contínua da saúde financeira (D+1 a D+90), detecção de gaps e gestão de alçadas sem execução direta.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <div className="flex bg-muted/60 p-1 rounded-lg border border-border">
            <button
              onClick={() => setScopeMode("BRANCH")}
              className={`px-3 py-1.5 text-xs font-semibold rounded-md transition-all ${
                scopeMode === "BRANCH"
                  ? "bg-background text-foreground shadow-sm"
                  : "text-muted-foreground hover:text-foreground"
              }`}
            >
              <Building2 className="w-3.5 h-3.5 inline mr-1.5" />
              Filial Centro
            </button>
            <button
              onClick={() => setScopeMode("CORPORATE")}
              className={`px-3 py-1.5 text-xs font-semibold rounded-md transition-all ${
                scopeMode === "CORPORATE"
                  ? "bg-background text-foreground shadow-sm"
                  : "text-muted-foreground hover:text-foreground"
              }`}
            >
              Corporativo Consolidado
            </button>
          </div>

          <Button
            variant="outline"
            size="sm"
            onClick={() => fetchLiquidityData()}
            disabled={loading}
            className="h-9 gap-2"
          >
            <RefreshCcw className={`w-3.5 h-3.5 ${loading ? "animate-spin" : ""}`} />
            Atualizar
          </Button>
        </div>
      </div>

      {/* Banner de Aviso do Stress Test */}
      {isStressActive && (
        <div className="bg-amber-500/10 border border-amber-500/30 text-amber-600 dark:text-amber-400 p-3.5 rounded-xl flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <AlertTriangle className="w-5 h-5 flex-shrink-0" />
            <span className="text-xs font-semibold">
              Simulação de Estresse de Liquidez Ativa — Projeções temporárias em memória (não alteram saldos nem executam movimentações no banco).
            </span>
          </div>
          <Button
            variant="ghost"
            size="sm"
            onClick={() => {
              setIsStressActive(false);
              setAcquirerShock(0);
              setDelinquencyShock(0);
              fetchLiquidityData(false);
            }}
            className="text-xs text-amber-600 hover:text-amber-700 dark:text-amber-400"
          >
            Restaurar Projeção Oficial
          </Button>
        </div>
      )}

      {/* CARDS EXECUTIVOS DE POSIÇÃO E LIQUIDEZ */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Disponibilidade Imediata</span>
            <Wallet className="w-4 h-4 text-emerald-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold text-emerald-600 dark:text-emerald-400">
              R$ {data?.currentImmediateAvailability.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">
            Bancos: R$ {data?.currentBankBalance.toLocaleString("pt-BR")} | Caixa: R$ {data?.currentPhysicalCashBalance.toLocaleString("pt-BR")}
          </div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Caixa Mínimo Operacional</span>
            <Lock className="w-4 h-4 text-indigo-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              R$ {data?.effectiveMinimumCashPolicy.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Política por Filial / Meta Prioritária</div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Menor Liquidez Projetada</span>
            <TrendingDown className="w-4 h-4 text-rose-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className={`text-xl font-bold ${lowestLiquidityPoint && lowestLiquidityPoint.liquidityExpected < (data?.effectiveMinimumCashPolicy || 0) ? "text-rose-500" : "text-emerald-500"}`}>
              R$ {lowestLiquidityPoint?.liquidityExpected.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">
            Previsão para {lowestLiquidityPoint?.date}
          </div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Primeiro Gap de Caixa</span>
            <AlertCircle className="w-4 h-4 text-amber-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xl font-bold">
              {firstGapPoint ? firstGapPoint.date : "Sem Déficit"}
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">
            {firstGapPoint ? `Déficit de R$ ${Math.abs(firstGapPoint.netDeficitOrSurplus).toLocaleString("pt-BR")}` : "Dentro da margem de segurança"}
          </div>
        </div>

        <div className="bg-card border border-border rounded-xl p-4 space-y-2">
          <div className="flex items-center justify-between text-xs text-muted-foreground">
            <span>Integridade (CutoffAt)</span>
            <ShieldCheck className="w-4 h-4 text-blue-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-32" />
          ) : (
            <div className="text-xs font-mono text-muted-foreground truncate">
              {data?.snapshotDataHash.substring(0, 16)}...
            </div>
          )}
          <div className="text-[11px] text-muted-foreground">Hash SHA-256 de 64 caracteres</div>
        </div>
      </div>

      {/* CONTROLES DE HORIZONTE E PAINEL DE ESTRESSE */}
      <div className="bg-card border border-border rounded-2xl p-5 space-y-4">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-border pb-4">
          <div className="flex items-center gap-2">
            <Sliders className="w-4 h-4 text-primary" />
            <h3 className="text-sm font-semibold">Seleção de Horizontes Táticos & Painel What-If de Estresse</h3>
          </div>

          <div className="flex items-center gap-2">
            {[7, 15, 30, 60, 90].map(days => (
              <Button
                key={days}
                variant={horizonDays === days ? "default" : "outline"}
                size="sm"
                onClick={() => setHorizonDays(days)}
                className="text-xs h-8"
              >
                D+{days}
              </Button>
            ))}
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 pt-2">
          <div className="space-y-3">
            <div className="flex justify-between text-xs font-medium">
              <span>Retenção / Choque em Adquirentes:</span>
              <span className="text-amber-500 font-bold">-{acquirerShock}%</span>
            </div>
            <input
              type="range"
              min="0"
              max="50"
              step="5"
              value={acquirerShock}
              onChange={e => {
                setAcquirerShock(Number(e.target.value));
                setIsStressActive(true);
              }}
              className="w-full h-2 bg-muted rounded-lg appearance-none cursor-pointer accent-amber-500"
            />
          </div>

          <div className="space-y-3">
            <div className="flex justify-between text-xs font-medium">
              <span>Choque Adicional de Inadimplência:</span>
              <span className="text-rose-500 font-bold">+{delinquencyShock}%</span>
            </div>
            <input
              type="range"
              min="0"
              max="40"
              step="5"
              value={delinquencyShock}
              onChange={e => {
                setDelinquencyShock(Number(e.target.value));
                setIsStressActive(true);
              }}
              className="w-full h-2 bg-muted rounded-lg appearance-none cursor-pointer accent-rose-500"
            />
          </div>
        </div>

        {isStressActive && (
          <div className="flex justify-end pt-2">
            <Button
              size="sm"
              onClick={() => fetchLiquidityData(true)}
              className="text-xs gap-2"
            >
              <Zap className="w-3.5 h-3.5" />
              Executar Simulação em Memória
            </Button>
          </div>
        )}
      </div>

      {/* CURVA DE LIQUIDIDADE PROJETADA (GRÁFICO RECHARTS) */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <div className="flex items-center justify-between">
          <div>
            <h3 className="text-base font-semibold">Curva de Liquidez por Regime de Confiabilidade</h3>
            <p className="text-xs text-muted-foreground mt-0.5">
              Comparação contínua entre Liquidez Confirmada, Liquidez Esperada e Liquidez Stressed contra a meta de Caixa Mínimo Operacional.
            </p>
          </div>
        </div>

        <div className="h-[360px] w-full pt-4">
          <ResponsiveContainer width="100%" height="100%">
            <LineChart data={data?.dailyCurve || []}>
              <CartesianGrid strokeDasharray="3 3" opacity={0.15} />
              <XAxis dataKey="date" tick={{ fontSize: 11 }} />
              <YAxis tick={{ fontSize: 11 }} tickFormatter={v => `R$ ${(v / 1000).toFixed(0)}k`} />
              <Tooltip
                formatter={(value: any) => `R$ ${Number(value).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
                contentStyle={{ backgroundColor: "#1e293b", borderColor: "#334155", color: "#fff", borderRadius: "8px" }}
              />
              <Legend wrapperStyle={{ paddingTop: "12px", fontSize: "12px" }} />
              
              <Line type="monotone" dataKey="liquidityConfirmed" name="Liquidez Confirmada" stroke="#10b981" strokeWidth={2.5} dot={false} />
              <Line type="monotone" dataKey="liquidityExpected" name="Liquidez Esperada" stroke="#3b82f6" strokeWidth={2.5} dot={false} />
              <Line type="monotone" dataKey="liquidityStressed" name="Liquidez Stressed" stroke="#f59e0b" strokeWidth={2.5} strokeDasharray="4 4" dot={false} />
              <Line type="monotone" dataKey="targetMinimumCash" name="Caixa Mínimo (Meta)" stroke="#ef4444" strokeWidth={2} dot={false} />
            </LineChart>
          </ResponsiveContainer>
        </div>
      </div>

      {/* RECOMENDAÇÕES TÁTICAS DE TRANSFERÊNCIA (GOVERNANÇA SEM EXECUÇÃO DIRETA) */}
      <div className="bg-card border border-border rounded-2xl p-6 space-y-4">
        <div className="flex items-center justify-between">
          <div>
            <h3 className="text-base font-semibold">Recomendações Táticas de Transferência Interna</h3>
            <p className="text-xs text-muted-foreground mt-0.5">
              Sugestões inteligentes derivadas para evitar déficit de caixa. Submissão para aprovação via Governança de Alçadas.
            </p>
          </div>
        </div>

        {data?.recommendations.length === 0 ? (
          <div className="text-center py-8 text-xs text-muted-foreground bg-muted/20 rounded-xl border border-dashed border-border">
            Nenhuma recomendação necessária para o horizonte selecionado. Toda a curva encontra-se acima do caixa mínimo.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b border-border text-muted-foreground bg-muted/40">
                  <th className="p-3">Conta Origem</th>
                  <th className="p-3">Conta Destino</th>
                  <th className="p-3">Valor Sugerido</th>
                  <th className="p-3">Data do Déficit</th>
                  <th className="p-3">Déficit Antes / Depois</th>
                  <th className="p-3">Score</th>
                  <th className="p-3 text-right">Ação</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data?.recommendations.map((rec, idx) => (
                  <tr key={idx} className="hover:bg-muted/30 transition-colors">
                    <td className="p-3 font-medium">Matriz / Sede (Principal)</td>
                    <td className="p-3 font-medium text-indigo-500">Filial Centro</td>
                    <td className="p-3 font-bold text-emerald-600 dark:text-emerald-400">
                      R$ {rec.recommendedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </td>
                    <td className="p-3">{rec.expectedImpactDate}</td>
                    <td className="p-3">
                      <span className="text-rose-500">R$ {rec.projectedDeficitBefore.toLocaleString("pt-BR")}</span>
                      <ChevronRight className="w-3 h-3 inline mx-1" />
                      <span className="text-emerald-500">R$ {rec.projectedDeficitAfter.toLocaleString("pt-BR")}</span>
                    </td>
                    <td className="p-3">
                      <span className="bg-indigo-500/10 text-indigo-500 font-bold px-2 py-0.5 rounded-full text-[10px]">
                        {rec.recommendationScore} pts
                      </span>
                    </td>
                    <td className="p-3 text-right space-x-2">
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => setSelectedRecommendation(rec)}
                        className="text-xs h-7 text-muted-foreground"
                      >
                        Explicabilidade
                      </Button>
                      <Button
                        size="sm"
                        onClick={() => handleSubmitForApproval(rec)}
                        disabled={submittingId === rec.sourceAccountId}
                        className="text-xs h-7 gap-1.5 bg-indigo-600 hover:bg-indigo-700 text-white"
                      >
                        <Send className="w-3 h-3" />
                        Enviar para Aprovação
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* DRAWER DE EXPLICABILIDADE DA RECOMENDAÇÃO */}
      {selectedRecommendation && (
        <div className="fixed inset-0 bg-black/50 z-50 flex justify-end">
          <div className="bg-card w-full max-w-md h-full p-6 space-y-6 shadow-2xl border-l border-border overflow-y-auto">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <h3 className="text-base font-semibold">Explicabilidade da Recomendação</h3>
              <Button variant="ghost" size="sm" onClick={() => setSelectedRecommendation(null)}>✕</Button>
            </div>

            <div className="space-y-4 text-xs">
              <div>
                <span className="text-muted-foreground block">Código do Motivo</span>
                <span className="font-semibold text-sm">{selectedRecommendation.reasonCode}</span>
              </div>

              <div>
                <span className="text-muted-foreground block">Explicação da Engine</span>
                <p className="mt-1 p-3 bg-muted/40 rounded-lg text-foreground leading-relaxed">
                  {selectedRecommendation.explanation}
                </p>
              </div>

              <div className="grid grid-cols-2 gap-4 pt-2">
                <div className="p-3 bg-rose-500/10 border border-rose-500/20 rounded-lg">
                  <span className="text-rose-500 font-semibold block">Déficit Projetado Antes</span>
                  <span className="text-sm font-bold text-rose-500">R$ {selectedRecommendation.projectedDeficitBefore.toLocaleString("pt-BR")}</span>
                </div>
                <div className="p-3 bg-emerald-500/10 border border-emerald-500/20 rounded-lg">
                  <span className="text-emerald-500 font-semibold block">Saldo Após Transferência</span>
                  <span className="text-sm font-bold text-emerald-500">R$ {selectedRecommendation.projectedDeficitAfter.toLocaleString("pt-BR")}</span>
                </div>
              </div>

              <div className="p-4 bg-muted/30 border border-border rounded-xl space-y-2">
                <span className="font-semibold text-foreground block">Governança de Alçadas</span>
                <p className="text-muted-foreground text-[11px]">
                  Ao clicar em &quot;Enviar para Aprovação&quot;, uma solicitação do tipo <code>FinancialApprovalRequest</code> será enviada à Central de Alçadas. Nenhuma movimentação financeira será realizada até a aprovação formal do gestor responsável.
                </p>
              </div>
            </div>

            <div className="pt-4 border-t border-border flex justify-end gap-2">
              <Button variant="outline" size="sm" onClick={() => setSelectedRecommendation(null)}>
                Fechar
              </Button>
              <Button
                size="sm"
                onClick={() => {
                  handleSubmitForApproval(selectedRecommendation);
                  setSelectedRecommendation(null);
                }}
                className="bg-indigo-600 hover:bg-indigo-700 text-white"
              >
                Enviar para Aprovação
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
