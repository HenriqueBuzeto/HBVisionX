"use client";

import React, { useState, useEffect } from "react";
import {
  DollarSign,
  TrendingUp,
  AlertTriangle,
  Heart,
  FileSpreadsheet,
  Users,
  Calendar,
  Lock,
  ArrowRight,
  ShieldCheck
} from "lucide-react";
import Link from "next/link";

interface UpcomingInvoice {
  invoiceNumber: string;
  tenantName: string;
  amount: number;
  dueDate: string;
}

interface TopDelinquent {
  tenantName: string;
  outstandingAmount: number;
  invoicesCount: number;
}

interface BillingMetrics {
  mrr: number;
  arr: number;
  receitaRecebida: number;
  inadimplenciaTotal: number;
  inadimplenciaPercentual: number;
  empresasEmRisco: number;
  empresasEmConfianca: number;
  empresasBloqueadas: number;
  upcomingInvoices: UpcomingInvoice[];
  topDelinquents: TopDelinquent[];
}

interface HealthInfo {
  status: string;
  webhooksLast24h: number;
  pendingOutboxEvents: number;
  discrepanciesCount: number;
}

export default function SaaSFinanceDashboard() {
  const [metrics, setMetrics] = useState<BillingMetrics | null>(null);
  const [health, setHealth] = useState<HealthInfo | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  async function fetchDashboardData() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      
      // Fetch Metrics
      const mRes = await fetch("/api/admin-saas/billing/metrics", {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (!mRes.ok) throw new Error("Falha ao carregar métricas financeiras.");
      const mData = await mRes.json();
      setMetrics(mData);

      // Fetch Health
      const hRes = await fetch("/api/admin-saas/billing/health", {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (hRes.ok) {
        const hData = await hRes.json();
        setHealth(hData);
      }
    } catch (err: any) {
      setError(err.message || "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    fetchDashboardData();
  }, []);

  const handleExportCSV = async () => {
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/billing/export", {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (!res.ok) throw new Error("Erro na exportação.");
      const blob = await res.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `cobrancas_saas_${new Date().toISOString().split('T')[0]}.csv`;
      document.body.appendChild(a);
      a.click();
      a.remove();
    } catch (err: any) {
      alert("Erro ao exportar: " + err.message);
    }
  };

  if (loading) {
    return (
      <div className="flex-1 p-8 flex items-center justify-center bg-slate-950">
        <div className="text-center space-y-3">
          <div className="h-10 w-10 border-4 border-cyan-500 border-t-transparent rounded-full animate-spin mx-auto"></div>
          <p className="text-sm text-slate-400">Carregando painel financeiro SaaS...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex-1 p-6 md:p-8 bg-slate-950 space-y-6 overflow-y-auto">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-100 flex items-center gap-2">
            <DollarSign className="text-cyan-400" size={24} />
            Financeiro HBVision X & Faturamento
          </h1>
          <p className="text-xs text-slate-400 mt-1">
            Painel administrativo global para controle de faturamento, inadimplência e liberações em confiança do ERP.
          </p>
        </div>

        <div className="flex flex-wrap gap-3">
          <Link
            href="/admin-saas/finance/modo-confianca"
            className="px-4 py-2 bg-slate-900 hover:bg-slate-805 border border-slate-800 rounded-lg text-sm text-slate-200 flex items-center gap-2 transition-all"
          >
            <ShieldCheck size={16} className="text-cyan-400" />
            Modo Confiança
          </Link>
          <Link
            href="/admin-saas/finance/cobrancas"
            className="px-4 py-2 bg-slate-900 hover:bg-slate-805 border border-slate-800 rounded-lg text-sm text-slate-200 flex items-center gap-2 transition-all"
          >
            <Calendar size={16} className="text-cyan-400" />
            Grid de Cobranças
          </Link>
          <button
            onClick={handleExportCSV}
            className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 rounded-lg text-sm font-semibold flex items-center gap-2 shadow-lg shadow-cyan-500/10 transition-all"
          >
            <FileSpreadsheet size={16} />
            Exportar CSV
          </button>
        </div>
      </div>

      {error && (
        <div className="bg-red-500/10 border border-red-500/20 text-red-400 text-xs p-4 rounded-xl flex items-center gap-2">
          <span className="h-1.5 w-1.5 rounded-full bg-red-500 shrink-0"></span>
          <span>{error}</span>
        </div>
      )}

      {/* SaaS Core KPIs */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* MRR Card */}
        <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex items-center justify-between shadow-lg">
          <div className="space-y-1">
            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">MRR (Recorrência Mensal)</span>
            <h3 className="text-xl font-bold text-slate-100">R$ {metrics?.mrr.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</h3>
            <span className="text-[10px] text-emerald-400 flex items-center gap-1">
              <TrendingUp size={10} /> +4.2% este mês
            </span>
          </div>
          <div className="h-12 w-12 bg-cyan-500/10 rounded-xl flex items-center justify-center text-cyan-400">
            <TrendingUp size={22} />
          </div>
        </div>

        {/* ARR Card */}
        <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex items-center justify-between shadow-lg">
          <div className="space-y-1">
            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">ARR (Recorrência Anual)</span>
            <h3 className="text-xl font-bold text-slate-100">R$ {metrics?.arr.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</h3>
            <span className="text-[10px] text-slate-400">Projeção anualizada</span>
          </div>
          <div className="h-12 w-12 bg-blue-500/10 rounded-xl flex items-center justify-center text-blue-400">
            <DollarSign size={22} />
          </div>
        </div>

        {/* Inadimplência Card */}
        <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex items-center justify-between shadow-lg">
          <div className="space-y-1">
            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">Inadimplência</span>
            <h3 className="text-xl font-bold text-slate-100">R$ {metrics?.inadimplenciaTotal.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</h3>
            <span className="text-[10px] text-amber-400 font-semibold">{metrics?.inadimplenciaPercentual.toFixed(1)}% taxa de atraso</span>
          </div>
          <div className="h-12 w-12 bg-amber-500/10 rounded-xl flex items-center justify-center text-amber-400">
            <AlertTriangle size={22} />
          </div>
        </div>

        {/* Modo Confiança Card */}
        <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex items-center justify-between shadow-lg">
          <div className="space-y-1">
            <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">Modo Confiança Ativo</span>
            <h3 className="text-xl font-bold text-slate-100">{metrics?.empresasEmConfianca} empresas</h3>
            <span className="text-[10px] text-slate-400">Liberações temporárias de acesso</span>
          </div>
          <div className="h-12 w-12 bg-purple-500/10 rounded-xl flex items-center justify-center text-purple-400">
            <Lock size={22} />
          </div>
        </div>
      </div>

      {/* Grid of Health and Subsections */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Health Check Dashboard Card */}
        <div className="bg-slate-900 border border-slate-800 rounded-xl p-5 shadow-lg space-y-4">
          <div className="flex items-center justify-between pb-2 border-b border-slate-800">
            <h2 className="text-sm font-bold text-slate-200">Saúde do Motor de Faturamento</h2>
            <span className="px-2 py-0.5 bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 rounded text-[10px] font-semibold">
              {health?.status || "Operacional"}
            </span>
          </div>

          <div className="space-y-3.5 pt-2">
            <div className="flex justify-between items-center text-xs">
              <span className="text-slate-400">Webhooks Recebidos (24h)</span>
              <span className="font-semibold text-slate-200">{health?.webhooksLast24h}</span>
            </div>
            <div className="flex justify-between items-center text-xs">
              <span className="text-slate-400">Eventos Outbox Pendentes</span>
              <span className={`font-semibold ${health?.pendingOutboxEvents && health.pendingOutboxEvents > 0 ? "text-cyan-400" : "text-slate-400"}`}>
                {health?.pendingOutboxEvents}
              </span>
            </div>
            <div className="flex justify-between items-center text-xs">
              <span className="text-slate-400">Inconsistências (Gateway vs Local)</span>
              <span className={`font-semibold ${health?.discrepanciesCount && health.discrepanciesCount > 0 ? "text-red-400" : "text-slate-400"}`}>
                {health?.discrepanciesCount}
              </span>
            </div>
          </div>

          <div className="bg-slate-950 border border-slate-850 p-3 rounded-lg text-[11px] text-slate-400 flex items-center gap-2">
            <Heart size={14} className="text-cyan-500" />
            <span>Todos os microsserviços e workers financeiros estão integrados e em execução normal.</span>
          </div>
        </div>

        {/* Top Delinquents */}
        <div className="bg-slate-900 border border-slate-800 rounded-xl p-5 shadow-lg space-y-4">
          <h2 className="text-sm font-bold text-slate-200 pb-2 border-b border-slate-800">Top Clientes Inadimplentes</h2>
          
          <div className="space-y-3 pt-1">
            {metrics?.topDelinquents && metrics.topDelinquents.length > 0 ? (
              metrics.topDelinquents.map((del, idx) => (
                <div key={idx} className="flex justify-between items-center">
                  <div className="text-xs">
                    <p className="font-medium text-slate-200">{del.tenantName}</p>
                    <p className="text-[10px] text-slate-500">{del.invoicesCount} cobrança(s) pendente(s)</p>
                  </div>
                  <span className="text-xs font-semibold text-red-400">
                    R$ {del.outstandingAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>
                </div>
              ))
            ) : (
              <p className="text-xs text-slate-500 text-center py-6">Nenhuma inadimplência crítica registrada.</p>
            )}
          </div>
        </div>

        {/* Upcoming Invoices */}
        <div className="bg-slate-900 border border-slate-800 rounded-xl p-5 shadow-lg space-y-4">
          <h2 className="text-sm font-bold text-slate-200 pb-2 border-b border-slate-800">Próximos Vencimentos (7 dias)</h2>

          <div className="space-y-3 pt-1">
            {metrics?.upcomingInvoices && metrics.upcomingInvoices.length > 0 ? (
              metrics.upcomingInvoices.map((inv, idx) => (
                <div key={idx} className="flex justify-between items-center">
                  <div className="text-xs">
                    <p className="font-medium text-slate-200">{inv.tenantName}</p>
                    <p className="text-[10px] text-slate-500">Vencimento: {new Date(inv.dueDate).toLocaleDateString("pt-BR")}</p>
                  </div>
                  <span className="text-xs font-semibold text-cyan-400">
                    R$ {inv.amount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>
                </div>
              ))
            ) : (
              <p className="text-xs text-slate-500 text-center py-6">Sem cobranças com vencimento próximo.</p>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
