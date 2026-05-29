'use client';

import { useState, useEffect } from 'react';
import { formatTime } from '@/lib/utils';
import { Terminal } from 'lucide-react';

export default function OperationalStream() {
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

  const recentEvents = events.slice(-15).reverse();

  const getSeverityBorder = (severity: string) => {
    switch (severity?.toLowerCase()) {
      case 'critical':
        return 'border-l-2 border-rose-500 bg-rose-950/10';
      case 'high':
        return 'border-l-2 border-orange-500 bg-orange-950/10';
      case 'medium':
        return 'border-l-2 border-amber-500 bg-amber-950/10';
      default:
        return 'border-l-2 border-sky-500 bg-sky-950/10';
    }
  };

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <h3 className="text-sm font-black text-slate-200 mb-5 flex items-center gap-2.5 tracking-wider uppercase">
        <Terminal className="w-4 h-4 text-purple-400" />
        Fluxo Operacional Consolidado
      </h3>
      <div className="space-y-2 max-h-96 overflow-y-auto font-mono text-xs">
        {recentEvents.length === 0 ? (
          <div className="text-center py-8 text-muted-foreground bg-slate-900/20 border border-dashed border-white/5 rounded-2xl">
            Nenhum evento no fluxo. Execute o script correspondente no terminal.
          </div>
        ) : (
          recentEvents.map((event, index) => (
            <div
              key={index}
              className={`flex items-start gap-3 p-3.5 rounded-2xl border border-white/5 ${getSeverityBorder(event.severity)} hover:border-white/10 hover:bg-slate-900/40 transition-all`}
            >
              <div className="text-[10px] font-mono text-slate-400 mt-0.5 bg-slate-950 px-2 py-0.5 rounded border border-white/5">
                {formatTime(event.timestamp)}
              </div>
              <div className="flex-1 min-w-0">
                <div className="text-xs text-slate-300 leading-relaxed font-sans">
                  <span className="font-bold text-white mr-1.5 uppercase bg-slate-900 border border-white/5 px-1.5 py-0.5 rounded text-[10px] tracking-wide">
                    {event.module || 'Global'}
                  </span>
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

