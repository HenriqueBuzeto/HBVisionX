'use client';

import { useState, useEffect, useRef } from 'react';
import { Search, Terminal, Activity, Shield, FileText, Clock, CheckCircle, X, Zap } from 'lucide-react';

interface Command {
  id: string;
  label: string;
  description: string;
  icon: React.ReactNode;
  action: 'run' | 'open' | 'copy' | 'set';
  command: string;
  category: 'workflow' | 'session' | 'report' | 'focus' | 'system';
}

export default function CommandPalette() {
  const [isOpen, setIsOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [selectedIndex, setSelectedIndex] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);
  const paletteRef = useRef<HTMLDivElement>(null);

  const commands: Command[] = [
    {
      id: 'daily',
      label: 'Executar Daily Briefing',
      description: 'Gerar o resumo diário automatizado do sistema',
      icon: <Clock className="w-4 h-4 text-purple-400" />,
      action: 'run',
      command: 'npm run daily',
      category: 'workflow'
    },
    {
      id: 'inbox',
      label: 'Abrir Caixa de Incidentes',
      description: 'Visualizar triagem de bugs e incidentes ativos',
      icon: <Activity className="w-4 h-4 text-rose-400" />,
      action: 'open',
      command: 'npm run inbox',
      category: 'workflow'
    },
    {
      id: 'gate',
      label: 'Executar Quality Gate',
      description: 'Validar portões de qualidade estática de código',
      icon: <Shield className="w-4 h-4 text-emerald-400" />,
      action: 'run',
      command: 'npm run gate',
      category: 'workflow'
    },
    {
      id: 'deploy-confidence',
      label: 'Calcular Confiança de Implantação',
      description: 'Medir score de segurança para deploy em produção',
      icon: <CheckCircle className="w-4 h-4 text-sky-400" />,
      action: 'run',
      command: 'npm run deploy:confidence',
      category: 'workflow'
    },
    {
      id: 'recommend',
      label: 'Recomendações Inteligentes',
      description: 'Acionar motor de IA para sugestões corretivas',
      icon: <Zap className="w-4 h-4 text-amber-400" />,
      action: 'run',
      command: 'npm run recommend',
      category: 'workflow'
    },
    {
      id: 'session-fiscal',
      label: 'Foco no Contexto: Fiscal',
      description: 'Definir contexto de sessão de agentes para o módulo Fiscal',
      icon: <Terminal className="w-4 h-4 text-slate-300" />,
      action: 'set',
      command: 'npm run session:set fiscal',
      category: 'session'
    },
    {
      id: 'session-financeiro',
      label: 'Foco no Contexto: Financeiro',
      description: 'Definir contexto de sessão para o módulo Financeiro',
      icon: <Terminal className="w-4 h-4 text-slate-300" />,
      action: 'set',
      command: 'npm run session:set financeiro',
      category: 'session'
    },
    {
      id: 'session-pdv',
      label: 'Foco no Contexto: PDV',
      description: 'Definir contexto de sessão para o módulo PDV',
      icon: <Terminal className="w-4 h-4 text-slate-300" />,
      action: 'set',
      command: 'npm run session:set pdv',
      category: 'session'
    },
    {
      id: 'session-clear',
      label: 'Limpar Contexto de Sessão',
      description: 'Excluir escopo ativo da sessão corrente',
      icon: <X className="w-4 h-4 text-rose-500" />,
      action: 'run',
      command: 'npm run session:clear',
      category: 'session'
    },
    {
      id: 'session-get',
      label: 'Verificar Contexto Corrente',
      description: 'Exibir variáveis e escopo de sessão ativos',
      icon: <FileText className="w-4 h-4 text-slate-300" />,
      action: 'run',
      command: 'npm run session:get',
      category: 'session'
    }
  ];

  const filteredCommands = commands.filter((cmd) => {
    const search = query.toLowerCase();
    return (
      cmd.label.toLowerCase().includes(search) ||
      cmd.description.toLowerCase().includes(search) ||
      cmd.command.toLowerCase().includes(search)
    );
  });

  const getCategoryLabel = (category: string) => {
    switch (category) {
      case 'workflow':
        return 'Fluxos';
      case 'session':
        return 'Sessão';
      case 'focus':
        return 'Foco';
      default:
        return category;
    }
  };

  const getCategoryColor = (category: string) => {
    switch (category) {
      case 'workflow':
        return 'text-purple-400 bg-purple-500/10 border-purple-500/20';
      case 'session':
        return 'text-emerald-400 bg-emerald-500/10 border-emerald-500/20';
      default:
        return 'text-slate-400 bg-slate-500/10 border-white/5';
    }
  };

  const handleCommand = (command: Command) => {
    navigator.clipboard.writeText(command.command);
    alert(`Comando copiado para a área de transferência:\n\n${command.command}\n\nExecute no seu terminal.`);
    setIsOpen(false);
    setQuery('');
  };

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault();
        setIsOpen((prev) => !prev);
      }
      if (e.key === 'Escape') {
        setIsOpen(false);
      }
      if (isOpen) {
        if (e.key === 'ArrowDown') {
          e.preventDefault();
          setSelectedIndex((prev) => Math.min(prev + 1, filteredCommands.length - 1));
        }
        if (e.key === 'ArrowUp') {
          e.preventDefault();
          setSelectedIndex((prev) => Math.max(prev - 1, 0));
        }
        if (e.key === 'Enter' && filteredCommands[selectedIndex]) {
          handleCommand(filteredCommands[selectedIndex]);
        }
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [isOpen, selectedIndex, filteredCommands]);

  useEffect(() => {
    if (isOpen && inputRef.current) {
      inputRef.current.focus();
    }
  }, [isOpen]);

  useEffect(() => {
    setSelectedIndex(0);
  }, [query]);

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-black/75 backdrop-blur-md flex items-center justify-center z-[999] p-4 animate-fadeIn">
      <div
        ref={paletteRef}
        className="bg-slate-950/95 border border-white/10 rounded-3xl w-full max-w-2xl shadow-2xl overflow-hidden animate-scaleIn"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Header */}
        <div className="flex items-center gap-3.5 p-5 border-b border-white/5 bg-slate-900/30">
          <Search className="w-5 h-5 text-purple-400" />
          <input
            ref={inputRef}
            type="text"
            placeholder="Buscar comandos operacionais..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            className="flex-1 bg-transparent text-slate-100 placeholder-slate-500 focus:outline-none text-sm font-semibold"
            autoFocus
          />
          <kbd className="px-2.5 py-1 bg-slate-900 border border-white/5 rounded-lg text-[10px] text-slate-400 font-black">ESC</kbd>
        </div>

        {/* Command List */}
        <div className="max-h-[350px] overflow-y-auto p-3.5 space-y-1">
          {filteredCommands.length === 0 ? (
            <div className="text-center py-12 text-slate-400">
              <Search className="w-10 h-10 mx-auto mb-3 opacity-40 text-primary" />
              <p className="font-bold text-slate-300">Nenhum comando operacional encontrado</p>
            </div>
          ) : (
            filteredCommands.map((cmd, index) => (
              <button
                key={cmd.id}
                onClick={() => handleCommand(cmd)}
                className={`w-full flex items-center gap-4 p-3.5 rounded-2xl border transition-all text-left ${
                  index === selectedIndex
                    ? 'bg-primary/20 border-primary shadow-lg shadow-primary/5'
                    : 'hover:bg-slate-900/50 border-transparent'
                }`}
              >
                <div className="flex-shrink-0 p-2 bg-slate-900 border border-white/5 rounded-xl">{cmd.icon}</div>
                <div className="flex-1 min-w-0">
                  <div className="text-white font-bold text-xs">{cmd.label}</div>
                  <div className="text-[11px] text-slate-400 mt-0.5 leading-relaxed">{cmd.description}</div>
                </div>
                <div className="text-right flex flex-col items-end gap-1.5">
                  <div className={`text-[9px] font-black uppercase tracking-wider px-2 py-0.5 rounded-full border ${getCategoryColor(cmd.category)}`}>
                    {getCategoryLabel(cmd.category)}
                  </div>
                  <kbd className="px-2 py-0.5 bg-slate-900 border border-white/5 rounded text-[9px] text-slate-400 font-bold uppercase tracking-wider">
                    {cmd.action === 'copy' ? 'Copiar' : 'Copiar'}
                  </kbd>
                </div>
              </button>
            ))
          )}
        </div>

        {/* Footer */}
        <div className="p-4 border-t border-white/5 bg-slate-900/20">
          <div className="flex items-center justify-between text-[10px] text-slate-400 font-bold">
            <div className="flex items-center gap-4">
              <span className="flex items-center gap-1.5">
                <kbd className="px-1.5 py-0.5 bg-slate-900 rounded border border-white/5 text-[9px]">↑↓</kbd>
                Navegar
              </span>
              <span className="flex items-center gap-1.5">
                <kbd className="px-1.5 py-0.5 bg-slate-900 rounded border border-white/5 text-[9px]">Enter</kbd>
                Selecionar
              </span>
              <span className="flex items-center gap-1.5">
                <kbd className="px-1.5 py-0.5 bg-slate-900 rounded border border-white/5 text-[9px]">Esc</kbd>
                Fechar
              </span>
            </div>
            <span className="text-purple-400">{filteredCommands.length} comando(s) disponíveis</span>
          </div>
        </div>
      </div>
    </div>
  );
}

