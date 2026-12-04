"use client";

import React, { useState, useEffect } from "react";
import { 
  Users, 
  DollarSign, 
  Building2, 
  Clock, 
  TrendingUp, 
  AlertTriangle,
  FileText,
  ShieldCheck,
  CheckCircle2,
  Layers,
  ArrowUpRight
} from "lucide-react";
import Link from "next/link";
import { formatBRL } from "@/lib/finance/money";
import { formatCurrency } from "@/lib/utils";

export default function AdminDashboardPage() {
  const [data, setData] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    async function fetchMetrics() {
      try {
        const token = localStorage.getItem("admin_token");
        const response = await fetch("/api/admin-saas/ceo/dashboard-metrics", {
          headers: {
            "Authorization": `Bearer ${token}`
          }
        });
        if (!response.ok) {
          throw new Error("Erro ao buscar métricas executivas do CEO.");
        }
        const resData = await response.json();
        setData(resData);
      } catch (err: any) {
        setError(err.message ?? "Erro de conexão.");
      } finally {
        setLoading(false);
      }
    }
    fetchMetrics();
  }, []);

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[60vh] gap-4">
        <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
        <p className="text-sm text-slate-400">Carregando métricas executivas do CEO...</p>
      </div>
    );
  }

  if (error) {
    return (
      <div className="p-6 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl text-center">
        <p className="text-sm font-semibold">{error}</p>
        <button 
          onClick={() => window.location.reload()} 
          className="mt-4 px-4 py-1.5 bg-red-500 text-slate-950 text-xs font-semibold rounded-lg hover:bg-red-400 transition-colors"
        >
          Tentar Novamente
        </button>
      </div>
    );
  }

  const kpis = data?.kpis ?? {};
  const catalog = data?.catalog ?? {};

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <div className="flex items-center gap-2">
            <span className="px-2 py-0.5 rounded text-[10px] font-mono font-bold tracking-wider uppercase bg-cyan-950 text-cyan-400 border border-cyan-800/40">
              Control Plane Executive
            </span>
          </div>
          <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent mt-1">
            Dashboard Executivo CEO
          </h1>
          <p className="text-slate-400 text-sm mt-1">
            Indicadores de MRR, licenças por filial, recebimentos e inadimplência consolidados do banco PostgreSQL.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            href="/adminhbvisionx/finance/cobrancas"
            className="px-4 py-2 bg-cyan-600 hover:bg-cyan-500 text-slate-950 text-xs font-semibold rounded-lg transition-colors flex items-center gap-2 shadow-lg shadow-cyan-950/50"
          >
            <span>Gerenciar Mensalidades</span>
            <ArrowUpRight size={14} />
          </Link>
        </div>
      </div>

      {/* Grid de KPIs Financeiros Executivos */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        {/* MRR Ativo */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-cyan-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-cyan-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">MRR Ativo (Líquido)</span>
            <DollarSign className="text-cyan-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">{formatCurrency(kpis.activeMrr ?? 0)}</p>
            <p className="text-xs text-slate-400">
              Contratado: <span className="text-slate-300 font-semibold">{formatCurrency(kpis.contractedMrr ?? 0)}</span>
            </p>
          </div>
        </div>

        {/* Receita Recebida */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-emerald-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-emerald-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Receita Liquidada</span>
            <CheckCircle2 className="text-emerald-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-emerald-400">{formatCurrency(kpis.totalReceived ?? 0)}</p>
            <p className="text-xs text-slate-400">
              Em Aberto: <span className="text-amber-400 font-semibold">{formatCurrency(kpis.totalOpen ?? 0)}</span>
            </p>
          </div>
        </div>

        {/* Inadimplência e Vencidos */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-amber-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-amber-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Valor Vencido</span>
            <AlertTriangle className="text-amber-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-amber-400">{formatCurrency(kpis.totalOverdue ?? 0)}</p>
            <p className="text-xs text-slate-400">
              Taxa de Inadimplência: <span className="text-amber-400 font-semibold">{kpis.delinquencyRate ?? 0}%</span>
            </p>
          </div>
        </div>

        {/* Licenças de Filiais */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-blue-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-blue-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Lojas Licenciadas</span>
            <Building2 className="text-blue-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">{kpis.totalBranchLicenses ?? 0}</p>
            <p className="text-xs text-slate-400">
              <span className="text-emerald-400 font-semibold">{kpis.activeBranchLicenses ?? 0}</span> ativas • <span className="text-red-400 font-semibold">{kpis.delinquentBranchLicenses ?? 0}</span> pendentes
            </p>
          </div>
        </div>
      </div>

      {/* Grid de Distribuição de Planos e Redes */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Catálogo e Mix de Planos */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
          <div className="flex items-center justify-between border-b border-slate-800 pb-3">
            <span className="text-sm font-bold text-slate-200">Mix Comercial de Planos</span>
            <Layers className="text-cyan-400" size={16} />
          </div>
          <div className="space-y-3">
            <div className="p-3 bg-slate-950/60 border border-slate-800 rounded-xl flex items-center justify-between">
              <div>
                <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-slate-800 text-slate-300">BASIC</span>
                <p className="text-xs text-slate-400 mt-1">Preço catálogo: {formatCurrency(catalog.basicPrice ?? 299.00)}/mês</p>
              </div>
              <p className="text-lg font-bold text-slate-200">{kpis.basicCount ?? 0} lojas</p>
            </div>
            <div className="p-3 bg-slate-950/60 border border-cyan-800/30 rounded-xl flex items-center justify-between">
              <div>
                <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-cyan-950 text-cyan-300 border border-cyan-700/50">PRO ENTERPRISE</span>
                <p className="text-xs text-slate-400 mt-1">Preço catálogo: {formatCurrency(catalog.proPrice ?? 499.00)}/mês</p>
              </div>
              <p className="text-lg font-bold text-cyan-400">{kpis.proCount ?? 0} lojas</p>
            </div>
          </div>
          <div className="pt-2 text-xs text-slate-400">
            Descontos progressivos concedidos: <span className="text-cyan-400 font-semibold">{formatCurrency(kpis.commercialDiscountsTotal ?? 0)}/mês</span>
          </div>
        </div>

        {/* Empresas e Grupos Econômicos */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
          <div className="flex items-center justify-between border-b border-slate-800 pb-3">
            <span className="text-sm font-bold text-slate-200">Estrutura Empresarial</span>
            <Users className="text-blue-400" size={16} />
          </div>
          <div className="space-y-3 text-sm">
            <div className="flex justify-between py-1.5 border-b border-slate-800/50 text-slate-300">
              <span>Total de Empresas (Tenants)</span>
              <span className="font-bold">{kpis.totalTenants ?? 0}</span>
            </div>
            <div className="flex justify-between py-1.5 border-b border-slate-800/50 text-slate-300">
              <span>Empresas Ativas</span>
              <span className="font-bold text-emerald-400">{kpis.activeTenants ?? 0}</span>
            </div>
            <div className="flex justify-between py-1.5 border-b border-slate-800/50 text-slate-300">
              <span>Empresas Suspensas / Bloqueadas</span>
              <span className="font-bold text-red-400">{kpis.suspendedTenants ?? 0}</span>
            </div>
            <div className="flex justify-between py-1.5 border-b border-slate-800/50 text-slate-300">
              <span>Grupos Econômicos (Redes)</span>
              <span className="font-bold text-cyan-400">{kpis.customerGroupsCount ?? 0}</span>
            </div>
            <div className="flex justify-between py-1.5 text-slate-300">
              <span>CNPJs Jurídicos Cadastrados</span>
              <span className="font-bold text-slate-200">{kpis.legalEntitiesCount ?? 0}</span>
            </div>
          </div>
        </div>

        {/* Acesso e Alçadas de Confiança */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
          <div className="flex items-center justify-between border-b border-slate-800 pb-3">
            <span className="text-sm font-bold text-slate-200">Alçadas & Modo Confiança</span>
            <Clock className="text-amber-400" size={16} />
          </div>
          <div className="p-4 bg-slate-950/60 border border-amber-900/20 rounded-xl space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs text-slate-400">Liberações de 72h Vigentes:</span>
              <span className="text-xl font-bold text-amber-400">{kpis.activeTrustReleases ?? 0}</span>
            </div>
            <p className="text-xs text-slate-500">
              Garante acesso temporário auditável para regularização sem gerar baixas financeiras fictícias.
            </p>
            <div className="pt-2">
              <Link
                href="/adminhbvisionx/finance/modo-confianca"
                className="text-xs text-cyan-400 hover:text-cyan-300 underline font-medium"
              >
                Auditar liberações de confiança →
              </Link>
            </div>
          </div>
          <div className="pt-2">
            <Link
              href="/adminhbvisionx/audit"
              className="text-xs text-slate-400 hover:text-slate-200 flex items-center gap-1.5"
            >
              <ShieldCheck size={14} className="text-cyan-400" />
              <span>Verificar trilha completa de auditoria administrativa</span>
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
