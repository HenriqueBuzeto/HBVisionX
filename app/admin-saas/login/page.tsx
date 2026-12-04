"use client";

import React, { useState } from "react";
import { useRouter } from "next/navigation";
import { Lock, Mail, Loader2, ShieldCheck, KeyRound, ArrowLeft } from "lucide-react";

export default function AdminLoginPage() {
  const router = useRouter();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [totpCode, setTotpCode] = useState("");
  const [mfaStep, setMfaStep] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState("");

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    setIsLoading(true);

    try {
      const payload: { email: string; password: string; totpCode?: string } = {
        email,
        password
      };

      if (mfaStep) {
        if (!totpCode || totpCode.trim().length !== 6) {
          throw new Error("Digite o código de 6 dígitos do autenticador.");
        }
        payload.totpCode = totpCode.trim();
      }

      const response = await fetch("/api/admin-saas/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload)
      });

      const resData = await response.json().catch(() => ({}));

      // Extrai possíveis propriedades tanto se vier direto quanto normalizado por proxy
      const mfaRequired = resData?.mfaRequired ?? resData?.error?.details?.mfaRequired;
      const mfaEnrollmentNeeded = resData?.mfaEnrollmentNeeded ?? resData?.error?.details?.mfaEnrollmentNeeded;
      const errorMessage = resData?.message ?? resData?.error?.message ?? "Falha na autenticação administrativa.";

      // Desafio de Segundo Fator Compulsório (403 mfaRequired)
      if (response.status === 403 && mfaRequired) {
        setMfaStep(true);
        if (mfaEnrollmentNeeded) {
          setError("Segundo fator (MFA) obrigatório para este perfil administrativo. Digite o código de 6 dígitos gerado.");
        } else {
          setError("");
        }
        setIsLoading(false);
        return;
      }

      if (!response.ok) {
        throw new Error(errorMessage);
      }

      // Sessão administrativa confirmada
      localStorage.setItem("admin_token", resData.data.accessToken);
      localStorage.setItem("admin_user", JSON.stringify(resData.data.user));

      // Redireciona para o Dashboard Administrativo do CEO
      router.push("/adminhbvisionx/dashboard");
    } catch (err: any) {
      setError(err?.message ?? "Erro ao tentar efetuar login administrativo.");
    } finally {
      setIsLoading(false);
    }
  };

  const handleBackToCredentials = () => {
    setMfaStep(false);
    setTotpCode("");
    setError("");
  };

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 flex items-center justify-center p-4 relative overflow-hidden font-sans">
      {/* Visual background accents */}
      <div className="absolute top-1/4 left-1/4 h-[300px] w-[300px] rounded-full bg-cyan-500/10 blur-[100px] pointer-events-none"></div>
      <div className="absolute bottom-1/4 right-1/4 h-[300px] w-[300px] rounded-full bg-blue-600/10 blur-[100px] pointer-events-none"></div>

      <div className="w-full max-w-md bg-slate-900/40 border border-slate-800/80 backdrop-blur-xl rounded-2xl p-8 shadow-2xl relative">
        <div className="flex flex-col items-center mb-8">
          <div className="h-12 w-12 rounded-xl bg-gradient-to-tr from-cyan-500 to-blue-600 flex items-center justify-center font-bold text-slate-950 text-2xl shadow-lg shadow-cyan-500/20 mb-4">
            A
          </div>
          <h1 className="text-2xl font-bold bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent">
            {mfaStep ? "Autenticação em Duas Etapas" : "Acesso Administrativo"}
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            {mfaStep ? "Desafio TOTP de Segurança" : "HBVisionX Control Plane Enterprise"}
          </p>
        </div>

        {error && (
          <div className="mb-6 p-3 rounded-lg border border-red-500/20 bg-red-950/20 text-red-400 text-xs text-center">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-5">
          {!mfaStep ? (
            <>
              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-400 block">E-mail Corporativo</label>
                <div className="relative">
                  <Mail className="absolute left-3 top-2.5 text-slate-500" size={16} />
                  <input
                    type="email"
                    required
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    placeholder="admin@oticasaas.com"
                    className="w-full pl-10 pr-4 py-2 bg-slate-900 border border-slate-800 rounded-lg text-sm text-slate-200 placeholder-slate-600 focus:outline-none focus:border-cyan-500 focus:ring-1 focus:ring-cyan-500 transition-all"
                  />
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-400 block">Senha Master ou Suporte</label>
                <div className="relative">
                  <Lock className="absolute left-3 top-2.5 text-slate-500" size={16} />
                  <input
                    type="password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="••••••••"
                    className="w-full pl-10 pr-4 py-2 bg-slate-900 border border-slate-800 rounded-lg text-sm text-slate-200 placeholder-slate-600 focus:outline-none focus:border-cyan-500 focus:ring-1 focus:ring-cyan-500 transition-all"
                  />
                </div>
              </div>
            </>
          ) : (
            <div className="space-y-4">
              <div className="rounded-xl border border-cyan-500/20 bg-cyan-950/20 p-3.5 flex items-start gap-3">
                <ShieldCheck className="h-5 w-5 text-cyan-400 shrink-0 mt-0.5" />
                <div className="text-xs text-slate-300">
                  <span className="font-semibold text-cyan-300">Segundo Fator Ativo:</span> Abra seu aplicativo de autenticação (Google Authenticator ou similar) e informe o código de 6 dígitos.
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold text-slate-400 block">Código TOTP (6 dígitos)</label>
                <div className="relative">
                  <KeyRound className="absolute left-3 top-2.5 text-slate-500" size={16} />
                  <input
                    type="text"
                    required
                    maxLength={6}
                    autoFocus
                    value={totpCode}
                    onChange={(e) => setTotpCode(e.target.value.replace(/\D/g, ""))}
                    placeholder="000000"
                    className="w-full pl-10 pr-4 py-2 bg-slate-900 border border-slate-800 rounded-lg text-center tracking-[0.5em] font-mono text-base font-bold text-cyan-300 placeholder-slate-600 focus:outline-none focus:border-cyan-500 focus:ring-1 focus:ring-cyan-500 transition-all"
                  />
                </div>
              </div>

              <button
                type="button"
                onClick={handleBackToCredentials}
                className="inline-flex items-center gap-1.5 text-xs text-slate-400 hover:text-slate-200 transition-colors"
              >
                <ArrowLeft size={14} /> Voltar para credenciais
              </button>
            </div>
          )}

          <button
            type="submit"
            disabled={isLoading}
            className="w-full py-2.5 px-4 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 text-sm font-semibold rounded-lg shadow-lg hover:shadow-cyan-500/10 focus:outline-none focus:ring-2 focus:ring-cyan-500 focus:ring-offset-2 focus:ring-offset-slate-950 transition-all flex items-center justify-center gap-2"
          >
            {isLoading ? (
              <>
                <Loader2 className="animate-spin" size={16} />
                <span>{mfaStep ? "Validando TOTP..." : "Autenticando..."}</span>
              </>
            ) : (
              <span>{mfaStep ? "Confirmar Código e Entrar" : "Continuar para Desafio MFA"}</span>
            )}
          </button>
        </form>
      </div>
    </div>
  );
}
