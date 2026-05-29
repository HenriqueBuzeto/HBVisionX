'use client';

import { useState, useEffect } from 'react';
import { formatTime } from '@/lib/utils';
import { ShieldAlert, AlertTriangle } from 'lucide-react';

export default function IncidentInbox() {
  const [inbox, setInbox] = useState<any>(null);

  useEffect(() => {
    const fetchInbox = async () => {
      try {
        const response = await fetch('/api/incidents');
        const data = await response.json();
        setInbox(data);
      } catch (error) {
        console.error('Falha ao buscar inbox:', error);
      }
    };

    fetchInbox();
    const interval = setInterval(fetchInbox, 5000);
    return () => clearInterval(interval);
  }, []);

  const translatePriority = (priority: string) => {
    switch (priority?.toLowerCase()) {
      case 'critical':
        return 'CRÍTICO';
      case 'high':
        return 'ALTO';
      case 'medium':
        return 'MÉDIO';
      case 'low':
        return 'BAIXO';
      default:
        return 'INFORMAÇÃO';
    }
  };

  const getPriorityColor = (priority: string) => {
    switch (priority?.toLowerCase()) {
      case 'critical':
        return 'text-rose-400 bg-rose-500/10 border-rose-500/20 glow-red';
      case 'high':
        return 'text-orange-400 bg-orange-500/10 border-orange-500/20 glow-orange';
      case 'medium':
        return 'text-amber-400 bg-amber-500/10 border-amber-500/20';
      case 'low':
        return 'text-sky-400 bg-sky-500/10 border-sky-500/20';
      default:
        return 'text-slate-400 bg-slate-500/10 border-white/5';
    }
  };

  const incidents = inbox?.incidents || [];

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <div className="flex items-center justify-between mb-5 flex-wrap gap-2">
        <h3 className="text-sm font-black text-slate-200 flex items-center gap-2.5 tracking-wider uppercase">
          <ShieldAlert className="w-4 h-4 text-purple-400" />
          Caixa de Incidentes
        </h3>
        <div className="flex items-center gap-3 text-[10px] font-bold">
          <span className="text-muted-foreground">Total: {inbox?.summary?.total || 0}</span>
          <span className="text-rose-400">Críticos: {inbox?.summary?.criticalPriority || 0}</span>
        </div>
      </div>
      <div className="space-y-2 max-h-64 overflow-y-auto">
        {incidents.length === 0 ? (
          <div className="text-center py-8 text-muted-foreground bg-slate-900/20 border border-dashed border-white/5 rounded-2xl">
            Nenhum incidente ativo. Execute o script <code className="bg-slate-950 px-2 py-0.5 rounded text-xs font-mono text-purple-400">npm run inbox</code>.
          </div>
        ) : (
          incidents.slice(0, 5).map((incident: any, index: number) => (
            <div
              key={index}
              className={`flex items-center justify-between gap-3 p-3.5 rounded-2xl border ${getPriorityColor(incident.priorityLevel)} transition-all hover:opacity-90`}
            >
              <div className="flex-1 min-w-0">
                <div className="flex items-center gap-2 mb-1.5 flex-wrap">
                  <span className="text-[9px] font-black tracking-wide uppercase px-2 py-0.5 rounded bg-slate-950 border border-white/5">
                    {translatePriority(incident.priorityLevel)}
                  </span>
                  <span className="text-xs font-black text-white">{incident.module}</span>
                </div>
                <div className="text-xs text-slate-300 leading-normal break-words">
                  {typeof incident.message === 'string' ? incident.message : incident.message?.message || JSON.stringify(incident.message)}
                </div>
              </div>
              <div className="text-[10px] text-slate-400 font-mono font-bold bg-slate-950/40 px-2 py-1 rounded-lg border border-white/5 self-start">
                {formatTime(incident.lastOccurrence)}
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  );
}

