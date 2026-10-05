"use client";

import React, { useState, useEffect } from "react";
import { 
  Users, 
  DollarSign, 
  Database, 
  RefreshCw, 
  TrendingUp, 
  AlertTriangle,
  History,
  Activity,
  ArrowUpRight
} from "lucide-react";

export default function AdminDashboardPage() {
  const [metrics, setMetrics] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    async function fetchMetrics() {
      try {
        const token = localStorage.getItem("admin_token");
        const response = await fetch("/api/admin-saas/dashboard/metrics", {
          headers: {
            "Authorization": `Bearer ${token}`
          }
        });
        if (!response.ok) {
          throw new Error("Erro ao buscar métricas administrativas.");
        }
        const data = await response.json();
        setMetrics(data);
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
        <p className="text-sm text-slate-400">Carregando painel...</p>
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

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <div>
        <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent">
          Dashboard Geral SaaS
        </h1>
        <p className="text-slate-400 text-sm mt-1">Visão integrada das operações, faturamento e suporte do ÓticaSaaS.</p>
      </div>

      {/* Grid de Cards Principais */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        {/* Tenants */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-cyan-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-cyan-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Empresas Reais</span>
            <Users className="text-cyan-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">{metrics?.tenants?.total ?? 0}</p>
            <p className="text-xs text-slate-400">
              <span className="text-cyan-400 font-semibold">{metrics?.tenants?.active ?? 0}</span> ativas • <span className="text-amber-500 font-semibold">{metrics?.tenants?.delinquent ?? 0}</span> inadimplentes
            </p>
          </div>
        </div>

        {/* Faturamento Previsto */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-blue-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-blue-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Previsão Mensal (MRR)</span>
            <DollarSign className="text-blue-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">
              R$ {metrics?.revenue?.predicted?.toLocaleString("pt-BR", { minimumFractionDigits: 2 }) ?? "0,00"}
            </p>
            <p className="text-xs text-slate-400">
              Recebido: R$ {metrics?.revenue?.received?.toLocaleString("pt-BR") ?? "0"}
            </p>
          </div>
        </div>

        {/* Integridade Backups */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-emerald-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-emerald-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Backups Executados</span>
            <Database className="text-emerald-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">{metrics?.backups?.total ?? 0}</p>
            <p className="text-xs text-slate-400 text-rose-400 flex items-center gap-1">
              <AlertTriangle size={12} /> {metrics?.backups?.stuck ?? 0} com falha ou travados
            </p>
          </div>
        </div>

        {/* Migrações de Dados */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl relative overflow-hidden group">
          <div className="absolute top-0 right-0 h-24 w-24 bg-purple-500/5 rounded-bl-[100px] pointer-events-none group-hover:bg-purple-500/10 transition-colors"></div>
          <div className="flex items-center justify-between mb-4">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-500">Migrações (Transfer)</span>
            <RefreshCw className="text-purple-400" size={20} />
          </div>
          <div className="space-y-1">
            <p className="text-3xl font-bold text-slate-100">{metrics?.migrations?.inProgress ?? 0}</p>
            <p className="text-xs text-slate-400">
              Falhas ativas: {metrics?.migrations?.failed ?? 0}
            </p>
          </div>
        </div>
      </div>

      {/* Seção Inferior: Logs e Eventos */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Ultimas ações internas */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl lg:col-span-2 space-y-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-2">
              <History size={18} className="text-slate-400" />
              <h2 className="text-lg font-bold text-slate-200">Ações Administrativas Recentes</h2>
            </div>
            <span className="text-xs text-slate-500 hover:text-slate-300 cursor-pointer flex items-center gap-1">
              Ver todas <ArrowUpRight size={12} />
            </span>
          </div>

          <div className="divide-y divide-slate-800/60 overflow-hidden">
            {metrics?.recentActions?.length > 0 ? (
              metrics.recentActions.map((log: any) => (
                <div key={log.Id} className="py-3 flex justify-between items-center text-sm">
                  <div className="space-y-0.5">
                    <p className="text-slate-300 font-medium">{log.Description}</p>
                    <p className="text-xs text-slate-500">
                      Entidade: {log.TargetEntity} • IP: {log.IpAddress}
                    </p>
                  </div>
                  <span className="text-xs text-slate-400">{new Date(log.CreatedAt).toLocaleString("pt-BR")}</span>
                </div>
              ))
            ) : (
              <p className="text-sm text-slate-500 py-4 text-center">Nenhuma ação recente registrada na auditoria.</p>
            )}
          </div>
        </div>

        {/* Status Operacional dos Gateways */}
        <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
          <div className="flex items-center gap-2">
            <Activity size={18} className="text-slate-400" />
            <h2 className="text-lg font-bold text-slate-200">Integridade de Integrações</h2>
          </div>

          <div className="space-y-4">
            <div className="flex items-center justify-between text-sm">
              <span className="text-slate-400">Gateway ASAAS</span>
              <span className="px-2 py-0.5 rounded text-xs font-semibold bg-emerald-950/30 text-emerald-400 border border-emerald-500/20">Operacional</span>
            </div>
            <div className="flex items-center justify-between text-sm">
              <span className="text-slate-400">Focus NF-e API</span>
              <span className="px-2 py-0.5 rounded text-xs font-semibold bg-emerald-950/30 text-emerald-400 border border-emerald-500/20">Operacional</span>
            </div>
            <div className="flex items-center justify-between text-sm">
              <span className="text-slate-400">Backup Storage</span>
              <span className="px-2 py-0.5 rounded text-xs font-semibold bg-emerald-950/30 text-emerald-400 border border-emerald-500/20">Conectado</span>
            </div>
            <div className="flex items-center justify-between text-sm">
              <span className="text-slate-400">WhatsApp Evolution API</span>
              <span className="px-2 py-0.5 rounded text-xs font-semibold bg-amber-950/30 text-amber-400 border border-amber-500/20">Instável</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
