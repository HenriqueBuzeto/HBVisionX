'use client';

import { useState, useEffect } from 'react';
import { Brain, AlertCircle, CheckCircle, Target, Sparkles, ChevronRight } from 'lucide-react';

export default function AICTOSummary() {
  const [reports, setReports] = useState<any>(null);

  useEffect(() => {
    const fetchReports = async () => {
      try {
        const response = await fetch('/api/reports');
        const data = await response.json();
        setReports(data);
      } catch (error) {
        console.error('Falha ao buscar relatórios:', error);
      }
    };

    fetchReports();
    const interval = setInterval(fetchReports, 5000);
    return () => clearInterval(interval);
  }, []);

  const ctoSummary = reports?.ctoSummary;

  return (
    <div className="bg-gradient-to-br from-slate-900/80 to-slate-950/40 backdrop-blur-xl border border-white/5 rounded-3xl p-6 hover:border-primary/20 transition-all duration-300 shadow-xl shadow-black/40">
      <div className="flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <div className="p-2.5 bg-gradient-to-br from-primary/30 to-purple-600/10 rounded-2xl border border-primary/20 shadow-lg shadow-primary/10">
            <Brain className="w-5 h-5 text-purple-400" />
          </div>
          <div>
            <h3 className="text-sm font-black text-slate-200 tracking-wider uppercase flex items-center gap-2">
              Resumo do CTO de IA
            </h3>
            <p className="text-[10px] text-muted-foreground font-semibold">Análise autônoma do repositório</p>
          </div>
        </div>
        <div className="flex items-center gap-1.5 px-3 py-1 bg-purple-500/15 text-purple-400 text-[10px] font-black rounded-full border border-purple-500/20 tracking-wider uppercase">
          <Sparkles className="w-3 h-3" />
          Inteligência Ativa
        </div>
      </div>
      
      {!ctoSummary ? (
        <div className="text-center py-12 text-muted-foreground bg-slate-900/40 rounded-2xl border border-dashed border-white/5">
          Nenhum resumo disponível ainda. Execute o comando <code className="bg-slate-950 px-2.5 py-1 rounded text-xs font-mono text-purple-400 border border-white/5">npm run cto</code> para gerar.
        </div>
      ) : (
        <div className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            <div className="flex flex-col gap-1.5 bg-slate-900/50 border border-white/5 p-4 rounded-2xl relative overflow-hidden group hover:border-white/10 transition-all duration-300">
              <div className="flex items-center gap-2 text-xs font-black text-muted-foreground uppercase tracking-wider">
                <Target className="w-3.5 h-3.5 text-primary" />
                Foco de Prioridade
              </div>
              <span className="text-sm font-bold text-white mt-1">{ctoSummary.priority}</span>
            </div>

            <div className="flex flex-col gap-1.5 bg-slate-900/50 border border-white/5 p-4 rounded-2xl relative overflow-hidden group hover:border-white/10 transition-all duration-300">
              <div className="flex items-center gap-2 text-xs font-black text-muted-foreground uppercase tracking-wider">
                <AlertCircle className="w-3.5 h-3.5 text-amber-400" />
                Risco Atual
              </div>
              <span className="text-sm font-bold text-white mt-1">{ctoSummary.situation?.risk}</span>
            </div>

            <div className="flex flex-col gap-1.5 bg-slate-900/50 border border-white/5 p-4 rounded-2xl relative overflow-hidden group hover:border-white/10 transition-all duration-300">
              <div className="flex items-center gap-2 text-xs font-black text-muted-foreground uppercase tracking-wider">
                <CheckCircle className="w-3.5 h-3.5 text-emerald-400" />
                Saúde do Build
              </div>
              <span className="text-sm font-bold text-white mt-1">{ctoSummary.situation?.build}</span>
            </div>
          </div>

          <div className="pt-5 border-t border-white/5">
            <div className="text-xs font-black text-slate-300 mb-4 flex items-center gap-2 tracking-wider uppercase">
              <ChevronRight className="w-4 h-4 text-purple-400" />
              Recomendações Estratégicas
            </div>
            <div className="space-y-2.5">
              {ctoSummary.recommendations?.slice(0, 3).map((rec: any, index: number) => (
                <div key={index} className="text-sm text-slate-300 flex items-start gap-3 bg-slate-900/30 border border-white/5 p-3.5 rounded-2xl hover:bg-slate-900/50 transition-colors">
                  <span className="flex-shrink-0 w-5 h-5 rounded-full bg-primary/10 border border-primary/25 text-purple-400 text-xs flex items-center justify-center font-bold">
                    {index + 1}
                  </span>
                  <span className="font-semibold text-slate-300 leading-relaxed">
                    {typeof rec === 'string' ? rec : rec.message || rec.description || JSON.stringify(rec)}
                  </span>
                </div>
              ))}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

