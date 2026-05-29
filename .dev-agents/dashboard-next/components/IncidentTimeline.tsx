'use client';

import { useState, useEffect } from 'react';
import { formatTime } from '@/lib/utils';
import { Clock } from 'lucide-react';

export default function IncidentTimeline() {
  const [events, setEvents] = useState<any[]>([]);

  useEffect(() => {
    const fetchEvents = async () => {
      try {
        const response = await fetch('/api/events');
        const data = await response.json();
        setEvents(data.events || []);
      } catch (error) {
        console.error('Falha ao buscar eventos:', error);
      }
    };

    fetchEvents();
    const interval = setInterval(fetchEvents, 5000);
    return () => clearInterval(interval);
  }, []);

  const translateSeverity = (sev: string) => {
    switch (sev?.toLowerCase()) {
      case 'critical':
        return 'CRÍTICO';
      case 'high':
        return 'ALTO';
      case 'medium':
        return 'MÉDIO';
      case 'low':
        return 'BAIXO';
      default:
        return 'INFO';
    }
  };

  const getSeverityColor = (severity: string) => {
    switch (severity?.toLowerCase()) {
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

  const recentEvents = events.slice(-10).reverse();

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <h3 className="text-sm font-black text-slate-200 mb-5 flex items-center gap-2.5 tracking-wider uppercase">
        <Clock className="w-4 h-4 text-purple-400" />
        Log de Ocorrências
      </h3>
      <div className="space-y-2 max-h-64 overflow-y-auto">
        {recentEvents.length === 0 ? (
          <div className="text-center py-8 text-muted-foreground bg-slate-900/20 border border-dashed border-white/5 rounded-2xl">
            Nenhum evento registrado. Execute o script correspondente.
          </div>
        ) : (
          recentEvents.map((event, index) => (
            <div
              key={index}
              className="flex items-start gap-3 p-3.5 rounded-2xl bg-slate-900/40 border border-white/5 hover:border-white/10 hover:bg-slate-900/60 transition-all"
            >
              <div className="text-[10px] font-mono text-slate-400 mt-0.5 bg-slate-950 px-2 py-0.5 rounded border border-white/5">
                {formatTime(event.timestamp)}
              </div>
              <div className="flex-1 min-w-0">
                <div className="flex items-center gap-2 mb-1.5 flex-wrap">
                  <span className={`text-[9px] font-black px-2 py-0.5 rounded uppercase border ${getSeverityColor(event.severity)}`}>
                    {translateSeverity(event.severity)}
                  </span>
                  <span className="text-xs font-black text-white">
                    {event.module || 'Global'}
                  </span>
                </div>
                <div className="text-xs text-slate-300 leading-relaxed break-words">
                  {typeof event.message === 'string' ? event.message : event.message?.message || JSON.stringify(event.message)}
                </div>
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  );
}

