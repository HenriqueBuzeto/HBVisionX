"use client";

import { useEffect, useState, useMemo } from "react";
import { useRouter } from "next/navigation";
import { useTheme } from "@/components/providers/ThemeProvider";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { Skeleton } from "@/components/ui/skeleton";
import { DashboardTopbar } from "@/features/dashboard/components/DashboardTopbar";
import { PermissionGate } from "@/components/security/PermissionGate";
import { DashboardSellerPerformance, type SellerSummaryData } from "@/features/dashboard/components/DashboardSellerPerformance";
import {
  dashboardFiltersDefaults,
  dashboardFiltersSchema,
  type DashboardFiltersValues
} from "@/features/dashboard/filters-schema";
import {
  TrendingUp,
  DollarSign,
  AlertTriangle,
  Users,
  ShoppingBag,
  CreditCard,
  Percent,
  Calendar,
  XCircle,
  Package,
  Activity,
  UserCheck,
  UserX,
  Award,
  Cake,
  MessageCircle,
  ShieldCheck,
  Wallet
} from "lucide-react";
import {
  ResponsiveContainer,
  AreaChart,
  Area,
  XAxis,
  YAxis,
  Tooltip,
  CartesianGrid,
  BarChart,
  Bar,
  Cell,
  Legend
} from "recharts";

type ExecutiveKPIs = {
  commercial: {
    salesTodayCount: number;
    salesTodayRevenue: number;
    averageTicketToday: number;
    canceledTodayCount: number;
    canceledTodayAmount: number;
  };
  financial: {
    receivedToday: number;
    expectedBalance: number;
    actualBalance: number;
    delinquencyTotalAmount: number;
    delinquentCustomersCount: number;
  };
  stock: {
    lowStockCount: number;
    criticalStockCount: number;
    noTurnoverCount: number;
    totalStockValue: number;
  };
  customers: {
    activeCustomersCount: number;
    newCustomersCount: number;
    vipCustomersCount: number;
    inactiveCustomersCount: number;
  };
  charts: {
    salesTrend: Array<{ date: string; amount: number; count: number }>;
    cashFlowTrend: Array<{ date: string; inflow: number; outflow: number }>;
    stockAlerts: Array<{ status: string; count: number }>;
    customerSegments: Array<{ segment: string; count: number }>;
  };
};

const COLORS = ["#10b981", "#fb923c", "#ef4444", "#8b5cf6", "#3b82f6"];

