"use client";

import React, { useState, useEffect } from "react";
import {
  ShieldAlert,
  ArrowLeft,
  ChevronLeft,
  ChevronRight,
  Plus,
  ShieldX,
  Calendar,
  Lock,
  Search,
  UserCheck
} from "lucide-react";
import Link from "next/link";
import SupervisorAuthModal from "@/components/admin-saas/SupervisorAuthModal";

interface TrustRelease {
  id: string;
  tenantId: string;
  tenantName: string;
  reason: string;
  startDate: string;
  endDate: string;
  status: string;
  observations: string | null;
  maximumDaysAllowed: number;
  isExpiredAutomatically: boolean;
  expirationReason: string | null;
  expiredAt: string | null;
  createdAt: string;
}

interface PagedResult {
  items: TrustRelease[];
  totalItems: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export default function SaaSModoConfianca() {
  const [data, setData] = useState<PagedResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [page, setPage] = useState(1);
  const [searchTenantId, setSearchTenantId] = useState("");

  // Challenge modal state
  const [challengeOpen, setChallengeOpen] = useState(false);
  const [challengeAction, setChallengeAction] = useState<"grant" | "revoke" | null>(null);
  const [targetId, setTargetId] = useState<string | null>(null);
  const [challengeTitle, setChallengeTitle] = useState("");
  const [challengeDescription, setChallengeDescription] = useState("");

  // Grant Form state
  const [grantOpen, setGrantOpen] = useState(false);
  const [grantTenantId, setGrantTenantId] = useState("");
  const [grantDays, setGrantDays] = useState(5);
  const [grantReason, setGrantReason] = useState("");

  async function fetchTrustReleases() {
    setLoading(true);
    setError("");
    try {
      const token = localStorage.getItem("admin_token");
      let url = `/api/admin-saas/trust-releases?page=${page}&pageSize=10`;
      if (searchTenantId) url += `&tenantId=${encodeURIComponent(searchTenantId)}`;

      const res = await fetch(url, {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (!res.ok) throw new Error("Erro ao carregar liberações em confiança.");
      const resData = await res.json();
      setData(resData);
    } catch (err: any) {
      setError(err.message || "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    fetchTrustReleases();
  }, [page, searchTenantId]);

  const triggerGrant = (e: React.FormEvent) => {
    e.preventDefault();
    if (!grantTenantId || !grantReason || grantDays <= 0) {
      alert("Preencha todos os campos corretamente.");
      return;
    }
    setChallengeAction("grant");
    setChallengeTitle("Conceder Modo Confiança");
    setChallengeDescription(`Esta ação liberará temporariamente o acesso do tenant ${grantTenantId} por ${grantDays} dias.`);
    setChallengeOpen(true);
  };

  const triggerRevoke = (id: string, tenantName: string) => {
    setTargetId(id);
    setChallengeAction("revoke");
    setChallengeTitle("Revogar Modo Confiança");
    setChallengeDescription(`Esta ação revogará imediatamente a liberação em confiança do tenant ${tenantName}, restaurando seu status de bloqueio anterior.`);
    setChallengeOpen(true);
  };

  const handleChallengeConfirm = async (creds: { email: string; pass: string; reason: string }) => {
    const token = localStorage.getItem("admin_token");

    if (challengeAction === "grant") {
      const res = await fetch("/api/admin-saas/trust-releases", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          tenantId: grantTenantId,
          days: grantDays,
          reason: grantReason,
          supervisorEmail: creds.email,
          supervisorPassword: creds.pass
        })
      });

      if (!res.ok) {
        const body = await res.json().catch(() => null);
        throw new Error(body?.message || "Erro ao conceder Modo Confiança.");
      }

      setGrantOpen(false);
      setGrantTenantId("");
      setGrantReason("");
    } else if (challengeAction === "revoke" && targetId) {
      const res = await fetch(`/api/admin-saas/trust-releases/${targetId}/revoke`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          supervisorEmail: creds.email,
          supervisorPassword: creds.pass,
          reason: creds.reason
        })
      });

