'use client';

import { useState, useEffect } from 'react';
import { Activity, RefreshCw, Shield, Zap } from 'lucide-react';
import { formatTime } from '@/lib/utils';

export default function Topbar() {
  const [overview, setOverview] = useState<any>(null);
  const [lastUpdated, setLastUpdated] = useState<string>(new Date().toISOString());
  const [refreshing, setRefreshing] = useState(false);

  const fetchOverview = async () => {
    setRefreshing(true);
    try {
      const response = await fetch('/api/overview');
      const data = await response.json();
      setOverview(data);
      setLastUpdated(new Date().toISOString());
    } catch (error) {
      console.error('Falha ao buscar visão geral:', error);
    } finally {
      setRefreshing(false);
    }
  };

  useEffect(() => {
    fetchOverview();
    const interval = setInterval(fetchOverview, 5000);
    return () => clearInterval(interval);
  }, []);

  const translateStatus = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'online':
      case 'ready':
      case 'success':
        return 'ATIVO';
      case 'partial':
      case 'warning':
        return 'ATENÇÃO';
      case 'offline':
      case 'blocked':
      case 'failed':
      case 'not-ready':
        return 'BLOQUEADO';
      default:
        return 'DESCONHECIDO';
    }
  };

  const translateRisk = (level: string) => {
    switch (level?.toLowerCase()) {
      case 'critical':
        return 'CRÍTICO';
      case 'high':
        return 'ALTO';
      case 'medium':
        return 'MÉDIO';
      case 'low':
        return 'BAIXO';
      default:
        return 'DESCONHECIDO';
    }
  };

  const getStatusColor = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'online':
      case 'ready':
      case 'success':
        return 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20 glow-green';
      case 'partial':
      case 'warning':
        return 'text-amber-400 bg-amber-500/10 border-amber-500/20 glow-orange';
      case 'offline':
      case 'blocked':
      case 'failed':
      case 'not-ready':
        return 'text-rose-400 bg-rose-500/10 border-rose-500/20 glow-red';
      default:
        return 'text-slate-400 bg-slate-500/10 border-slate-500/20';
    }
  };

  const getRiskColor = (level: string) => {
    switch (level?.toLowerCase()) {
      case 'critical':
        return 'text-rose-400 bg-rose-500/10 border-rose-500/20 glow-red';
      case 'high':
        return 'text-orange-400 bg-orange-500/10 border-orange-500/20 glow-orange';
      case 'medium':
        return 'text-amber-400 bg-amber-500/10 border-amber-500/20 glow-orange';
      case 'low':
        return 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20 glow-green';
      default:
        return 'text-slate-400 bg-slate-500/10 border-slate-500/20';
    }
  };

  return (
    <div className="border-b border-white/5 bg-slate-950/40 backdrop-blur-xl sticky top-0 z-50">
      <div className="container mx-auto px-6 py-4">
        <div className="flex items-center justify-between flex-wrap gap-4">
          <div className="flex items-center gap-4">
            <div className="flex items-center gap-3">
              <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
                <Shield className="w-6 h-6 text-purple-400 animate-pulse" />
              </div>
              <div>
                <h1 className="text-xl font-bold bg-gradient-to-r from-white via-slate-200 to-purple-300 bg-clip-text text-transparent tracking-tight">
                  Painel de Controle - Agentes de Ótica
                </h1>
                <p className="text-xs text-muted-foreground font-semibold tracking-wider">
                  SISTEMA OPERACIONAL DE ENGENHARIA
                </p>
              </div>
            </div>
            <span className="px-2.5 py-0.5 bg-purple-500/10 text-purple-400 text-[10px] font-black rounded-full border border-purple-500/25 tracking-widest shadow-inner">
              V5.0
            </span>
          </div>

          <div className="flex items-center gap-6 flex-wrap">
            <div className="flex items-center gap-2">
              <span className="text-xs text-muted-foreground font-semibold tracking-wider">AMBIENTE:</span>
              <span className="text-xs font-bold text-slate-200 bg-slate-900 border border-white/5 px-2.5 py-1 rounded-lg">
                Desenvolvimento
              </span>
            </div>

            <div className={`flex items-center gap-2 px-3 py-1.5 rounded-xl border text-xs font-bold ${getStatusColor(overview?.systemHealth)}`}>
              <Activity className="w-3.5 h-3.5" />
              <span className="opacity-80">STATUS:</span>
              <span>
                {translateStatus(overview?.systemHealth)}
              </span>
            </div>

            <div className={`flex items-center gap-2 px-3 py-1.5 rounded-xl border text-xs font-bold ${getRiskColor(overview?.riskLevel)}`}>
              <Zap className="w-3.5 h-3.5" />
              <span className="opacity-80">RISCO:</span>
              <span>
                {translateRisk(overview?.riskLevel)}
              </span>
            </div>

            <div className="flex items-center gap-2 text-xs text-muted-foreground font-medium">
              <span>Atualizado às:</span>
              <span className="font-mono text-slate-200 font-bold bg-slate-900/60 px-2.5 py-1 rounded-lg border border-white/5">
                {formatTime(lastUpdated)}
              </span>
            </div>

            <button
              onClick={fetchOverview}
              className={`p-2.5 rounded-xl bg-slate-900/60 hover:bg-slate-950 transition-all border border-white/5 hover:border-primary/40 active:scale-95 shadow-md ${
                refreshing ? 'animate-spin text-purple-400' : 'text-slate-300'
              }`}
              title="Atualizar Dados"
            >
              <RefreshCw className="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}

