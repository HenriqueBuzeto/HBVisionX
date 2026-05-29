'use client';

import { useState, useEffect } from 'react';
import { GitBranch, Rocket, AlertTriangle, Cpu, CheckCircle } from 'lucide-react';

export default function GitDeployPanel() {
  const [overview, setOverview] = useState<any>(null);

  useEffect(() => {
    const fetchOverview = async () => {
      try {
        const response = await fetch('/api/overview');
        const data = await response.json();
        setOverview(data);
      } catch (error) {
        console.error('Falha ao buscar visão geral:', error);
      }
    };

    fetchOverview();
    const interval = setInterval(fetchOverview, 5000);
    return () => clearInterval(interval);
  }, []);

  const translateReadiness = (readiness: string) => {
    switch (readiness?.toLowerCase()) {
      case 'ready':
        return 'PRONTO PARA PRODUÇÃO';
      case 'not-ready':
        return 'IMPEDIDO DE IMPLANTAR';
      default:
        return 'AGUARDANDO DADOS';
    }
  };

  const getReadinessColor = (readiness: string) => {
    switch (readiness?.toLowerCase()) {
      case 'ready':
        return 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20 glow-green';
      case 'not-ready':
        return 'text-rose-400 bg-rose-500/10 border-rose-500/20 glow-red';
      default:
        return 'text-slate-400 bg-slate-500/10 border-white/5';
    }
  };

  const translateBuildStatus = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'success':
        return 'SUCESSO';
      case 'failed':
        return 'FALHA NO BUILD';
      default:
        return 'DESCONHECIDO';
    }
  };

  const translateRiskLevel = (level: string) => {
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

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <div className="flex items-center gap-3 mb-6">
        <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
          <GitBranch className="w-5 h-5 text-purple-400" />
        </div>
        <div>
          <h3 className="text-sm font-black text-slate-200 tracking-wider uppercase">
            Git & Deploy
          </h3>
          <p className="text-[10px] text-muted-foreground font-semibold">Esteira de CI/CD e Integridade</p>
        </div>
      </div>
      
      {!overview ? (
        <div className="text-center py-12 text-muted-foreground bg-slate-900/40 rounded-2xl border border-dashed border-white/5">
          Nenhum dado integrado. Execute o script correspondente no terminal.
        </div>
      ) : (
        <div className="space-y-5">
          <div className={`flex items-center gap-4 p-4 rounded-2xl border text-sm font-black tracking-wider ${getReadinessColor(overview.deployReadiness)}`}>
            <Rocket className="w-5 h-5 animate-pulse" />
            <div>
              <div className="text-[10px] opacity-80 uppercase tracking-widest">IMPLANTAÇÃO AUTORIZADA</div>
              <div className="text-xs mt-0.5">{translateReadiness(overview.deployReadiness)}</div>
            </div>
          </div>

          <div className="grid grid-cols-1 gap-3.5">
            <div className="flex items-center justify-between text-xs bg-slate-900/50 border border-white/5 p-3.5 rounded-2xl hover:border-white/10 transition-colors">
              <span className="text-muted-foreground font-semibold flex items-center gap-2">
                <AlertTriangle className="w-4 h-4 text-primary" />
                Pontuação Geral de Risco:
              </span>
              <span className="font-bold text-white bg-slate-950 px-3 py-1 rounded-lg border border-white/5">{overview.riskScore}/100</span>
            </div>

            <div className="flex items-center justify-between text-xs bg-slate-900/50 border border-white/5 p-3.5 rounded-2xl hover:border-white/10 transition-colors">
              <span className="text-muted-foreground font-semibold flex items-center gap-2">
                <Cpu className="w-4 h-4 text-purple-400" />
                Criticidade de Risco:
              </span>
              <span className={`font-black tracking-wide bg-slate-950 px-3 py-1 rounded-lg border border-white/5 ${
                overview.riskLevel === 'critical' || overview.riskLevel === 'high' ? 'text-rose-400' : 'text-emerald-400'
              }`}>{translateRiskLevel(overview.riskLevel)}</span>
            </div>

            <div className="flex items-center justify-between text-xs bg-slate-900/50 border border-white/5 p-3.5 rounded-2xl hover:border-white/10 transition-colors">
              <span className="text-muted-foreground font-semibold flex items-center gap-2">
                <CheckCircle className="w-4 h-4 text-emerald-400" />
                Status Geral do Build:
              </span>
              <span className={`font-black tracking-wide bg-slate-950 px-3 py-1 rounded-lg border border-white/5 ${
                overview.buildStatus === 'success' ? 'text-emerald-400 animate-pulse' : 'text-rose-400'
              }`}>{translateBuildStatus(overview.buildStatus)}</span>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