      if (!res.ok) {
        const body = await res.json().catch(() => null);
        throw new Error(body?.message || "Erro ao revogar liberação.");
      }
    }

    setChallengeOpen(false);
    setChallengeAction(null);
    setTargetId(null);
    fetchTrustReleases();
  };

  const getStatusBadge = (status: string) => {
    const s = status.toLowerCase();
    if (s === "active") return "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20";
    if (s === "expired") return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
    return "bg-slate-800 text-slate-400 border border-slate-700";
  };

  return (
    <div className="flex-1 p-6 md:p-8 bg-slate-950 space-y-6 overflow-y-auto">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div className="space-y-1">
          <Link href="/admin-saas/finance" className="text-xs text-slate-500 hover:text-slate-300 flex items-center gap-1">
            <ArrowLeft size={12} /> Voltar ao Painel Financeiro
          </Link>
          <h1 className="text-xl font-bold tracking-tight text-slate-100 flex items-center gap-2">
            Modo Confiança (Trust Release)
          </h1>
        </div>

        <button
          onClick={() => setGrantOpen(true)}
          className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 rounded-lg text-sm font-semibold flex items-center gap-2 shadow-lg shadow-cyan-500/10 transition-all self-start sm:self-center"
        >
          <Plus size={16} />
          Conceder Liberação
        </button>
      </div>

      {/* Grid */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-xl">
        {loading ? (
          <div className="p-12 text-center text-slate-400">Carregando liberações...</div>
        ) : error ? (
          <div className="p-12 text-center text-red-400">{error}</div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-12 text-center text-slate-500">Nenhuma liberação em confiança registrada.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-800 bg-slate-950/40 text-slate-400 font-medium">
                  <th className="p-4">Tenant / Empresa</th>
                  <th className="p-4">Motivo</th>
                  <th className="p-4">Prazo Concedido</th>
                  <th className="p-4">Início</th>
                  <th className="p-4">Expiração</th>
                  <th className="p-4">Status</th>
                  <th className="p-4">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-850">
                {data.items.map((r) => (
                  <tr key={r.id} className="hover:bg-slate-950/20 text-slate-300">
                    <td className="p-4 font-semibold text-slate-200">{r.tenantName}</td>
                    <td className="p-4 max-w-xs truncate" title={r.reason}>{r.reason}</td>
                    <td className="p-4">{r.maximumDaysAllowed} dias</td>
                    <td className="p-4">{new Date(r.startDate).toLocaleDateString("pt-BR")}</td>
                    <td className="p-4">{new Date(r.endDate).toLocaleDateString("pt-BR")}</td>
                    <td className="p-4">
                      <span className={`px-2.5 py-0.5 rounded text-[10px] font-semibold ${getStatusBadge(r.status)}`}>
                        {r.status.toUpperCase()}
                      </span>
                    </td>
                    <td className="p-4">
                      {r.status === "active" && (
                        <button
                          onClick={() => triggerRevoke(r.id, r.tenantName)}
                          className="px-2 py-1 bg-red-500/10 hover:bg-red-500/20 text-red-400 rounded flex items-center gap-1 transition-colors font-semibold"
                          title="Revogar Manualmente"
                        >
                          <ShieldX size={12} /> Revogar
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>

            {/* Pagination */}
            <div className="px-6 py-4 border-t border-slate-850 flex items-center justify-between text-xs text-slate-400 bg-slate-950/20">
              <span>Total de {data.totalItems} registros</span>
              <div className="flex gap-2">
                <button
                  disabled={page <= 1}
                  onClick={() => setPage(page - 1)}
                  className="p-1.5 bg-slate-800 hover:bg-slate-700 rounded transition-colors disabled:opacity-40"
                >
                  <ChevronLeft size={16} />
                </button>
                <span className="self-center font-medium">Página {page} de {data.totalPages}</span>
                <button
                  disabled={page >= data.totalPages}
                  onClick={() => setPage(page + 1)}
                  className="p-1.5 bg-slate-800 hover:bg-slate-700 rounded transition-colors disabled:opacity-40"
                >
                  <ChevronRight size={16} />
                </button>
              </div>
            </div>
          </div>
        )}
      </div>

      {/* Grant Release Modal */}
      {grantOpen && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-xl max-w-md w-full overflow-hidden shadow-2xl">
            <div className="flex justify-between items-center px-6 py-4 border-b border-slate-800">
              <span className="font-semibold text-slate-100 flex items-center gap-2">
                <Lock size={16} className="text-cyan-400" />
                Conceder Modo Confiança
              </span>
              <button onClick={() => setGrantOpen(false)} className="text-slate-400 hover:text-slate-100">X</button>
            </div>

            <form onSubmit={triggerGrant} className="p-6 space-y-4">
              <div>
                <label className="block text-xs text-slate-400 mb-1">ID da Empresa (TenantId)</label>
                <input
                  type="text"
                  placeholder="Guid da empresa"
                  value={grantTenantId}
                  onChange={(e) => setGrantTenantId(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div>
                <label className="block text-xs text-slate-400 mb-1">Dias de Liberação</label>
                <input
                  type="number"
                  min={1}
                  max={30}
                  value={grantDays}
                  onChange={(e) => setGrantDays(parseInt(e.target.value))}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div>
                <label className="block text-xs text-slate-400 mb-1">Justificativa da Liberação</label>
                <textarea
                  placeholder="Explique o motivo do voto de confiança (ex: boleto agendado)..."
                  value={grantReason}
                  onChange={(e) => setGrantReason(e.target.value)}
                  rows={3}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200 resize-none"
                  required
                />
              </div>

              <div className="flex gap-3 justify-end pt-2">
                <button
                  type="button"
                  onClick={() => setGrantOpen(false)}
                  className="px-4 py-2 border border-slate-850 hover:bg-slate-800 rounded text-sm text-slate-400"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 text-slate-950 rounded text-sm font-semibold flex items-center gap-1"
                >
                  <UserCheck size={14} />
                  Prosseguir com Supervisor
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Supervisor Challenge Modal */}
      <SupervisorAuthModal
        isOpen={challengeOpen}
        onClose={() => {
          setChallengeOpen(false);
          setChallengeAction(null);
          setTargetId(null);
        }}
        onConfirm={handleChallengeConfirm}
        actionTitle={challengeTitle}
        description={challengeDescription}
      />
    </div>
  );
}
