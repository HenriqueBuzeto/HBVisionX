'use client';

import { useState, useEffect } from 'react';
import { Clock, AlertTriangle, CheckCircle, Activity, Filter, X } from 'lucide-react';

interface TimelineEvent {
  id: string;
  timestamp: string;
  severity: 'critical' | 'high' | 'medium' | 'low' | 'info';
  module: string;
  source: string;
  message: string;
  metadata?: Record<string, any>;
}

export default function VisualEngineeringTimeline() {
  const [events, setEvents] = useState<TimelineEvent[]>([]);
  const [filterModule, setFilterModule] = useState<string>('all');
  const [filterSeverity, setFilterSeverity] = useState<string>('all');
  const [isLoading, setIsLoading] = useState(true);

  const fetchEvents = async () => {
    try {
      const sseUrl = typeof window !== 'undefined'
        ? `${window.location.protocol}//${window.location.hostname}:3011/api/timeline?limit=50`
        : 'http://localhost:3011/api/timeline?limit=50';
      const response = await fetch(sseUrl);
      const data = await response.json();
      setEvents(data.timeline || data.events || []);
    } catch (error) {
      console.error('Erro ao buscar timeline:', error);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchEvents();
    const interval = setInterval(fetchEvents, 5000);
    return () => clearInterval(interval);
  }, []);

  const groupedEvents = events.reduce((groups, event) => {
    const date = new Date(event.timestamp);
    const hour = date.getHours();
    const key = `${date.toLocaleDateString('pt-BR')} ${hour}:00`;
    
    if (!groups[key]) {
      groups[key] = [];
    }
    groups[key].push(event);
    return groups;
  }, {} as Record<string, TimelineEvent[]>);

  const modules = Array.from(new Set(events.map(e => e.module)));

  const filteredEvents = events.filter(event => {
    if (filterModule !== 'all' && event.module !== filterModule) return false;
    if (filterSeverity !== 'all' && event.severity !== filterSeverity) return false;
    return true;
  });

  const filteredGroupedEvents = Object.entries(groupedEvents).reduce((groups, [key, events]) => {
    const filtered = events.filter(event => {
      if (filterModule !== 'all' && event.module !== filterModule) return false;
      if (filterSeverity !== 'all' && event.severity !== filterSeverity) return false;
      return true;
    });
    if (filtered.length > 0) {
      groups[key] = filtered;
    }
    return groups;
  }, {} as Record<string, TimelineEvent[]>);

  const getSeverityColor = (severity: string) => {
    switch (severity.toLowerCase()) {
      case 'critical':
        return 'bg-rose-500 border-rose-500 glow-red';
      case 'high':
        return 'bg-orange-500 border-orange-500 glow-orange';
      case 'medium':
        return 'bg-amber-500 border-amber-500 glow-orange';
      case 'low':
        return 'bg-sky-500 border-sky-500';
      default:
        return 'bg-emerald-500 border-emerald-500 glow-green';
    }
  };

  const getSeverityIcon = (severity: string) => {
    switch (severity.toLowerCase()) {
      case 'critical':
        return <AlertTriangle className="w-4 h-4 text-rose-400" />;
      case 'high':
        return <AlertTriangle className="w-4 h-4 text-orange-400" />;
      case 'medium':
        return <Activity className="w-4 h-4 text-amber-400" />;
      case 'low':
        return <Clock className="w-4 h-4 text-sky-400" />;
      default:
        return <CheckCircle className="w-4 h-4 text-emerald-400" />;
    }
  };

  const formatTimestamp = (timestamp: string) => {
    const date = new Date(timestamp);
    return date.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  };

  const isRegression = (event: TimelineEvent) => {
    return event.message.toLowerCase().includes('regression') || 
           event.message.toLowerCase().includes('regressão') ||
           event.metadata?.type === 'regression';
  };

  const isDeployBlock = (event: TimelineEvent) => {
    return event.message.toLowerCase().includes('block') ||
           event.message.toLowerCase().includes('blocked') ||
           event.message.toLowerCase().includes('bloqueado') ||
           event.metadata?.blocker === true;
  };

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl overflow-hidden shadow-xl shadow-black/40">
      {/* Header */}
      <div className="flex items-center justify-between p-5 border-b border-white/5 flex-wrap gap-4">
        <div className="flex items-center gap-3">
          <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
            <Clock className="w-5 h-5 text-purple-400" />
          </div>
          <div>
            <h3 className="text-sm font-black text-slate-200 tracking-wider uppercase">Linha do Tempo Visual</h3>
            <p className="text-[10px] text-muted-foreground font-semibold">Eventos agregados de engenharia</p>
          </div>
          <span className="text-[10px] text-slate-400 bg-white/5 px-2.5 py-1 rounded-full font-bold">
            {filteredEvents.length} eventos filtrados
          </span>
        </div>
        <div className="flex items-center gap-2">
          <select
            value={filterModule}
            onChange={(e) => setFilterModule(e.target.value)}
            className="bg-slate-900 border border-white/5 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:ring-1 focus:ring-primary font-semibold"
          >
            <option value="all">Todos Módulos</option>
            {modules.map(mod => (
              <option key={mod} value={mod}>{mod}</option>
            ))}
          </select>
          <select
            value={filterSeverity}
            onChange={(e) => setFilterSeverity(e.target.value)}
            className="bg-slate-900 border border-white/5 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:ring-1 focus:ring-primary font-semibold"
          >
            <option value="all">Todas Criticidades</option>
            <option value="critical">Crítico</option>
            <option value="high">Alto</option>
            <option value="medium">Médio</option>
            <option value="low">Baixo</option>
            <option value="info">Info</option>
          </select>
          {(filterModule !== 'all' || filterSeverity !== 'all') && (
            <button
              onClick={() => { setFilterModule('all'); setFilterSeverity('all'); }}
              className="p-2 bg-slate-900 border border-white/5 hover:border-white/10 hover:text-white rounded-xl text-slate-400 transition-colors"
              title="Limpar filtros"
            >
              <X className="w-4 h-4" />
            </button>
          )}
        </div>
      </div>

      {/* Timeline */}
      <div className="p-5 max-h-[480px] overflow-y-auto">
        {isLoading ? (
          <div className="text-center py-12 text-slate-400">
            <Clock className="w-10 h-10 mx-auto mb-2.5 animate-spin text-primary" />
            <p className="font-bold text-slate-300">Carregando linha do tempo...</p>
          </div>
        ) : Object.keys(filteredGroupedEvents).length === 0 ? (
          <div className="text-center py-12 text-slate-400 bg-slate-900/20 border border-dashed border-white/5 rounded-2xl">
            <Clock className="w-10 h-10 mx-auto mb-2.5 opacity-40 text-primary animate-pulse" />
            <p className="font-bold text-slate-300">Nenhum evento registrado</p>
          </div>
        ) : (
          <div className="space-y-6">
            {Object.entries(filteredGroupedEvents).map(([hour, hourEvents]) => (
              <div key={hour} className="relative">
                {/* Hour marker */}
                <div className="flex items-center gap-3 mb-3">
                  <div className="w-2.5 h-2.5 bg-primary rounded-full flex-shrink-0 animate-pulse shadow-md shadow-primary/45" />
                  <span className="text-xs font-bold text-slate-300">{hour}</span>
                  <span className="text-[10px] text-slate-500 font-bold">({hourEvents.length} eventos)</span>
                </div>

                {/* Events */}
                <div className="ml-5 space-y-2 border-l border-white/5 pl-4">
                  {hourEvents.map((event) => (
                    <div
                      key={event.id}
                      className={`relative p-3.5 rounded-2xl border transition-all duration-300 hover:scale-[1.01] ${
                        isRegression(event) 
                          ? 'bg-purple-950/15 border-purple-500/30 hover:border-purple-500/50' 
                          : isDeployBlock(event)
                          ? 'bg-rose-950/15 border-rose-500/30 hover:border-rose-500/50'
                          : 'bg-slate-900/50 border-white/5 hover:border-white/10'
                      }`}
                    >
                      {/* Timeline connector dot */}
                      <div className={`absolute -left-[21px] top-1/2 -translate-y-1/2 w-2 h-2 rounded-full border ${getSeverityColor(event.severity)}`} />
                      
                      <div className="flex items-start gap-3">
                        <div className="mt-0.5">{getSeverityIcon(event.severity)}</div>
                        <div className="flex-1 min-w-0 font-sans">
                          <div className="flex items-center gap-2 mb-1 flex-wrap">
                            <span className="text-[10px] font-black text-slate-300 bg-slate-900 border border-white/5 px-2 py-0.5 rounded uppercase tracking-wide">
                              {event.module}
                            </span>
                            <span className="text-slate-600">•</span>
                            <span className="text-[10px] text-slate-400 font-bold">
                              {formatTimestamp(event.timestamp)}
                            </span>
                            {isRegression(event) && (
                              <span className="text-[9px] bg-purple-500/10 text-purple-400 px-2 py-0.5 rounded-full font-black border border-purple-500/25 tracking-wide">
                                REGRESSÃO DETECTADA
                              </span>
                            )}
                            {isDeployBlock(event) && (
                              <span className="text-[9px] bg-rose-500/10 text-rose-400 px-2 py-0.5 rounded-full font-black border border-rose-500/25 tracking-wide">
                                IMPEDIMENTO DE DEPLOY
                              </span>
                            )}
                          </div>
                          <p className="text-xs text-slate-200 leading-relaxed break-words font-sans">
                            {event.message}
                          </p>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Footer */}
      <div className="px-5 py-3 border-t border-white/5 bg-slate-900/20 flex items-center justify-between text-[10px] text-muted-foreground font-semibold">
        <div className="flex items-center gap-4">
          <span className="flex items-center gap-1.5">
            <div className="w-1.5 h-1.5 rounded-full bg-rose-500" />
            Crítico
          </span>
          <span className="flex items-center gap-1.5">
            <div className="w-1.5 h-1.5 rounded-full bg-orange-500" />
            Alto
          </span>
          <span className="flex items-center gap-1.5">
            <div className="w-1.5 h-1.5 rounded-full bg-amber-500" />
            Médio
          </span>
          <span className="flex items-center gap-1.5">
            <div className="w-1.5 h-1.5 rounded-full bg-emerald-500" />
            Saudável
          </span>
        </div>
        <span>ATUALIZADO AUTOMATICAMENTE</span>
      </div>
    </div>
  );
}

