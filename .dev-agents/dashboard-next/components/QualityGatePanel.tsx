'use client';

import { useState, useEffect } from 'react';
import { Shield, AlertTriangle, CheckCircle, XCircle } from 'lucide-react';

export default function QualityGatePanel() {
  const [qualityGate, setQualityGate] = useState<any>(null);

  useEffect(() => {
    const fetchQualityGate = async () => {
      try {
        const response = await fetch('/api/quality-gate');
        const data = await response.json();
        setQualityGate(data);
      } catch (error) {
        console.error('Falha ao buscar quality gate:', error);
      }
    };

    fetchQualityGate();
    const interval = setInterval(fetchQualityGate, 5000);
    return () => clearInterval(interval);
  }, []);

  const translateStatus = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'passed':
      case 'ready':
        return 'CONFORME';
      case 'warning':
        return 'ATENÇÃO';
      case 'blocked':
      case 'failed':
        return 'REPROVADO / BLOQUEADO';
      default:
        return 'DESCONHECIDO';
    }
  };

  const getStatusColor = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'passed':
      case 'ready':
        return 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20 glow-green';
      case 'warning':
        return 'text-amber-400 bg-amber-500/10 border-amber-500/20 glow-orange';
      case 'blocked':
      case 'failed':
        return 'text-rose-400 bg-rose-500/10 border-rose-500/20 glow-red';
      default:
        return 'text-slate-400 bg-slate-500/10 border-white/5';
    }
  };

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <div className="flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
            <Shield className="w-5 h-5 text-purple-400" />
          </div>
          <div>
            <h3 className="text-sm font-black text-slate-200 tracking-wider uppercase">
              Quality Gate
            </h3>
            <p className="text-[10px] text-muted-foreground font-semibold">Critérios de aceitação para deploy</p>
          </div>
        </div>
      </div>
      
      {!qualityGate ? (
        <div className="text-center py-12 text-muted-foreground bg-slate-900/40 rounded-2xl border border-dashed border-white/5">
          Sem informações. Execute o comando <code className="bg-slate-950 px-2.5 py-1 rounded text-xs font-mono text-purple-400 border border-white/5">npm run gate</code>.
        </div>
      ) : (
        <div className="space-y-5">
          <div className={`flex items-center gap-3.5 p-4 rounded-2xl border text-sm font-black tracking-wider ${getStatusColor(qualityGate.status)}`}>
            {qualityGate.passed ? (
              <CheckCircle className="w-5 h-5" />
            ) : (
              <XCircle className="w-5 h-5" />
            )}
            <span className="uppercase">{translateStatus(qualityGate.status)}</span>
          </div>

          {qualityGate.blockers && qualityGate.blockers.length > 0 && (
            <div className="space-y-3 pt-3 border-t border-white/5">
              <div className="flex items-center gap-2 text-xs font-black text-rose-400 uppercase tracking-wider">
                <XCircle className="w-4 h-4" />
                <span>Bloqueadores Ativos ({qualityGate.blockers.length})</span>
              </div>
              <div className="space-y-2">
                {qualityGate.blockers.slice(0, 3).map((blocker: any, index: number) => (
                  <div key={index} className="text-xs font-semibold text-rose-300 bg-rose-950/15 border border-rose-500/10 p-3 rounded-2xl leading-relaxed">
                    {typeof blocker === 'string' ? blocker : blocker.check || blocker.message || JSON.stringify(blocker)}
                  </div>
                ))}
              </div>
            </div>
          )}

          {qualityGate.warnings && qualityGate.warnings.length > 0 && (
            <div className="space-y-3 pt-3 border-t border-white/5">
              <div className="flex items-center gap-2 text-xs font-black text-amber-400 uppercase tracking-wider">
                <AlertTriangle className="w-4 h-4" />
                <span>Alertas & Avisos ({qualityGate.warnings.length})</span>
              </div>
              <div className="space-y-2">
                {qualityGate.warnings.slice(0, 3).map((warning: any, index: number) => (
                  <div key={index} className="text-xs font-semibold text-amber-300 bg-amber-950/15 border border-amber-500/10 p-3 rounded-2xl leading-relaxed">
                    {typeof warning === 'string' ? warning : warning.check || warning.message || JSON.stringify(warning)}
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

