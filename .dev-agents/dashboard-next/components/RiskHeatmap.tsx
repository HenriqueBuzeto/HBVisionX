'use client';

import { useState, useEffect } from 'react';

export default function RiskHeatmap() {
  const [moduleHealth, setModuleHealth] = useState<any>(null);

  useEffect(() => {
    const fetchModuleHealth = async () => {
      try {
        const response = await fetch('/api/overview');
        const data = await response.json();
        setModuleHealth(data);
      } catch (error) {
        console.error('Falha ao buscar saúde dos módulos:', error);
      }
    };

    fetchModuleHealth();
    const interval = setInterval(fetchModuleHealth, 5000);
    return () => clearInterval(interval);
  }, []);

  const modules = [
    { name: 'Fiscal', risk: 'high' },
    { name: 'Financeiro', risk: 'medium' },
    { name: 'PDV', risk: 'low' },
    { name: 'RBAC', risk: 'critical' },
    { name: 'MultiTenant', risk: 'low' },
    { name: 'Migração', risk: 'medium' },
    { name: 'Backend', risk: 'low' },
    { name: 'Frontend', risk: 'low' }
  ];

  const getRiskColor = (risk: string) => {
    switch (risk.toLowerCase()) {
      case 'critical':
        return 'from-rose-500/20 via-rose-600/10 to-transparent border-rose-500/30 text-rose-400 hover:border-rose-500/60 glow-red';
      case 'high':
        return 'from-orange-500/20 via-orange-600/10 to-transparent border-orange-500/30 text-orange-400 hover:border-orange-500/60 glow-orange';
      case 'medium':
        return 'from-amber-500/20 via-amber-600/10 to-transparent border-amber-500/30 text-amber-400 hover:border-amber-500/60 glow-orange';
      case 'low':
        return 'from-emerald-500/20 via-emerald-600/10 to-transparent border-emerald-500/30 text-emerald-400 hover:border-emerald-500/60 glow-green';
      default:
        return 'from-slate-500/10 to-transparent border-white/5 text-slate-400';
    }
  };

  const getRiskBadge = (risk: string) => {
    switch (risk.toLowerCase()) {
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

  const getRiskDotColor = (risk: string) => {
    switch (risk.toLowerCase()) {
      case 'critical':
        return 'bg-rose-500';
      case 'high':
        return 'bg-orange-500';
      case 'medium':
        return 'bg-amber-500';
      case 'low':
        return 'bg-emerald-500';
      default:
        return 'bg-slate-500';
    }
  };

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <div className="flex items-center justify-between mb-5">
        <h3 className="text-sm font-black text-slate-200 flex items-center gap-2.5 tracking-wider uppercase">
          <span className="w-2.5 h-2.5 bg-primary rounded-full animate-ping" />
          Mapa de Calor de Risco
        </h3>
        <span className="text-[10px] bg-white/5 text-slate-400 border border-white/5 px-2.5 py-1 rounded-full font-bold">
          8 Módulos Monitorados
        </span>
      </div>
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
        {modules.map((module) => (
          <div
            key={module.name}
            className={`border rounded-2xl p-4 bg-gradient-to-b ${getRiskColor(module.risk)} transition-all duration-300 hover:scale-[1.04] cursor-pointer`}
          >
            <div className="flex items-center gap-1.5 mb-1">
              <span className={`w-1.5 h-1.5 rounded-full ${getRiskDotColor(module.risk)}`} />
              <div className="text-xs font-black tracking-wide text-white">{module.name}</div>
            </div>
            <div className="text-[10px] font-black opacity-80 uppercase tracking-wider">{getRiskBadge(module.risk)}</div>
          </div>
        ))}
      </div>
    </div>
  );
}