export default function DashboardPage() {
  const router = useRouter();
  const { theme } = useTheme();
  const { can, isLoaded: securityLoaded, user } = useSecurity();
  const [loading, setLoading] = useState(true);
  const [data, setData] = useState<ExecutiveKPIs | null>(null);
  const [sellerData, setSellerData] = useState<SellerSummaryData | null>(null);
  const [loadingSeller, setLoadingSeller] = useState(false);
  const [bdays, setBdays] = useState<any[]>([]);
  const [loadingBdays, setLoadingBdays] = useState(true);
  const isDark = theme === "dark";

  // Capacidades dinâmicas resolvidas por permissões efetivas
  const canViewFinancial = useMemo(() => {
    if (!securityLoaded) return false;
    return (
      can("finance.dashboard.view") ||
      can("dashboard.kpi.cash_balance.view") ||
      can("dashboard.kpi.expected_balance.view") ||
      can("dashboard.chart.cash_flow.view")
    );
  }, [can, securityLoaded]);

  const canViewCommercial = useMemo(() => {
    if (!securityLoaded) return false;
    return can("dashboard.view") || can("sales.view");
  }, [can, securityLoaded]);

  const canViewSensitiveContact = useMemo(() => {
    if (!securityLoaded) return false;
    return can("customers.sensitive_data.view");
  }, [can, securityLoaded]);

  const canOperateCash = useMemo(() => {
    if (!securityLoaded) return false;
    return can("cash.access") && !canViewFinancial;
  }, [can, canViewFinancial, securityLoaded]);

  // Se o usuário não tem acesso financeiro corporativo nem visão gerencial de estoque, habilitamos a experiência dedicada de vendedor
  const isSalesRepresentativeExperience = useMemo(() => {
    if (!securityLoaded) return false;
    return !canViewFinancial && can("sales.view");
  }, [can, canViewFinancial, securityLoaded]);

  const form = useForm<DashboardFiltersValues>({
    resolver: zodResolver(dashboardFiltersSchema),
    defaultValues: dashboardFiltersDefaults
  });
  
  const filters = form.watch();

  // Carregar dados gerais do dashboard
  async function loadDashboard() {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (filters.period) params.append("period", filters.period);
      if (filters.branch && filters.branch !== "all") params.append("branchId", filters.branch);

      const res = await fetch(`/api/dashboard/summary?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar dashboard");

      const payload = await res.json();
      setData(payload);
    } catch (err) {
      console.error(err);
      toast.error("Não foi possível carregar os dados do dashboard.");
    } finally {
      setLoading(false);
    }
  }

  // Carregar dados específicos de vendedor se aplicável
  async function loadSellerSummary() {
    if (!can("sales.view")) return;
    setLoadingSeller(true);
    try {
      const res = await fetch("/api/dashboard/seller-summary");
      if (!res.ok) return;
      const payload = await res.json();
      setSellerData(payload);
    } catch (err) {
      console.error("Erro ao carregar resumo do vendedor:", err);
    } finally {
      setLoadingSeller(false);
    }
  }

  // Carregar aniversariantes com controle de acesso aos dados de contato
  useEffect(() => {
    async function loadBirthdays() {
      try {
        const res = await fetch("/api/cadastros/clientes?page=1&pageSize=300");
        if (!res.ok) return;
        const payload = await res.json();
        const items = payload?.items ?? [];
        const today = new Date();

        const list = items
          .map((c: any) => {
            if (!c.data?.birthDate) return null;
            const [yearStr, monthStr, dayStr] = c.data.birthDate.split("-");
            const birthMonth = parseInt(monthStr);
            const birthDay = parseInt(dayStr);
            if (isNaN(birthMonth) || isNaN(birthDay)) return null;

            const nextBday = new Date(today.getFullYear(), birthMonth - 1, birthDay);
            if (nextBday < today && nextBday.toDateString() !== today.toDateString()) {
              nextBday.setFullYear(today.getFullYear() + 1);
            }
            const diffTime = nextBday.getTime() - today.getTime();
            const daysRemaining = nextBday.toDateString() === today.toDateString() ? 0 : Math.ceil(diffTime / (1000 * 60 * 60 * 24));

            return {
              id: c.id,
              name: c.data.name,
              phone: c.data.contact?.phone ?? "",
              day: birthDay,
              month: birthMonth,
              daysRemaining
            };
          })
          .filter((x: any) => x !== null)
          .filter((x: any) => x.daysRemaining <= 7)
          .sort((a: any, b: any) => a.daysRemaining - b.daysRemaining);

        setBdays(list.slice(0, 5));
      } catch (err) {
        console.error("Erro ao carregar aniversariantes no dashboard:", err);
      } finally {
        setLoadingBdays(false);
      }
    }

    loadBirthdays();
  }, []);

  useEffect(() => {
    if (securityLoaded) {
      loadDashboard();
      if (can("sales.view")) {
        loadSellerSummary();
      }
    }
  }, [filters.period, filters.branch, securityLoaded]);

  function handleRefresh() {
    Promise.all([loadDashboard(), loadSellerSummary()]).then(() => {
      toast.success("Dashboard atualizado com sucesso");
    });
  }

  function handleExport() {
    if (!data) return;
    try {
      let csvContent = "data:text/csv;charset=utf-8,\uFEFF";
      csvContent += "ERP Ótica - Dashboard Executivo\n";
      csvContent += `Gerado em: ${new Date().toLocaleString("pt-BR")}\n\n`;

      csvContent += "SEÇÃO COMERCIAL\n";
      csvContent += `Vendas Hoje;${data.commercial.salesTodayCount}\n`;
      csvContent += `Faturamento Hoje;R$ ${data.commercial.salesTodayRevenue.toFixed(2)}\n`;
      csvContent += `Ticket Médio Hoje;R$ ${data.commercial.averageTicketToday.toFixed(2)}\n`;
      csvContent += `Vendas Canceladas Hoje;${data.commercial.canceledTodayCount}\n`;
      csvContent += `Valor Cancelado Hoje;R$ ${data.commercial.canceledTodayAmount.toFixed(2)}\n\n`;

      if (canViewFinancial) {
        csvContent += "SEÇÃO FINANCEIRA\n";
        csvContent += `Recebido Hoje;R$ ${data.financial.receivedToday.toFixed(2)}\n`;
        csvContent += `Saldo Atual;R$ ${data.financial.actualBalance.toFixed(2)}\n`;
        csvContent += `Saldo Previsto;R$ ${data.financial.expectedBalance.toFixed(2)}\n`;
        csvContent += `Total Inadimplência;R$ ${data.financial.delinquencyTotalAmount.toFixed(2)}\n`;
        csvContent += `Clientes Inadimplentes;${data.financial.delinquentCustomersCount}\n\n`;
      }

      const encodedUri = encodeURI(csvContent);
      const link = document.createElement("a");
      link.setAttribute("href", encodedUri);
      link.setAttribute("download", `dashboard_executivo_${new Date().toISOString().split("T")[0]}.csv`);
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      toast.success("CSV exportado com sucesso!");
    } catch {
      toast.error("Erro ao exportar dashboard.");
    }
  }

  function onFilterChange(key: keyof DashboardFiltersValues, value: string | null) {
    if (value !== null) {
      form.setValue(key, value as any);
    }
  }

  if (!securityLoaded) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-28 rounded-2xl" />
        <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
          {[...Array(4)].map((_, i) => (
            <Skeleton key={i} className="h-28 rounded-2xl" />
          ))}
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-8">
      {/* Topbar com filtros e permissões dinâmicas */}
      <DashboardTopbar
        role={isSalesRepresentativeExperience ? "vendedor" : "gerente"}
        title={isSalesRepresentativeExperience ? "Meu Painel de Vendas" : "Visão Estratégica & Executiva"}
        subtitle={
          isSalesRepresentativeExperience
            ? "Acompanhamento pessoal de metas, atendimentos, entregas e relacionamentos"
            : "Indicadores principais, faturamento consolidado e operações em tempo real"
        }
        filters={filters}
        onFilterChange={onFilterChange}
        onRefresh={handleRefresh}
        onExport={handleExport}
      />

      {loading || !data ? (
        <div className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
            {[...Array(4)].map((_, i) => (
              <Skeleton key={i} className="h-28 rounded-2xl" />
            ))}
          </div>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <Skeleton className="h-80 rounded-2xl" />
            <Skeleton className="h-80 rounded-2xl" />
          </div>
        </div>
      ) : (
        <div className="space-y-10">
          {/* Seção A: Experiência Exclusiva do Vendedor / Consultor Óptico */}
          {isSalesRepresentativeExperience && (
            <DashboardSellerPerformance
              data={sellerData}
              loading={loadingSeller}
            />
          )}

          {/* Seção B: Experiência Executiva / Gerencial Comercial (Quando tem permissão comercial geral) */}
          {!isSalesRepresentativeExperience && canViewCommercial && (
            <div className="space-y-4">
              <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
                <ShoppingBag className="h-5 w-5 text-orange-500" />
                Indicadores Comerciais (Hoje)
              </h2>
              <div className="grid grid-cols-1 md:grid-cols-5 gap-4">
                <PermissionGate permission="dashboard.kpi.sales_count.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-orange">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Vendas Hoje</div>
                    <div className="text-2xl font-bold text-foreground">{data.commercial.salesTodayCount}</div>
                    <Activity className="absolute right-4 bottom-4 h-10 w-10 text-orange-500/5 group-hover:text-orange-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.revenue.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-green">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Faturamento Hoje</div>
                    <div className="text-2xl font-bold text-foreground">
                      R$ {data.commercial.salesTodayRevenue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <TrendingUp className="absolute right-4 bottom-4 h-10 w-10 text-green-500/5 group-hover:text-green-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.average_ticket.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-blue">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Ticket Médio</div>
                    <div className="text-2xl font-bold text-foreground">
                      R$ {data.commercial.averageTicketToday.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <DollarSign className="absolute right-4 bottom-4 h-10 w-10 text-blue-500/5 group-hover:text-blue-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.canceled_count.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-red">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Vendas Canceladas</div>
                    <div className="text-2xl font-bold text-red-500">{data.commercial.canceledTodayCount}</div>
                    <XCircle className="absolute right-4 bottom-4 h-10 w-10 text-red-500/5 group-hover:text-red-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.canceled_amount.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-red">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Valor Cancelado</div>
                    <div className="text-2xl font-bold text-red-500">
                      R$ {data.commercial.canceledTodayAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <Percent className="absolute right-4 bottom-4 h-10 w-10 text-red-500/5 group-hover:text-red-500/15 transition-colors" />
                  </div>
                </PermissionGate>
              </div>
            </div>
          )}

          {/* Seção C: Finanças & Liquidez (Exibida SOMENTE para usuários com autorização financeira canônica) */}
          {canViewFinancial && (
            <div className="space-y-4">
              <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
                <CreditCard className="h-5 w-5 text-orange-500" />
                Finanças & Liquidez Corporativa
              </h2>
              <div className="grid grid-cols-1 md:grid-cols-5 gap-4">
                <PermissionGate permission="dashboard.kpi.received_today.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-green">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Recebido Hoje</div>
                    <div className="text-2xl font-bold text-green-500">
                      R$ {data.financial.receivedToday.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <UserCheck className="absolute right-4 bottom-4 h-10 w-10 text-green-500/5 group-hover:text-green-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.cash_balance.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-blue">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Saldo Atual (Caixa)</div>
                    <div className="text-2xl font-bold text-foreground">
                      R$ {data.financial.actualBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <DollarSign className="absolute right-4 bottom-4 h-10 w-10 text-emerald-500/5 group-hover:text-emerald-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.expected_balance.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-purple">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Saldo Previsto</div>
                    <div className="text-2xl font-bold text-foreground">
                      R$ {data.financial.expectedBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <Calendar className="absolute right-4 bottom-4 h-10 w-10 text-indigo-500/5 group-hover:text-indigo-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.delinquency_amount.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-red">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Total Inadimplência</div>
                    <div className="text-2xl font-bold text-red-500">
                      R$ {data.financial.delinquencyTotalAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                    <AlertTriangle className="absolute right-4 bottom-4 h-10 w-10 text-red-500/5 group-hover:text-red-500/15 transition-colors" />
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.delinquent_count.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-1 relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-red">
                    <div className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Clientes Inadimplentes</div>
                    <div className="text-2xl font-bold text-red-500">{data.financial.delinquentCustomersCount}</div>
                    <UserX className="absolute right-4 bottom-4 h-10 w-10 text-red-500/5 group-hover:text-red-500/15 transition-colors" />
                  </div>
                </PermissionGate>
              </div>
            </div>
          )}

          {/* Seção D: Painel de Caixa para Operador (quando não possui acesso financeiro geral mas opera caixa) */}
          {canOperateCash && (
            <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-6 shadow-sm space-y-4">
              <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
                <Wallet className="h-5 w-5 text-emerald-500" />
                Operação de Caixa & PDV (Hoje)
              </h2>
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div className="p-4 rounded-xl border border-white/10 bg-white/40 dark:bg-neutral-800/40">
                  <span className="text-xs text-muted-foreground uppercase font-semibold">Total Recebido Hoje</span>
                  <div className="text-2xl font-bold text-emerald-600 mt-1">
                    R$ {data.financial.receivedToday.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </div>
                </div>
                <PermissionGate permission="cash.balance.view" fallback={<></>}>
                  <div className="p-4 rounded-xl border border-white/10 bg-white/40 dark:bg-neutral-800/40">
                    <span className="text-xs text-muted-foreground uppercase font-semibold">Saldo Atual da Sessão</span>
                    <div className="text-2xl font-bold text-foreground mt-1">
                      R$ {data.financial.actualBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                </PermissionGate>
                <div
                  onClick={() => router.push("/comercial/pdv")}
                  className="p-4 rounded-xl border border-primary/20 bg-primary/5 hover:bg-primary/10 transition-colors cursor-pointer flex flex-col justify-center"
                >
                  <span className="text-xs font-bold text-primary uppercase">Acessar Frente de Caixa</span>
                  <span className="text-xs text-muted-foreground mt-0.5">Abrir tela de vendas e recebimento no PDV</span>
                </div>
              </div>
            </div>
          )}

          {/* Seção E: Gráficos de Fluxo de Caixa e Vendas */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <PermissionGate permission="dashboard.chart.sales_trend.view" fallback={<></>}>
              <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm">
                <h3 className="text-sm font-semibold text-foreground mb-4">Evolução e Tendência de Vendas</h3>
                <div className="h-80">
                  <ResponsiveContainer width="100%" height="100%">
                    <AreaChart data={data.charts.salesTrend}>
                      <defs>
                        <linearGradient id="colorSales" x1="0" y1="0" x2="0" y2="1">
                          <stop offset="5%" stopColor="#f97316" stopOpacity={0.4}/>
                          <stop offset="95%" stopColor="#f97316" stopOpacity={0}/>
                        </linearGradient>
                      </defs>
                      <CartesianGrid strokeDasharray="3 3" opacity={0.1} />
                      <XAxis dataKey="date" stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                      <YAxis stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                      <Tooltip formatter={(value) => [`R$ ${Number(value).toFixed(2)}`, "Faturamento"]} />
                      <Area type="monotone" dataKey="amount" stroke="#f97316" fillOpacity={1} fill="url(#colorSales)" strokeWidth={2} />
                    </AreaChart>
                  </ResponsiveContainer>
                </div>
              </div>
            </PermissionGate>

            {/* Gráfico de Entradas vs Saídas: estritamente restrito a finanças */}
            {canViewFinancial && (
              <PermissionGate permission="dashboard.chart.cash_flow.view" fallback={<></>}>
                <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm">
                  <h3 className="text-sm font-semibold text-foreground mb-4">Entradas vs Saídas por Período</h3>
                  <div className="h-80">
                    <ResponsiveContainer width="100%" height="100%">
                      <BarChart data={data.charts.cashFlowTrend}>
                        <CartesianGrid strokeDasharray="3 3" opacity={0.1} />
                        <XAxis dataKey="date" stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                        <YAxis stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                        <Tooltip formatter={(value) => [`R$ ${Number(value).toFixed(2)}`]} />
                        <Legend />
                        <Bar dataKey="inflow" fill="#10b981" name="Entradas" radius={[4, 4, 0, 0]} />
                        <Bar dataKey="outflow" fill="#ef4444" name="Saídas" radius={[4, 4, 0, 0]} />
                      </BarChart>
                    </ResponsiveContainer>
                  </div>
                </div>
              </PermissionGate>
            )}
          </div>

          {/* Seção F: Estoque e Clientes / Aniversariantes */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {/* Estoque */}
            <div className="space-y-4">
              <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
                <Package className="h-5 w-5 text-orange-500" />
                Estoque & Inventário
              </h2>
              <div className="grid grid-cols-2 gap-4">
                <PermissionGate permission="dashboard.kpi.low_stock.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-amber">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Baixo Estoque</div>
                    <div className="text-2xl font-bold text-amber-500">{data.stock.lowStockCount}</div>
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.critical_stock.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-red">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Estoque Crítico (Zerado)</div>
                    <div className="text-2xl font-bold text-red-500">{data.stock.criticalStockCount}</div>
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.no_turnover.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-zinc">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Produtos Sem Giro (30d)</div>
                    <div className="text-2xl font-bold text-foreground">{data.stock.noTurnoverCount}</div>
                  </div>
                </PermissionGate>
                <PermissionGate permission="dashboard.kpi.stock_value.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-blue">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Valor do Estoque</div>
                    <div className="text-2xl font-bold text-foreground">
                      R$ {data.stock.totalStockValue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                </PermissionGate>
              </div>

              {/* Aniversariantes do Dia & Semana */}
              <PermissionGate permission="dashboard.widget.birthdays.view" fallback={<></>}>
                <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm space-y-4">
                  <div className="flex items-center justify-between">
                    <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                      <Cake className="w-4 h-4 text-orange-500" />
                      Aniversariantes (Dia / Semana)
                    </h3>
                    <button
                      onClick={() => router.push("/cadastros/clientes/aniversariantes")}
                      className="text-xs text-orange-500 hover:text-orange-600 font-semibold"
                    >
                      Ver todos
                    </button>
                  </div>

                  {loadingBdays ? (
                    <div className="py-6 text-center text-xs text-muted-foreground">Carregando aniversariantes...</div>
                  ) : bdays.length === 0 ? (
                    <div className="py-6 text-center text-xs text-muted-foreground">Nenhum aniversariante esta semana.</div>
                  ) : (
                    <div className="overflow-x-auto">
                      <table className="w-full text-left text-xs border-collapse">
                        <thead>
                          <tr className="border-b border-slate-100 text-[10px] font-bold uppercase tracking-wider text-slate-500">
                            <th className="pb-2">Cliente</th>
                            <th className="pb-2">Dia/Mês</th>
                            <th className="pb-2">Status</th>
                            {canViewSensitiveContact && <th className="pb-2 text-right">Ação</th>}
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-55/50">
                          {bdays.map((b) => {
                            const isToday = b.daysRemaining === 0;
                            return (
                              <tr key={b.id} className="hover:bg-slate-50/50 transition-colors">
                                <td className="py-2.5 font-semibold text-slate-800">{b.name}</td>
                                <td className="py-2.5 text-slate-600">
                                  {String(b.day).padStart(2, "0")}/{String(b.month).padStart(2, "0")}
                                </td>
                                <td className="py-2.5">
                                  {isToday ? (
                                    <span className="inline-flex items-center rounded-full bg-red-100 px-2 py-0.5 text-[10px] font-bold text-red-700">
                                      Hoje 🎉
                                    </span>
                                  ) : (
                                    <span className="inline-flex items-center rounded-full bg-blue-100 px-2 py-0.5 text-[10px] font-semibold text-blue-700">
                                      Em {b.daysRemaining} dias
                                    </span>
                                  )}
                                </td>
                                {canViewSensitiveContact && (
                                  <td className="py-2.5 text-right">
                                    <button
                                      onClick={() => {
                                        const cleanPhone = b.phone.replace(/\D/g, "");
                                        if (!cleanPhone) {
                                          toast.error("Telefone não cadastrado");
                                          return;
                                        }
                                        const message = encodeURIComponent(
                                          `Olá ${b.name}! Nós da Ótica desejamos a você um feliz aniversário repleto de paz, saúde e conquistas. Parabéns pelo seu dia! 🎉🎂`
                                        );
                                        window.open(`https://wa.me/55${cleanPhone}?text=${message}`, "_blank");
                                      }}
                                      className="inline-flex items-center gap-1 bg-emerald-500 hover:bg-emerald-600 text-white text-[10px] font-bold py-1 px-2.5 rounded-lg transition-colors"
                                    >
                                      <MessageCircle className="w-3.5 h-3.5" />
                                      WhatsApp
                                    </button>
                                  </td>
                                )}
                              </tr>
                            );
                          })}
                        </tbody>
                      </table>
                    </div>
                  )}
                </div>
              </PermissionGate>
            </div>

            {/* Clientes & CRM */}
            <div className="space-y-4">
              <h2 className="text-base font-semibold text-foreground flex items-center gap-2">
                <Users className="h-5 w-5 text-orange-500" />
                Clientes & CRM
              </h2>
              <div className="grid grid-cols-2 gap-4">
                <PermissionGate permission="dashboard.kpi.active_customers.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-green">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Clientes Ativos</div>
                    <div className="text-2xl font-bold text-foreground">{data.customers.activeCustomersCount}</div>
                  </div>
                </PermissionGate>
                <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-orange">
                  <div className="text-xs font-semibold text-muted-foreground uppercase">Novos Clientes</div>
                  <div className="text-2xl font-bold text-green-500">{data.customers.newCustomersCount}</div>
                </div>
                <PermissionGate permission="dashboard.kpi.vip_customers.view" fallback={<></>}>
                  <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-purple">
                    <div className="text-xs font-semibold text-muted-foreground uppercase">Clientes VIPs</div>
                    <div className="text-2xl font-bold text-indigo-500 flex items-center gap-1">
                      {data.customers.vipCustomersCount}
                      <Award className="h-5 w-5 text-yellow-500" />
                    </div>
                  </div>
                </PermissionGate>
                <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm relative overflow-hidden group hover:scale-[1.02] transition-all card-premium-zinc">
                  <div className="text-xs font-semibold text-muted-foreground uppercase">Clientes Inativos</div>
                  <div className="text-2xl font-bold text-muted-foreground">{data.customers.inactiveCustomersCount}</div>
                </div>
              </div>

              {/* Gráfico de Barras Segmentação RFM */}
              <div className="rounded-2xl border border-white/10 dark:bg-neutral-900/50 bg-white/50 backdrop-blur-xl p-5 shadow-sm">
                <h3 className="text-sm font-semibold text-foreground mb-4">Segmentação de Clientes (RFM)</h3>
                <div className="h-56">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.charts.customerSegments}>
                      <CartesianGrid strokeDasharray="3 3" opacity={0.1} />
                      <XAxis dataKey="segment" stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                      <YAxis stroke="#888888" fontSize={11} tickLine={false} axisLine={false} />
                      <Tooltip formatter={(value) => [`${value} clientes`, "Total"]} />
                      <Bar dataKey="count" fill="#8b5cf6" radius={[4, 4, 0, 0]} maxBarSize={45}>
                        {data.charts.customerSegments.map((entry, index) => (
                          <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                        ))}
                      </Bar>
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
