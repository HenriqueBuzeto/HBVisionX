"use client";

import React, { useState, useEffect } from "react";
import { 
  Building2, 
  ArrowLeft, 
  AlertTriangle,
  CheckCircle,
  Clock,
  Unlock,
  Lock,
  History,
  Info,
  Calendar,
  AlertCircle,
  ShieldAlert
} from "lucide-react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";

interface AuditLog {
  id: string;
  occurredAt: string;
  action: string;
  entityType: string;
  ipAddress: string | null;
  before: string | null;
  after: string | null;
  metadata: string | null;
}

interface TenantDetails {
  id: string;
  name: string;
  status: string;
  subscriptionStatus: string;
  pilotTenantStatus: string;
  cnpjRoot: string | null;
  billingEmail: string | null;
  domainSlug: string | null;
  planCode: string | null;
  createdAt: string;
  updatedAt: string;
  trialStartedAt: string | null;
  trialEndsAt: string | null;
  nextBillingAt: string | null;
  branchesCount: number;
  subscriptionPlanName: string | null;
  subscriptionPlanId: string | null;
  activeSubscriptionStatus: string | null;
  periodEnd: string | null;
  recentAuditLogs: AuditLog[];
}

export default function TenantDetailsPage() {
  const params = useParams();
  const router = useRouter();
  const tenantId = (params?.id ?? "") as string;

  const [tenant, setTenant] = useState<TenantDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  
  // Status management states
  const [showStatusModal, setShowStatusModal] = useState(false);
  const [targetStatus, setTargetStatus] = useState("");
  const [reason, setReason] = useState("");
  const [actionLoading, setActionLoading] = useState(false);
  const [actionError, setActionError] = useState("");

  async function fetchTenantDetails() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      const response = await fetch(`/api/admin-saas/tenants/${tenantId}`, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });

      if (!response.ok) {
        if (response.status === 404) {
          throw new Error("Tenant não encontrado.");
        }
        throw new Error("Erro ao buscar detalhes da empresa.");
      }

      const data = await response.json();
      setTenant(data);
    } catch (err: any) {
      setError(err.message ?? "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (tenantId) {
      fetchTenantDetails();
    }
  }, [tenantId]);

  const handleOpenStatusModal = (status: string) => {
    setTargetStatus(status);
    setReason("");
    setActionError("");
    setShowStatusModal(true);
  };

  const handleUpdateStatusSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!reason.trim()) {
      setActionError("A justificativa é obrigatória.");
      return;
    }

    setActionLoading(true);
    setActionError("");

    try {
      const token = localStorage.getItem("admin_token");
      const response = await fetch(`/api/admin-saas/tenants/${tenantId}/status`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          status: targetStatus,
          reason: reason
        })
      });

      const resJson = await response.json();
      if (!response.ok) {
        throw new Error(resJson.message ?? "Erro ao atualizar status do tenant.");
      }

      setShowStatusModal(false);
      fetchTenantDetails();
    } catch (err: any) {
      setActionError(err.message ?? "Erro ao processar a ação.");
    } finally {
      setActionLoading(false);
    }
  };

  const getStatusColor = (statusName: string, subStatus: string) => {
    const s = statusName.toLowerCase();
    const sub = subStatus.toLowerCase();

    if (s === "blocked" || s === "suspended" || sub === "suspended" || sub === "canceled") {
      return "bg-red-500/10 text-red-400 border-red-500/20";
    }
    if (s === "overdue" || sub === "past_due") {
      return "bg-amber-500/10 text-amber-400 border-amber-500/20";
    }
    if (s === "trialing" || sub === "trialing") {
      return "bg-cyan-500/10 text-cyan-400 border-cyan-500/20";
    }
    return "bg-emerald-500/10 text-emerald-400 border-emerald-500/20";
  };

  const getStatusLabel = (statusName: string, subStatus: string) => {
    const s = statusName.toLowerCase();
    const sub = subStatus.toLowerCase();

    if (s === "blocked") return "Bloqueado";
    if (s === "suspended" || sub === "suspended") return "Suspenso";
    if (sub === "canceled") return "Cancelado";
    if (s === "overdue" || sub === "past_due") return "Atrasado / Inadimplente";
    if (s === "trialing" || sub === "trialing") return "Trial";
    return "Ativo";
  };

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center py-20 gap-4">
        <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
        <p className="text-sm text-slate-400">Carregando detalhes do tenant real...</p>
      </div>
    );
  }

  if (error || !tenant) {
    return (
      <div className="space-y-4">
        <Link href="/admin-saas/tenants" className="inline-flex items-center gap-1.5 text-slate-400 hover:text-slate-200 text-sm transition-colors">
          <ArrowLeft size={16} />
          <span>Voltar para listagem</span>
        </Link>
        <div className="p-6 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl text-center">
          <p className="text-sm font-semibold">{error || "Empresa não encontrada."}</p>
        </div>
      </div>
    );
  }

  const isAccessBlocked = tenant.status === "blocked" || tenant.status === "suspended";

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      {/* Header */}
      <div className="space-y-4">
        <Link href="/admin-saas/tenants" className="inline-flex items-center gap-1.5 text-slate-400 hover:text-slate-200 text-xs font-semibold uppercase tracking-wider transition-colors">
          <ArrowLeft size={14} />
          <span>Voltar para listagem</span>
        </Link>
        <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
          <div className="flex items-center gap-4">
            <div className="h-12 w-12 rounded-xl bg-slate-800 border border-slate-700 flex items-center justify-center text-slate-300">
              <Building2 size={24} />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-slate-100">{tenant.name}</h1>
              <p className="text-xs text-slate-500 font-mono mt-0.5">UUID: {tenant.id}</p>
            </div>
          </div>
          <div className="flex items-center gap-3">
            <span className={`inline-flex items-center px-3 py-1 rounded-full text-xs font-bold border ${getStatusColor(tenant.status, tenant.subscriptionStatus)}`}>
              {getStatusLabel(tenant.status, tenant.subscriptionStatus)}
            </span>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
        {/* Lado Esquerdo: Dados e Ações */}
        <div className="lg:col-span-2 space-y-8">
          {/* Card de Informações Básicas */}
          <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-6">
            <h2 className="text-lg font-bold text-slate-250 border-b border-slate-850 pb-3 flex items-center gap-2">
              <Info size={18} className="text-slate-450" />
              <span>Informações Cadastrais</span>
            </h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-6 text-sm">
              <div className="space-y-1">
                <p className="text-xs text-slate-500 font-medium uppercase tracking-wider">CNPJ Root</p>
                <p className="text-slate-200 font-mono">{tenant.cnpjRoot ?? "Não cadastrado"}</p>
              </div>
              <div className="space-y-1">
                <p className="text-xs text-slate-500 font-medium uppercase tracking-wider">E-mail de Cobrança</p>
                <p className="text-slate-200">{tenant.billingEmail ?? "Não cadastrado"}</p>
              </div>
              <div className="space-y-1">
                <p className="text-xs text-slate-500 font-medium uppercase tracking-wider">Subdomínio (Slug)</p>
                <p className="text-slate-200 font-mono">{tenant.domainSlug ?? "N/A"}</p>
              </div>
              <div className="space-y-1">
                <p className="text-xs text-slate-500 font-medium uppercase tracking-wider">Data de Cadastro</p>
                <p className="text-slate-200">{new Date(tenant.createdAt).toLocaleDateString("pt-BR")} às {new Date(tenant.createdAt).toLocaleTimeString("pt-BR")}</p>
              </div>
            </div>
          </div>

          {/* Card de Controle de Acesso ERP (Bloqueio / Reativação) */}
          <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-6">
            <h2 className="text-lg font-bold text-slate-250 border-b border-slate-850 pb-3 flex items-center gap-2">
              <ShieldAlert size={18} className="text-slate-450" />
              <span>Controle de Acesso Operacional</span>
            </h2>
            <p className="text-xs text-slate-400">
              Gerencie a liberação de uso da ótica no ERP. Bloqueios ou suspensões interrompem imediatamente o acesso de todas as filiais e operadores às APIs do sistema.
            </p>

            <div className="flex flex-wrap gap-4 pt-2">
              {isAccessBlocked ? (
                <button
                  onClick={() => handleOpenStatusModal("active")}
                  className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-slate-950 font-bold text-xs rounded-lg transition-colors"
                >
                  <Unlock size={14} />
                  <span>Reativar Acesso Real</span>
                </button>
              ) : (
                <>
                  <button
                    onClick={() => handleOpenStatusModal("blocked")}
                    className="inline-flex items-center gap-2 px-4 py-2 bg-red-950/40 hover:bg-red-900/40 border border-red-500/30 text-red-400 font-bold text-xs rounded-lg transition-colors"
                  >
                    <Lock size={14} />
                    <span>Bloquear por Inadimplência</span>
                  </button>
                  <button
                    onClick={() => handleOpenStatusModal("suspended")}
                    className="inline-flex items-center gap-2 px-4 py-2 bg-amber-950/40 hover:bg-amber-900/40 border border-amber-500/30 text-amber-400 font-bold text-xs rounded-lg transition-colors"
                  >
                    <AlertTriangle size={14} />
                    <span>Suspender Acesso (Administrativo)</span>
                  </button>
                </>
              )}
            </div>
          </div>

          {/* Histórico de Auditoria */}
          <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-6">
            <h2 className="text-lg font-bold text-slate-250 border-b border-slate-850 pb-3 flex items-center gap-2">
              <History size={18} className="text-slate-450" />
              <span>Histórico de Auditoria do Tenant</span>
            </h2>
            <div className="space-y-4">
              {tenant.recentAuditLogs && tenant.recentAuditLogs.length > 0 ? (
                <div className="divide-y divide-slate-850">
                  {tenant.recentAuditLogs.map((log) => {
                    let logDetail = log.action;
                    if (log.metadata) {
                      try {
                        const meta = JSON.parse(log.metadata);
                        if (meta.Reason) logDetail += ` - Motivo: ${meta.Reason}`;
                      } catch {}
                    }
                    return (
                      <div key={log.id} className="py-3 flex flex-col sm:flex-row sm:items-center sm:justify-between text-xs gap-2">
                        <div className="space-y-1">
                          <p className="font-semibold text-slate-200 uppercase">{log.action.replace(/_/g, " ")}</p>
                          <p className="text-slate-400">{logDetail}</p>
                          <p className="text-slate-500 font-mono">IP: {log.ipAddress ?? "N/A"}</p>
                        </div>
                        <span className="text-slate-500 font-mono text-[10px]">
                          {new Date(log.occurredAt).toLocaleString("pt-BR")}
                        </span>
                      </div>
                    );
                  })}
                </div>
              ) : (
                <p className="text-xs text-slate-500 text-center py-6">Nenhuma ação recente registrada para este tenant.</p>
              )}
            </div>
          </div>
        </div>

        {/* Lado Direito: Assinatura e Faturamento */}
        <div className="space-y-8">
          <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-6">
            <h2 className="text-lg font-bold text-slate-250 border-b border-slate-850 pb-3 flex items-center gap-2">
              <Calendar size={18} className="text-slate-450" />
              <span>Assinatura & Faturamento</span>
            </h2>
            <div className="space-y-4 text-sm">
              <div className="flex justify-between py-1 border-b border-slate-850">
                <span className="text-slate-400">Plano Contratado</span>
                <span className="text-slate-200 font-semibold">{tenant.subscriptionPlanName ?? "Sem Plano Ativo"}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-850">
                <span className="text-slate-400">Status Financeiro</span>
                <span className="text-slate-200 capitalize">{tenant.subscriptionStatus ?? "N/A"}</span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-850">
                <span className="text-slate-400">Próximo Vencimento</span>
                <span className="text-slate-200">
                  {tenant.nextBillingAt ? new Date(tenant.nextBillingAt).toLocaleDateString("pt-BR") : "N/A"}
                </span>
              </div>
              <div className="flex justify-between py-1 border-b border-slate-850">
                <span className="text-slate-400">Filiais Vinculadas</span>
                <span className="text-slate-200 font-bold">{tenant.branchesCount} filiais</span>
              </div>
              {tenant.trialEndsAt && (
                <div className="flex justify-between py-1">
                  <span className="text-slate-400">Término do Trial</span>
                  <span className="text-cyan-400 font-medium">
                    {new Date(tenant.trialEndsAt).toLocaleDateString("pt-BR")}
                  </span>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Modal de Confirmação de Alteração de Status (Confirmação Explícita) */}
      {showStatusModal && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 w-full max-w-lg rounded-2xl overflow-hidden shadow-2xl animate-in zoom-in-95 duration-200">
            <div className="p-6 border-b border-slate-850 bg-slate-900/50">
              <h3 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                <AlertTriangle className={targetStatus === "active" ? "text-emerald-400" : "text-red-400"} size={20} />
                <span>Confirmar Alteração de Acesso</span>
              </h3>
              <p className="text-xs text-slate-400 mt-2">
                Esta ação altera imediatamente o acesso do tenant <strong>{tenant.name}</strong> ao ERP ÓticaSaaS.
              </p>
            </div>
            
            <form onSubmit={handleUpdateStatusSubmit}>
              <div className="p-6 space-y-4">
                <div className="p-4 bg-slate-950 rounded-xl text-xs space-y-2 text-slate-300">
                  <p><strong>Ação Solicitada:</strong> Alterar status para <span className="font-bold uppercase text-cyan-400">{getStatusLabel(targetStatus, "")}</span></p>
                  <p><strong>Impacto:</strong> {targetStatus === "active" ? "Todas as filiais e operadores voltam a acessar o sistema instantaneamente." : "Todos os operadores serão impedidos de usar o ERP imediatamente, recebendo aviso de bloqueio na tela."}</p>
                </div>

                {actionError && (
                  <div className="p-3 border border-red-500/20 bg-red-950/20 text-red-400 rounded-lg flex items-center gap-2 text-xs">
                    <AlertCircle size={14} />
                    <p className="font-medium">{actionError}</p>
                  </div>
                )}

                <div className="space-y-1.5">
                  <label className="text-xs font-bold text-slate-400 uppercase tracking-wider">Justificativa da Ação (Obrigatório)</label>
                  <textarea
                    rows={3}
                    placeholder="Descreva detalhadamente o motivo deste bloqueio, suspensão ou reativação..."
                    value={reason}
                    onChange={(e) => setReason(e.target.value)}
                    className="w-full text-sm p-3 bg-slate-950 border border-slate-800 rounded-lg text-slate-200 focus:outline-none focus:border-cyan-500/50 transition-colors placeholder-slate-600"
                    required
                  />
                </div>
              </div>

              <div className="p-6 bg-slate-900/50 border-t border-slate-850 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setShowStatusModal(false)}
                  disabled={actionLoading}
                  className="px-4 py-2 text-xs font-semibold text-slate-400 hover:text-slate-200 transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={actionLoading}
                  className={`px-4 py-2 text-xs font-bold rounded-lg transition-colors text-slate-950 ${
                    targetStatus === "active" 
                      ? "bg-emerald-500 hover:bg-emerald-450" 
                      : "bg-red-500 hover:bg-red-450"
                  }`}
                >
                  {actionLoading ? "Processando..." : "Confirmar Alteração Real"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
