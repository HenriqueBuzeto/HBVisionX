'use client';

import { useEffect, useState, useRef } from 'react';
import { Activity, AlertTriangle, CheckCircle, Info, X, BellOff, Bell, ShieldCheck } from 'lucide-react';

interface LiveEvent {
  id: string;
  timestamp: string;
  severity: 'critical' | 'high' | 'medium' | 'low' | 'info';
  module: string;
  source: string;
  message: string;
  metadata?: Record<string, any>;
}


export default function LiveOperationalStream() {
  const [events, setEvents] = useState<LiveEvent[]>([]);
  const [isConnected, setIsConnected] = useState(false);
  const [filter, setFilter] = useState<'all' | 'critical' | 'high'>('all');
  const [calmMode, setCalmMode] = useState(false);
  const [noiseSuppression, setNoiseSuppression] = useState(true);
  const eventSourceRef = useRef<EventSource | null>(null);
  const maxEvents = 50;

  const shouldShowEvent = (event: LiveEvent, calm: boolean): boolean => {
    if (calm && event.severity !== 'critical') {
      return false;
    }

    const spamPatterns = [/connection.*timeout/i, /retry.*attempt/i, /ping.*pong/i, /heartbeat/i];
    const irrelevantPatterns = [/debug.*info/i, /verbose.*log/i, /trace.*event/i];
    const criticalPatterns = [/tenant.*leakage/i, /fiscal.*risk/i, /rbac.*violation/i, /deploy.*block/i];

    if (event.severity === 'critical') return true;
    for (const pattern of criticalPatterns) {
      if (pattern.test(event.message)) return true;
    }

    if (noiseSuppression) {
      for (const pattern of spamPatterns) {
        if (pattern.test(event.message)) return false;
      }
      for (const pattern of irrelevantPatterns) {
        if (pattern.test(event.message)) return false;
      }
    }

    return true;
  };

  useEffect(() => {
    const sseUrl = typeof window !== 'undefined'
      ? `${window.location.protocol}//${window.location.hostname}:3011/api/events/stream`
      : 'http://localhost:3011/api/events/stream';
    const eventSource = new EventSource(sseUrl);
    eventSourceRef.current = eventSource;

    eventSource.onopen = () => {
      setIsConnected(true);
    };

    eventSource.onmessage = (event) => {
      try {
        const newEvent = JSON.parse(event.data) as LiveEvent;
        
        if (noiseSuppression) {
          const shouldShow = shouldShowEvent(newEvent, calmMode);
          if (!shouldShow) return;
        }
        
        if (calmMode && newEvent.severity !== 'critical') {
          return;
        }
        
        setEvents((prevEvents) => {
          const updated = [newEvent, ...prevEvents];
          return updated.slice(0, maxEvents);
        });
      } catch (error) {
        console.error('Erro ao parsear evento:', error);
      }
    };

    eventSource.onerror = () => {
      setIsConnected(false);
    };

    return () => {
      eventSource.close();
    };
  }, [calmMode, noiseSuppression]);

  const getSeverityIcon = (severity: string) => {
    switch (severity.toLowerCase()) {
      case 'critical':
        return <AlertTriangle className="w-4 h-4 text-rose-400" />;
      case 'high':
        return <AlertTriangle className="w-4 h-4 text-orange-400" />;
      case 'medium':
        return <Activity className="w-4 h-4 text-amber-400" />;
      case 'low':
        return <Info className="w-4 h-4 text-sky-400" />;
      default:
        return <CheckCircle className="w-4 h-4 text-emerald-400" />;
    }
  };

  const getSeverityColor = (severity: string) => {
    switch (severity.toLowerCase()) {
      case 'critical':
        return 'border-l-2 border-l-rose-500 bg-rose-950/10 hover:bg-rose-950/20';
      case 'high':
        return 'border-l-2 border-l-orange-500 bg-orange-950/10 hover:bg-orange-950/20';
      case 'medium':
        return 'border-l-2 border-l-amber-500 bg-amber-950/10 hover:bg-amber-950/20';
      case 'low':
        return 'border-l-2 border-l-sky-500 bg-sky-950/10 hover:bg-sky-950/20';
      default:
        return 'border-l-2 border-l-emerald-500 bg-emerald-950/10 hover:bg-emerald-950/20';
    }
  };

  const formatTimestamp = (timestamp: string) => {
    const date = new Date(timestamp);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffSecs = Math.floor(diffMs / 1000);
    const diffMins = Math.floor(diffSecs / 60);
    const diffHours = Math.floor(diffMins / 60);

    if (diffSecs < 60) return 'agora mesmo';
    if (diffMins < 60) return `${diffMins}m atrás`;
    if (diffHours < 24) return `${diffHours}h atrás`;
    return date.toLocaleTimeString('pt-BR');
  };

  const filteredEvents = events.filter((event) => {
    if (filter === 'all') return true;
    if (filter === 'critical') return event.severity === 'critical';
    if (filter === 'high') return event.severity === 'critical' || event.severity === 'high';
    return true;
  });

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl overflow-hidden shadow-xl shadow-black/40">
      {/* Header */}
      <div className="flex items-center justify-between p-5 border-b border-white/5 flex-wrap gap-3">
        <div className="flex items-center gap-3">
          <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
            <Activity className="w-5 h-5 text-purple-400" />
          </div>
          <div>
            <h3 className="text-sm font-black text-slate-200 tracking-wider uppercase flex items-center gap-2">
              Stream de Eventos Operacionais
            </h3>
            <p className="text-[10px] text-muted-foreground font-semibold">Monitoramento em tempo real (SSE)</p>
          </div>
          <div className={`flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[10px] font-black border tracking-wider uppercase ${
            isConnected ? 'bg-emerald-500/10 text-emerald-400 border-emerald-500/20 glow-green' : 'bg-rose-500/10 text-rose-400 border-rose-500/20 glow-red'
          }`}>
            <div className={`w-1.5 h-1.5 rounded-full ${isConnected ? 'bg-emerald-400 animate-pulse' : 'bg-rose-400'}`} />
            {isConnected ? 'ONLINE' : 'DESCONECTADO'}
          </div>
        </div>
        
        <div className="flex items-center gap-2">
          <select
            value={filter}
            onChange={(e) => setFilter(e.target.value as 'all' | 'critical' | 'high')}
            className="bg-slate-900 border border-white/5 rounded-xl px-3 py-1.5 text-xs text-white focus:outline-none focus:ring-1 focus:ring-primary font-semibold"
          >
            <option value="all">Todos Níveis</option>
            <option value="critical">Apenas Críticos</option>
            <option value="high">Críticos e Altos</option>
          </select>
          <button
            onClick={() => setCalmMode(!calmMode)}
            className={`p-2 rounded-xl border transition-all ${
              calmMode ? 'bg-purple-500/20 text-purple-400 border-purple-500/35 glow-purple' : 'bg-slate-900 border-white/5 hover:border-white/10 text-slate-400'
            }`}
            title={calmMode ? 'Desativar Modo Silencioso' : 'Ativar Modo Silencioso (Apenas Críticos)'}
          >
            {calmMode ? <BellOff className="w-4 h-4" /> : <Bell className="w-4 h-4" />}
          </button>
          <button
            onClick={() => setNoiseSuppression(!noiseSuppression)}
            className={`p-2 rounded-xl border transition-all ${
              noiseSuppression ? 'bg-sky-500/20 text-sky-400 border-sky-500/35' : 'bg-slate-900 border-white/5 hover:border-white/10 text-slate-400'
            }`}
            title={noiseSuppression ? 'Desativar Supressão de Ruído' : 'Ativar Supressão de Ruído'}
          >
            <ShieldCheck className="w-4 h-4" />
          </button>
          <button
            onClick={() => setEvents([])}
            className="p-2 bg-slate-900 border border-white/5 hover:border-white/10 hover:text-white rounded-xl text-slate-400 transition-colors"
            title="Limpar Histórico"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
      </div>

      {/* Event List */}
      <div className="p-5 space-y-2 max-h-[380px] overflow-y-auto font-mono text-xs">
        {filteredEvents.length === 0 ? (
          <div className="text-center py-12 text-slate-400 bg-slate-900/20 border border-dashed border-white/5 rounded-2xl">
            <Activity className="w-10 h-10 mx-auto mb-2.5 opacity-40 text-primary animate-pulse" />
            <p className="font-bold text-slate-300">Nenhum evento registrado no momento</p>
            <p className="text-[10px] mt-1 text-slate-500">Aguardando emissão de logs pelo barramento de agentes...</p>
          </div>
        ) : (
          filteredEvents.map((event) => (
            <div
              key={event.id}
              className={`${getSeverityColor(event.severity)} rounded-xl p-3.5 transition-all border border-white/5 hover:border-white/10`}
            >
              <div className="flex items-start gap-3">
                <div className="mt-0.5">{getSeverityIcon(event.severity)}</div>
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2 mb-1 flex-wrap">
                    <span className="text-[10px] font-black text-slate-300 bg-slate-900 border border-white/5 px-2 py-0.5 rounded uppercase tracking-wide">
                      {event.module}
                    </span>
                    <span className="text-slate-600">•</span>
                    <span className="text-[10px] text-slate-400 font-bold">
                      {formatTimestamp(event.timestamp)}
                    </span>
                  </div>
                  <p className="text-xs text-slate-200 leading-relaxed break-words font-sans">
                    {event.message}
                  </p>
                  {event.metadata && Object.keys(event.metadata).length > 0 && (
                    <div className="mt-2 text-[10px]">
                      <details className="group">
                        <summary className="cursor-pointer text-slate-500 hover:text-slate-300 font-bold select-none list-none flex items-center gap-1">
                          <span className="transition-transform group-open:rotate-90">▶</span>
                          METADADOS DO LOG
                        </summary>
                        <pre className="mt-1.5 p-3 bg-slate-950/70 border border-white/5 rounded-xl text-[10px] overflow-x-auto text-slate-400 leading-relaxed font-mono">
                          {JSON.stringify(event.metadata, null, 2)}
                        </pre>
                      </details>
                    </div>
                  )}
                </div>
              </div>
            </div>
          ))
        )}
      </div>

      {/* Footer */}
      <div className="px-5 py-3 border-t border-white/5 bg-slate-900/20 flex items-center justify-between text-[10px] text-muted-foreground font-semibold">
        <div className="flex items-center gap-4">
          <span>{filteredEvents.length} eventos carregados</span>
          {calmMode && <span className="text-purple-400">MODO SILENCIOSO ATIVO</span>}
          {noiseSuppression && <span className="text-sky-400">SUPRESSÃO DE RUÍDO</span>}
        </div>
        <span>ATUALIZAÇÕES AUTOMÁTICAS</span>
      </div>
    </div>
  );
}
