import React, { useState } from "react";
import { ShieldAlert, X, Eye, EyeOff, Loader2 } from "lucide-react";

interface SupervisorAuthModalProps {
  isOpen: boolean;
  onClose: () => void;
  onConfirm: (credentials: { email: string; pass: string; reason: string }) => void;
  actionTitle: string;
  description: string;
}

export default function SupervisorAuthModal({
  isOpen,
  onClose,
  onConfirm,
  actionTitle,
  description
}: SupervisorAuthModalProps) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [reason, setReason] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  if (!isOpen) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!email || !password || !reason) {
      setError("Todos os campos são obrigatórios.");
      return;
    }
    setError("");
    setLoading(true);
    try {
      await onConfirm({ email, pass: password, reason });
      setEmail("");
      setPassword("");
      setReason("");
    } catch (err: any) {
      setError(err.message || "Erro na validação do supervisor.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
      <div className="bg-slate-900 border border-slate-800 rounded-xl max-w-md w-full overflow-hidden shadow-2xl relative">
        <div className="flex justify-between items-center px-6 py-4 border-b border-slate-800 bg-slate-950/20">
          <div className="flex items-center gap-2 text-cyan-400">
            <ShieldAlert size={20} />
            <span className="font-semibold text-slate-100">Desafio de Supervisor</span>
          </div>
          <button 
            onClick={onClose}
            className="text-slate-400 hover:text-slate-100 p-1 hover:bg-slate-800 rounded-lg transition-colors"
          >
            <X size={18} />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          <div className="bg-cyan-950/20 border border-cyan-500/20 p-3.5 rounded-lg">
            <p className="text-xs font-semibold text-cyan-400 uppercase tracking-wider mb-1">Ação Protegida</p>
            <p className="text-sm font-semibold text-slate-200">{actionTitle}</p>
            <p className="text-xs text-slate-400 mt-1">{description}</p>
          </div>

          {error && (
            <div className="bg-red-500/10 border border-red-500/20 text-red-400 text-xs p-3 rounded-lg flex items-center gap-2">
              <span className="h-1.5 w-1.5 rounded-full bg-red-500 shrink-0"></span>
              <span>{error}</span>
            </div>
          )}

          <div>
            <label className="block text-xs font-medium text-slate-400 mb-1.5">Email do Supervisor / Master</label>
            <input
              type="email"
              placeholder="supervisor@oticasaas.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full bg-slate-950 border border-slate-800 focus:border-cyan-500 focus:outline-none rounded-lg px-3.5 py-2 text-sm text-slate-200 placeholder-slate-600 transition-colors"
              required
            />
          </div>

          <div className="relative">
            <label className="block text-xs font-medium text-slate-400 mb-1.5">Senha de Autorização</label>
            <input
              type={showPassword ? "text" : "password"}
              placeholder="••••••••"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="w-full bg-slate-950 border border-slate-800 focus:border-cyan-500 focus:outline-none rounded-lg px-3.5 py-2 text-sm text-slate-200 placeholder-slate-600 transition-colors pr-10"
              required
            />
            <button
              type="button"
              onClick={() => setShowPassword(!showPassword)}
              className="absolute right-3 top-[32px] text-slate-500 hover:text-slate-300"
            >
              {showPassword ? <EyeOff size={16} /> : <Eye size={16} />}
            </button>
          </div>

          <div>
            <label className="block text-xs font-medium text-slate-400 mb-1.5">Justificativa Administrativa</label>
            <textarea
              placeholder="Descreva o motivo desta alteração financeira..."
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              rows={3}
              className="w-full bg-slate-950 border border-slate-800 focus:border-cyan-500 focus:outline-none rounded-lg px-3.5 py-2 text-sm text-slate-200 placeholder-slate-600 transition-colors resize-none"
              required
            />
          </div>

          <div className="flex gap-3 justify-end pt-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 border border-slate-850 hover:bg-slate-800 rounded-lg text-sm text-slate-400 hover:text-slate-200 transition-all"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={loading}
              className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 text-slate-950 hover:from-cyan-400 hover:to-blue-500 rounded-lg text-sm font-semibold flex items-center gap-2 shadow-lg shadow-cyan-500/10 transition-all disabled:opacity-50"
            >
              {loading ? (
                <>
                  <Loader2 size={16} className="animate-spin" />
                  Validando...
                </>
              ) : (
                "Autorizar Ação"
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
