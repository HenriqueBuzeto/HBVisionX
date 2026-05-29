'use client';

import { useState, useEffect } from 'react';
import { Activity, Shield, AlertTriangle, Bug, Hammer, Rocket } from 'lucide-react';

export default function KPICards() {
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

  const translateSystemHealth = (val: string) => {
    if (val === 'online') return 'ATIVO';
    if (val === 'partial') return 'PARCIAL';
    return 'CRÍTICO';
  };

  const translateQualityGate = (val: string) => {
    if (val === 'ready') return 'APROVADO';
    return 'BLOQUEADO';
  };

  const translateBuild = (val: string) => {
    if (val === 'success') return 'SUCESSO';
    if (val === 'failed') return 'FALHA';
    return 'DESCONHECIDO';
  };

  const translateDeploy = (val: string) => {
    if (val === 'ready') return 'PRONTO';
    return 'BLOQUEADO';
  };

  const cards = [
    {
      icon: Activity,
      label: 'Saúde do Sistema',
      value: translateSystemHealth(overview?.systemHealth) || 'DESCONHECIDO',
      description: 'Integridade dos microsserviços',
      color: overview?.systemHealth === 'online' ? 'text-emerald-400' : 
             overview?.systemHealth === 'partial' ? 'text-amber-400' : 'text-rose-400',
      bgColor: overview?.systemHealth === 'online' ? 'from-emerald-500/10 to-transparent border-emerald-500/20 shadow-emerald-950/20' : 
               overview?.systemHealth === 'partial' ? 'from-amber-500/10 to-transparent border-amber-500/20 shadow-amber-950/20' : 'from-rose-500/10 to-transparent border-rose-500/20 shadow-rose-950/20'
    },
    {
      icon: Shield,
      label: 'Score de Risco',
      value: `${overview?.riskScore || 0}/100`,
      description: `Nível: ${overview?.riskLevel === 'critical' ? 'Crítico' : overview?.riskLevel === 'high' ? 'Alto' : overview?.riskLevel === 'medium' ? 'Médio' : 'Baixo'}`,
      color: overview?.riskLevel === 'critical' ? 'text-rose-400' : 
             overview?.riskLevel === 'high' ? 'text-orange-400' : 
             overview?.riskLevel === 'medium' ? 'text-amber-400' : 'text-emerald-400',
      bgColor: overview?.riskLevel === 'critical' ? 'from-rose-500/10 to-transparent border-rose-500/20 shadow-rose-950/20' : 
               overview?.riskLevel === 'high' ? 'from-orange-500/10 to-transparent border-orange-500/20 shadow-orange-950/20' : 
               overview?.riskLevel === 'medium' ? 'from-amber-500/10 to-transparent border-amber-500/20 shadow-amber-950/20' : 'from-emerald-500/10 to-transparent border-emerald-500/20 shadow-emerald-950/20'
    },
    {
      icon: Rocket,
      label: 'Quality Gate',
      value: translateQualityGate(overview?.qualityGate) || 'DESCONHECIDO',
      description: `${overview?.qualityGateBlockers || 0} impedimento(s)`,
      color: overview?.qualityGate === 'ready' ? 'text-emerald-400' : 'text-rose-400',
      bgColor: overview?.qualityGate === 'ready' ? 'from-emerald-500/10 to-transparent border-emerald-500/20 shadow-emerald-950/20' : 'from-rose-500/10 to-transparent border-rose-500/20 shadow-rose-950/20'
    },
    {
      icon: Bug,
      label: 'Incidentes Ativos',
      value: overview?.qualityGateBlockers?.toString() || '0',
      description: 'Problemas críticos em aberto',
      color: overview?.qualityGateBlockers > 0 ? 'text-orange-400' : 'text-slate-400',
      bgColor: overview?.qualityGateBlockers > 0 ? 'from-orange-500/10 to-transparent border-orange-500/20 shadow-orange-950/20' : 'from-slate-500/5 to-transparent border-white/5 shadow-black/20'
    },
    {
      icon: Hammer,
      label: 'Status do Build',
      value: translateBuild(overview?.buildStatus) || 'DESCONHECIDO',
      description: 'Resultado da última compilação',
      color: overview?.buildStatus === 'success' ? 'text-emerald-400' : 
             overview?.buildStatus === 'failed' ? 'text-rose-400' : 'text-slate-400',
      bgColor: overview?.buildStatus === 'success' ? 'from-emerald-500/10 to-transparent border-emerald-500/20 shadow-emerald-950/20' : 
               overview?.buildStatus === 'failed' ? 'from-rose-500/10 to-transparent border-rose-500/20 shadow-rose-950/20' : 'from-slate-500/5 to-transparent border-white/5 shadow-black/20'
    },
    {
      icon: AlertTriangle,
      label: 'Pronto para Deploy',
      value: translateDeploy(overview?.deployReadiness) || 'DESCONHECIDO',
      description: 'Prontidão de deploy automático',
      color: overview?.deployReadiness === 'ready' ? 'text-emerald-400' : 'text-rose-400',
      bgColor: overview?.deployReadiness === 'ready' ? 'from-emerald-500/10 to-transparent border-emerald-500/20 shadow-emerald-950/20' : 'from-rose-500/10 to-transparent border-rose-500/20 shadow-rose-950/20'
    }
  ];

  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-4">
      {cards.map((card, index) => {
        const Icon = card.icon;
        return (
          <div
            key={index}
            className={`bg-gradient-to-br ${card.bgColor} backdrop-blur-md border rounded-2xl p-5 hover:scale-[1.03] transition-all duration-300 hover:shadow-2xl hover:shadow-primary/5 cursor-pointer relative overflow-hidden group`}
          >
            {/* Ambient Background Light Glow */}
            <div className="absolute -right-6 -bottom-6 w-20 h-20 bg-primary/10 rounded-full blur-2xl group-hover:bg-primary/20 transition-all duration-500" />
            
            <div className="flex items-center justify-between mb-4">
              <div className="p-2.5 bg-slate-900/60 rounded-xl border border-white/5 group-hover:border-white/10 transition-colors">
                <Icon className={`w-5 h-5 ${card.color}`} />
              </div>
              <span className="text-[10px] text-muted-foreground font-black tracking-wider uppercase">{card.label}</span>
            </div>
            
            <div className={`text-2xl font-black ${card.color} tracking-tight mb-1`}>
              {card.value}
            </div>
            
            <div className="text-[11px] text-muted-foreground font-semibold">
              {card.description}
            </div>
          </div>
        );
      })}
    </div>
  );
}
