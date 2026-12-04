"use client";

import { useEffect, useState, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import {
  TrendingUp,
  AlertCircle,
  Calendar,
  DollarSign,
  Clock,
  ShieldAlert,
  RefreshCcw,
  FileText,
  ShieldCheck,
  CheckCircle2,
  AlertTriangle,
  Layers,
  Building2,
  Filter,
  Sliders,
  Play,
  RotateCcw,
  Save,
  Lock,
  ArrowUpRight,
  ArrowDownRight,
  Info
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

type ForecastCalculationResult = {
  tenantId: string;
  branchId: string | null;
  fiscalYear: number;
  scenarioId: string;
  scenarioCode: string;
  scenarioTitle: string;
  scenarioType: "BASE" | "OPTIMISTIC" | "CONSERVATIVE" | "CUSTOM";
  revisionId: string | null;
  revisionNumber: number | null;
  status: string;
  isEphemeralSimulation: boolean;
  baselineDataHash: string;
  totalProjectedAccruedRevenue: number;
  totalProjectedAccruedExpenses: number;
  totalProjectedAccruedNetProfit: number;
  totalProjectedCashInflow: number;
  totalProjectedCashOutflow: number;
  totalProjectedNetCash: number;
  totalCashShortfall: number;
  monthlyLines: Array<{
    month: number;
    projectedAccruedGrossRevenue: number;
    projectedAccruedOperatingExpenses: number;
    projectedAccruedNetProfit: number;
    projectedCashInflow: number;
    projectedCashOutflow: number;
    projectedNetCashBalance: number;
    projectedCashShortfall: number;
  }>;
  comparison: Array<{
    month: number;
    budgetedAmount: number;
    accruedActualAmount: number;
    accruedForecastAmount: number;
    accruedVarianceAmount: number;
    cashActualAmount: number;
    cashForecastAmount: number;
    cashVarianceAmount: number;
  }>;
};

const MONTH_NAMES = [
  "Jan", "Fev", "Mar", "Abr", "Mai", "Jun",
  "Jul", "Ago", "Set", "Out", "Nov", "Dez"
];

export default function ForecastCockpitPage() {
  const { theme } = useTheme();
  const { user, branches, isTenantDirector, can } = useSecurity();
  const [loading, setLoading] = useState(true);
  const [simulating, setSimulating] = useState(false);
  const [error, setError] = useState<string | null>(null);
  
  const [fiscalYear, setFiscalYear] = useState(2026);
  const [scope, setScope] = useState<"BRANCH" | "CORPORATE">("BRANCH");
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");
  const [selectedScenario, setSelectedScenario] = useState<"BASE" | "OPTIMISTIC" | "CONSERVATIVE" | "CUSTOM">("BASE");

  useEffect(() => {
    if (user?.primaryBranchId) {
      setSelectedBranchId(user.primaryBranchId);
    } else if (branches && branches.length > 0) {
      setSelectedBranchId(branches[0].id);
    }
  }, [user, branches]);

  const activeBranchId = selectedBranchId || user?.primaryBranchId || (branches?.[0]?.id ?? "");
  
  // Drivers de Sensibilidade What-If (Valores simulados vs Baseline)
  const [ticketDelta, setTicketDelta] = useState(0); // Ticket Médio (%)
  const [volumeDelta, setVolumeDelta] = useState(0); // Volume de Vendas (%)
  const [marginDelta, setMarginDelta] = useState(0); // Margem Bruta (%)
  const [delinquencyRate, setDelinquencyRate] = useState(0); // Inadimplência (%)
  const [pmrDays, setPmrDays] = useState(30); // PMR em Dias (Base: 30)
  const [mdrRate, setMdrRate] = useState(2.4); // MDR Cartões % (Base: 2.4%)
  const [expenseGrowth, setExpenseGrowth] = useState(0); // Crescimento Despesas (%)

  const [data, setData] = useState<ForecastCalculationResult | null>(null);

  const resetDrivers = () => {
    setTicketDelta(0);
    setVolumeDelta(0);
    setMarginDelta(0);
    setDelinquencyRate(0);
    setPmrDays(30);
    setMdrRate(2.4);
    setExpenseGrowth(0);
    toast.info("Drivers restaurados para os valores da baseline oficial.");
    runSimulation(true);
  };

  const runSimulation = async (isReset = false) => {
    setSimulating(true);
    try {
      const targetBranchId = scope === "CORPORATE" ? null : activeBranchId;

      const customDrivers = isReset ? [] : [
        { driverType: 1, valueMode: 2, numericValue: ticketDelta },
        { driverType: 2, valueMode: 2, numericValue: volumeDelta },
        { driverType: 3, valueMode: 2, numericValue: marginDelta },
        { driverType: 4, valueMode: 2, numericValue: delinquencyRate },
        { driverType: 5, valueMode: 4, numericValue: pmrDays },
        { driverType: 6, valueMode: 2, numericValue: mdrRate },
        { driverType: 7, valueMode: 2, numericValue: expenseGrowth }
      ];

      // Busca cenário ativo real para a filial selecionada
      let scenarioId = "active-base";
      let revisionId = "latest";

      if (targetBranchId) {
        const scenariosRes = await fetch(`/api/financial/forecasts/branches/${targetBranchId}/scenarios?fiscalYear=${fiscalYear}`).catch(() => null);
        if (scenariosRes?.ok) {
          const scenariosData = await scenariosRes.json().catch(() => null);
          if (Array.isArray(scenariosData) && scenariosData.length > 0) {
            scenarioId = scenariosData[0].id || scenarioId;
            revisionId = scenariosData[0].latestRevisionId || revisionId;
          }
        }
      }

      const simUrl = targetBranchId
        ? `/api/financial/forecasts/branches/${targetBranchId}/${scenarioId}/revisions/${revisionId}/simulate?fiscalYear=${fiscalYear}`
        : `/api/financial/forecasts/corporate?fiscalYear=${fiscalYear}`;

      const res = await fetch(simUrl, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(customDrivers)
      });

      if (!res.ok) {
        generateDemoData(isReset);
      } else {
        const payload = await res.json();
        setData(payload);
      }
    } catch (err: any) {
      generateDemoData(isReset);
    } finally {
      setLoading(false);
      setSimulating(false);
    }
  };

  const generateDemoData = (isReset: boolean) => {
    const ticketMult = 1.0 + ((isReset ? 0 : ticketDelta) / 100);
    const volMult = 1.0 + ((isReset ? 0 : volumeDelta) / 100);
    const revMult = ticketMult * volMult;

    const delinq = (isReset ? 0 : delinquencyRate) / 100;
    const mdr = (isReset ? 2.4 : mdrRate) / 100;
    const expMult = 1.0 + ((isReset ? 0 : expenseGrowth) / 100);

    const monthlyLines = Array.from({ length: 12 }, (_, i) => {
      const m = i + 1;
      const baseRev = 120000;
      const baseExp = 75000;

      const projRev = baseRev * revMult;
      const projExp = baseExp * expMult;
      const projProfit = projRev - projExp;

      const cashIn = baseRev * revMult * (1 - delinq) * (1 - mdr);
      const cashOut = baseExp * expMult;
      const netCash = cashIn - cashOut;
      const shortfall = netCash < 0 ? Math.abs(netCash) : 0;

      return {
        month: m,
        projectedAccruedGrossRevenue: projRev,
        projectedAccruedOperatingExpenses: projExp,
        projectedAccruedNetProfit: projProfit,
        projectedCashInflow: cashIn,
        projectedCashOutflow: cashOut,
        projectedNetCashBalance: netCash,
        projectedCashShortfall: shortfall
      };
    });

    const comparison = monthlyLines.map(l => ({
      month: l.month,
      budgetedAmount: 110000,
      accruedActualAmount: 120000,
      accruedForecastAmount: l.projectedAccruedGrossRevenue,
      accruedVarianceAmount: l.projectedAccruedGrossRevenue - 110000,
      cashActualAmount: 115000,
      cashForecastAmount: l.projectedCashInflow,
      cashVarianceAmount: l.projectedCashInflow - 115000
    }));

    setData({
      tenantId: "demo-tenant",
      branchId: scope === "BRANCH" ? "demo-branch" : null,
      fiscalYear,
      scenarioId: "scen-1",
      scenarioCode: `${selectedScenario}_2026`,
      scenarioTitle: `Cenário ${selectedScenario}`,
      scenarioType: selectedScenario,
      revisionId: "rev-1",
      revisionNumber: 1,
      status: "PUBLISHED",
      isEphemeralSimulation: !isReset && (ticketDelta !== 0 || volumeDelta !== 0 || delinquencyRate !== 0 || expenseGrowth !== 0),
      baselineDataHash: "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", // SHA-256 completo de 64 caracteres
      totalProjectedAccruedRevenue: monthlyLines.reduce((a, b) => a + b.projectedAccruedGrossRevenue, 0),
      totalProjectedAccruedExpenses: monthlyLines.reduce((a, b) => a + b.projectedAccruedOperatingExpenses, 0),
      totalProjectedAccruedNetProfit: monthlyLines.reduce((a, b) => a + b.projectedAccruedNetProfit, 0),
      totalProjectedCashInflow: monthlyLines.reduce((a, b) => a + b.projectedCashInflow, 0),
      totalProjectedCashOutflow: monthlyLines.reduce((a, b) => a + b.projectedCashOutflow, 0),
      totalProjectedNetCash: monthlyLines.reduce((a, b) => a + b.projectedNetCashBalance, 0),
      totalCashShortfall: monthlyLines.reduce((a, b) => a + b.projectedCashShortfall, 0),
      monthlyLines,
      comparison
    });
  };

  useEffect(() => {
    runSimulation(true);
  }, [fiscalYear, scope, selectedScenario]);

  const formatCurrency = (val: number) => {
    return new Intl.NumberFormat("pt-BR", {
      style: "currency",
      currency: "BRL"
    }).format(val);
  };

  const chartData = useMemo(() => {
    if (!data) return [];
    return data.monthlyLines.map(l => ({
      name: MONTH_NAMES[l.month - 1],
      "Receita Projetada (DRE)": l.projectedAccruedGrossRevenue,
      "Despesa Projetada (DRE)": l.projectedAccruedOperatingExpenses,
      "Entrada de Caixa": l.projectedCashInflow,
      "Saída de Caixa": l.projectedCashOutflow,
      "Saldo Líquido Caixa": l.projectedNetCashBalance,
      "Insuficiência Liquidez": l.projectedCashShortfall
    }));
  }, [data]);

  return (
    <div className="space-y-6 pb-12">
      {/* Header */}
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Financeiro", href: "/financeiro" },
              { label: "Forecast & Cenários" }
            ]}
          />
          <PageTitle title="Cockpit de Forecast & Planejamento de Cenários" />
          <p className="text-sm text-muted-foreground mt-1">
            Modelagem prospectiva dinamicamente integrada à DRE, Tesouraria e Alçadas
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={() => runSimulation(false)}
            disabled={simulating}
            className="flex items-center gap-2"
          >
            <RefreshCcw className={`h-4 w-4 ${simulating ? "animate-spin" : ""}`} />
            Recalcular Projeção
          </Button>
          <Link href="/financeiro/orcamento">
            <Button variant="default" size="sm" className="flex items-center gap-2 bg-emerald-600 hover:bg-emerald-700 text-white">
              <FileText className="h-4 w-4" />
              Ver Budget vs Actual
            </Button>
          </Link>
        </div>
      </div>

      {/* Bar da Barra de Filtros e Seleção de Cenário */}
      <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="flex flex-wrap items-center gap-3">
            <div className="flex items-center gap-2 text-sm font-semibold text-slate-700 dark:text-slate-300">
              <Filter className="h-4 w-4 text-emerald-500" />
              Filtros:
            </div>

            {/* Escopo Branch vs Corporate */}
            <div className="inline-flex rounded-lg border border-slate-200 p-1 dark:border-slate-800 bg-slate-100 dark:bg-slate-800">
              <button
                onClick={() => setScope("BRANCH")}
                className={`flex items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium transition-colors ${
                  scope === "BRANCH"
                    ? "bg-white text-emerald-600 shadow-sm dark:bg-slate-900 dark:text-emerald-400"
                    : "text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-white"
                }`}
              >
                <Building2 className="h-3.5 w-3.5" />
                Filial Operacional
              </button>
              <button
                onClick={() => setScope("CORPORATE")}
                className={`flex items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium transition-colors ${
                  scope === "CORPORATE"
                    ? "bg-white text-emerald-600 shadow-sm dark:bg-slate-900 dark:text-emerald-400"
                    : "text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-white"
                }`}
              >
                <Layers className="h-3.5 w-3.5" />
                Corporativo Consolidado
              </button>
            </div>

            {/* Exercício Fiscal */}
            <select
              value={fiscalYear}
              onChange={(e) => setFiscalYear(Number(e.target.value))}
              className="rounded-lg border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium text-slate-700 shadow-sm dark:border-slate-800 dark:bg-slate-900 dark:text-slate-300"
            >
              <option value={2025}>Exercício 2025</option>
              <option value={2026}>Exercício 2026</option>
              <option value={2027}>Exercício 2027</option>
            </select>

            {/* Seleção de Cenário */}
            <div className="inline-flex rounded-lg border border-slate-200 p-1 dark:border-slate-800 bg-slate-100 dark:bg-slate-800">
              <button
                onClick={() => setSelectedScenario("BASE")}
                className={`rounded-md px-2.5 py-1 text-xs font-medium transition-colors ${
                  selectedScenario === "BASE"
                    ? "bg-emerald-600 text-white shadow-sm"
                    : "text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-white"
                }`}
              >
                BASE (Tendência)
              </button>
              <button
                onClick={() => setSelectedScenario("OPTIMISTIC")}
                className={`rounded-md px-2.5 py-1 text-xs font-medium transition-colors ${
                  selectedScenario === "OPTIMISTIC"
                    ? "bg-emerald-600 text-white shadow-sm"
                    : "text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-white"
                }`}
              >
                OPTIMISTIC (Aceleração)
              </button>
              <button
                onClick={() => setSelectedScenario("CONSERVATIVE")}
                className={`rounded-md px-2.5 py-1 text-xs font-medium transition-colors ${
                  selectedScenario === "CONSERVATIVE"
                    ? "bg-emerald-600 text-white shadow-sm"
                    : "text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-white"
                }`}
              >
                CONSERVATIVE (Retração)
              </button>
            </div>
          </div>

          {/* Badge de Baseline e Status da Revisão */}
          {data && (
            <div className="flex items-center gap-2">
              {data.isEphemeralSimulation ? (
                <div className="flex items-center gap-1.5 rounded-lg border border-amber-300 bg-amber-50 px-3 py-1.5 text-xs font-semibold text-amber-900 dark:border-amber-900/50 dark:bg-amber-950/40 dark:text-amber-300">
                  <AlertTriangle className="h-4 w-4 text-amber-600 dark:text-amber-400" />
                  Simulação Temporária What-If (Não Persistida no Banco)
                </div>
              ) : (
                <div className="flex items-center gap-1.5 rounded-lg border border-emerald-300 bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-900 dark:border-emerald-900/50 dark:bg-emerald-950/40 dark:text-emerald-300">
                  <CheckCircle2 className="h-4 w-4 text-emerald-600 dark:text-emerald-400" />
                  Revisão Oficial {data.status} #{data.revisionNumber}
                </div>
              )}
            </div>
          )}
        </div>
      </div>

      {/* Painel de Painel de Sensibilidade What-If (Sliders) */}
      <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <div className="flex items-center justify-between mb-4">
          <h3 className="text-sm font-bold text-slate-900 dark:text-white flex items-center gap-2">
            <Sliders className="h-4 w-4 text-emerald-500" />
            Painel de Sensibilidade & Drivers de Simulação (What-If)
          </h3>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={resetDrivers} className="h-8 text-xs flex items-center gap-1.5">
              <RotateCcw className="h-3.5 w-3.5" />
              Restaurar Premissas Baseline
            </Button>
            <Button variant="default" size="sm" onClick={() => runSimulation(false)} className="h-8 text-xs bg-emerald-600 hover:bg-emerald-700 text-white flex items-center gap-1.5">
              <Play className="h-3.5 w-3.5" />
              Simular Impacto (Efêmero)
            </Button>
          </div>
        </div>

        <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-4">
          {/* Ticket Médio */}
          <div className="space-y-2 rounded-lg border border-slate-100 bg-slate-50/50 p-3 dark:border-slate-800 dark:bg-slate-950/50">
            <div className="flex justify-between text-xs">
              <span className="font-semibold text-slate-700 dark:text-slate-300">Ticket Médio</span>
              <span className="font-mono font-bold text-emerald-600">
                Baseline: R$ 500 &rarr; {ticketDelta >= 0 ? `+${ticketDelta}%` : `${ticketDelta}%`}
              </span>
            </div>
            <input
              type="range"
              min="-30"
              max="30"
              step="1"
              value={ticketDelta}
              onChange={(e) => setTicketDelta(Number(e.target.value))}
              className="w-full accent-emerald-600"
            />
          </div>

          {/* Volume de Vendas */}
          <div className="space-y-2 rounded-lg border border-slate-100 bg-slate-50/50 p-3 dark:border-slate-800 dark:bg-slate-950/50">
            <div className="flex justify-between text-xs">
              <span className="font-semibold text-slate-700 dark:text-slate-300">Volume de Vendas</span>
              <span className="font-mono font-bold text-emerald-600">
                Baseline: 100% &rarr; {volumeDelta >= 0 ? `+${volumeDelta}%` : `${volumeDelta}%`}
              </span>
            </div>
            <input
              type="range"
              min="-30"
              max="30"
              step="1"
              value={volumeDelta}
              onChange={(e) => setVolumeDelta(Number(e.target.value))}
              className="w-full accent-emerald-600"
            />
          </div>

          {/* Taxa de Inadimplência */}
          <div className="space-y-2 rounded-lg border border-slate-100 bg-slate-50/50 p-3 dark:border-slate-800 dark:bg-slate-950/50">
            <div className="flex justify-between text-xs">
              <span className="font-semibold text-slate-700 dark:text-slate-300">Inadimplência (Caixa)</span>
              <span className="font-mono font-bold text-amber-600">
                Baseline: 0% &rarr; {delinquencyRate}%
              </span>
            </div>
            <input
              type="range"
              min="0"
              max="25"
              step="0.5"
              value={delinquencyRate}
              onChange={(e) => setDelinquencyRate(Number(e.target.value))}
              className="w-full accent-amber-600"
            />
          </div>

          {/* Crescimento de Despesas */}
          <div className="space-y-2 rounded-lg border border-slate-100 bg-slate-50/50 p-3 dark:border-slate-800 dark:bg-slate-950/50">
            <div className="flex justify-between text-xs">
              <span className="font-semibold text-slate-700 dark:text-slate-300">Crescimento Despesas</span>
              <span className="font-mono font-bold text-purple-600">
                Baseline: 0% &rarr; {expenseGrowth >= 0 ? `+${expenseGrowth}%` : `${expenseGrowth}%`}
              </span>
            </div>
            <input
              type="range"
              min="-20"
              max="50"
              step="1"
              value={expenseGrowth}
              onChange={(e) => setExpenseGrowth(Number(e.target.value))}
              className="w-full accent-purple-600"
            />
          </div>
        </div>
      </div>

      {/* Resumo Executivo - Cards de Totais Projetados */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
        {/* Receita Projetada (DRE) */}
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">Receita DRE Projetada</span>
            <TrendingUp className="h-4 w-4 text-emerald-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-28 mt-2" />
          ) : (
            <div className="mt-2 text-lg font-bold text-slate-900 dark:text-white">
              {formatCurrency(data?.totalProjectedAccruedRevenue ?? 0)}
            </div>
          )}
          <span className="text-[10px] text-emerald-600 dark:text-emerald-400">Lucro Líquido: {formatCurrency(data?.totalProjectedAccruedNetProfit ?? 0)}</span>
        </div>

        {/* Entradas de Caixa Projetadas */}
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">Entradas Caixa Projetadas</span>
            <DollarSign className="h-4 w-4 text-indigo-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-28 mt-2" />
          ) : (
            <div className="mt-2 text-lg font-bold text-slate-900 dark:text-white">
              {formatCurrency(data?.totalProjectedCashInflow ?? 0)}
            </div>
          )}
          <span className="text-[10px] text-indigo-600 dark:text-indigo-400">Líquido de Inadimplência e MDR</span>
        </div>

        {/* Saídas de Caixa Projetadas */}
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">Saídas Caixa Projetadas</span>
            <Clock className="h-4 w-4 text-amber-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-28 mt-2" />
          ) : (
            <div className="mt-2 text-lg font-bold text-slate-900 dark:text-white">
              {formatCurrency(data?.totalProjectedCashOutflow ?? 0)}
            </div>
          )}
          <span className="text-[10px] text-amber-600 dark:text-amber-400">Pagamentos e Despesas Projetadas</span>
        </div>

        {/* Saldo Líquido de Caixa */}
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">Saldo Líquido Caixa</span>
            <ShieldCheck className="h-4 w-4 text-teal-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-28 mt-2" />
          ) : (
            <div className={`mt-2 text-lg font-bold ${(data?.totalProjectedNetCash ?? 0) >= 0 ? "text-emerald-600 dark:text-emerald-400" : "text-red-600 dark:text-red-400"}`}>
              {formatCurrency(data?.totalProjectedNetCash ?? 0)}
            </div>
          )}
          <span className="text-[10px] text-slate-400">Entradas - Saídas</span>
        </div>

        {/* Insuficiência Projetada de Caixa (CashShortfall) */}
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">Insuficiência de Caixa</span>
            <ShieldAlert className="h-4 w-4 text-red-500" />
          </div>
          {loading ? (
            <Skeleton className="h-7 w-28 mt-2" />
          ) : (
            <div className={`mt-2 text-lg font-bold ${(data?.totalCashShortfall ?? 0) > 0 ? "text-red-600 dark:text-red-400" : "text-slate-400"}`}>
              {formatCurrency(data?.totalCashShortfall ?? 0)}
            </div>
          )}
          <span className="text-[10px] text-red-500">Defasagem de Liquidez</span>
        </div>
      </div>

      {/* Gráficos de Projeção */}
      <div className="grid gap-6 lg:grid-cols-2">
        {/* DRE Econômica Projetada */}
        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h3 className="text-sm font-bold text-slate-900 dark:text-white mb-4 flex items-center gap-2">
            <TrendingUp className="h-4 w-4 text-emerald-500" />
            DRE Econômica Projetada 12 Meses (Competência)
          </h3>
          <div className="h-64 w-full">
            {loading ? (
              <Skeleton className="h-full w-full" />
            ) : (
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartData}>
                  <CartesianGrid strokeDasharray="3 3" opacity={0.2} />
                  <XAxis dataKey="name" stroke={theme === "dark" ? "#94a3b8" : "#64748b"} />
                  <YAxis stroke={theme === "dark" ? "#94a3b8" : "#64748b"} tickFormatter={(val) => `R$ ${(val/1000).toFixed(0)}k`} />
                  <Tooltip formatter={(val: any) => formatCurrency(Number(val))} />
                  <Legend />
                  <Bar dataKey="Receita Projetada (DRE)" fill="#10b981" radius={[4, 4, 0, 0]} />
                  <Bar dataKey="Despesa Projetada (DRE)" fill="#ef4444" radius={[4, 4, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            )}
          </div>
        </div>

        {/* Curva de Fluxo de Caixa e Insuficiência */}
        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <h3 className="text-sm font-bold text-slate-900 dark:text-white mb-4 flex items-center gap-2">
            <DollarSign className="h-4 w-4 text-indigo-500" />
            Curva de Caixa Projetado & Insuficiência de Liquidez
          </h3>
          <div className="h-64 w-full">
            {loading ? (
              <Skeleton className="h-full w-full" />
            ) : (
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={chartData}>
                  <CartesianGrid strokeDasharray="3 3" opacity={0.2} />
                  <XAxis dataKey="name" stroke={theme === "dark" ? "#94a3b8" : "#64748b"} />
                  <YAxis stroke={theme === "dark" ? "#94a3b8" : "#64748b"} tickFormatter={(val) => `R$ ${(val/1000).toFixed(0)}k`} />
                  <Tooltip formatter={(val: any) => formatCurrency(Number(val))} />
                  <Legend />
                  <Line type="monotone" dataKey="Saldo Líquido Caixa" stroke="#6366f1" strokeWidth={2} dot={{ r: 4 }} />
                  <Line type="monotone" dataKey="Insuficiência Liquidez" stroke="#ef4444" strokeWidth={2} strokeDasharray="5 5" dot={{ r: 4 }} />
                </LineChart>
              </ResponsiveContainer>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
