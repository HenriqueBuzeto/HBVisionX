"use client";

import React, { useState, useEffect } from "react";
import {
  DollarSign,
  Search,
  Filter,
  ArrowLeft,
  ChevronLeft,
  ChevronRight,
  Plus,
  Trash2,
  CheckCircle,
  Percent,
  Calendar,
  AlertCircle,
  Link as LinkIcon,
  Ticket,
  Sparkles
} from "lucide-react";
import Link from "next/link";
import SupervisorAuthModal from "@/components/admin-saas/SupervisorAuthModal";

interface Invoice {
  id: string;
  invoiceNumber: string;
  tenantId: string;
  tenantName: string;
  amount: number;
  status: string;
  dueDate: string;
  issueDate: string;
  paidAt: string | null;
  competence: string;
  boletoUrl: string | null;
  paymentLinkUrl: string | null;
  branchName?: string | null;
  legalEntityCnpj?: string | null;
  planCode?: string | null;
  appliedCouponCode?: string | null;
  discountAmount?: number | null;
  originalAmount?: number | null;
}

interface PagedResult {
  items: Invoice[];
  totalItems: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export default function SaaSInvoicesGrid() {
  const [data, setData] = useState<PagedResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);

  // Challenge modal state
  const [challengeOpen, setChallengeOpen] = useState(false);
  const [challengeAction, setChallengeAction] = useState<"settle" | "cancel" | "discount" | "change-due" | null>(null);
  const [targetInvoice, setTargetInvoice] = useState<Invoice | null>(null);
  const [challengeTitle, setChallengeTitle] = useState("");
  const [challengeDescription, setChallengeDescription] = useState("");
  const [customPayload, setCustomPayload] = useState<any>({});

  // Create invoice modal state
  const [createOpen, setCreateOpen] = useState(false);
  const [createTenantId, setCreateTenantId] = useState("");
  const [createAmount, setCreateAmount] = useState("");
  const [createDueDate, setCreateDueDate] = useState("");
  const [createCompetence, setCreateCompetence] = useState("");
  const [createError, setCreateError] = useState("");
  const [createSuccess, setCreateSuccess] = useState("");

  // Coupon application modal state
  const [couponModalOpen, setCouponModalOpen] = useState(false);
  const [couponInvoice, setCouponInvoice] = useState<Invoice | null>(null);
  const [couponCode, setCouponCode] = useState("");
  const [couponSubmitting, setCouponSubmitting] = useState(false);
  const [couponError, setCouponError] = useState("");
  const [couponSuccess, setCouponSuccess] = useState("");

  async function fetchInvoices() {
    setLoading(true);
    setError("");
    try {
      const token = localStorage.getItem("admin_token");
      let url = `/api/admin-saas/billing/invoices?page=${page}&pageSize=10`;
      if (search) url += `&search=${encodeURIComponent(search)}`;
      if (statusFilter) url += `&status=${encodeURIComponent(statusFilter)}`;

      const res = await fetch(url, {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (!res.ok) {
        const errJson = await res.json().catch(() => null);
        throw new Error(errJson?.message || errJson?.error || `Erro ao carregar cobranças (HTTP ${res.status}).`);
      }
      const resData = await res.json();
      setData(resData);
    } catch (err: any) {
      setError(err.message || "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    fetchInvoices();
  }, [page, statusFilter]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchInvoices();
  };

  const getStatusBadge = (status: string) => {
    const s = status.toLowerCase();
    if (s === "paid") {
      return "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20";
    }
    if (s === "open" || s === "pending") {
      return "bg-cyan-500/10 text-cyan-400 border border-cyan-500/20";
    }
    if (s === "voided" || s === "cancelled") {
      return "bg-slate-800 text-slate-400 border border-slate-700";
    }
    return "bg-amber-500/10 text-amber-400 border border-amber-500/20";
  };

  // Open Challenge Modals
  const triggerSettle = (inv: Invoice) => {
    setTargetInvoice(inv);
    setChallengeAction("settle");
    setChallengeTitle("Baixa Manual de Cobrança");
    setChallengeDescription(`Esta ação dará baixa manual de faturamento na cobrança ${inv.invoiceNumber} no valor de R$ ${inv.amount.toFixed(2)}.`);
    setChallengeOpen(true);
  };

  const triggerCancel = (inv: Invoice) => {
    setTargetInvoice(inv);
    setChallengeAction("cancel");
    setChallengeTitle("Cancelamento de Cobrança");
    setChallengeDescription(`Esta ação irá cancelar permanentemente a cobrança ${inv.invoiceNumber}. Esta operação não pode ser desfeita.`);
    setChallengeOpen(true);
  };

  const triggerDiscount = (inv: Invoice) => {
    const amountStr = prompt("Informe o valor do desconto (R$):");
    if (!amountStr) return;
    const amount = parseFloat(amountStr);
    if (isNaN(amount) || amount <= 0 || amount > inv.amount) {
      alert("Valor de desconto inválido.");
      return;
    }
    setTargetInvoice(inv);
    setChallengeAction("discount");
    setCustomPayload({ discountAmount: amount });
    setChallengeTitle("Aplicação de Desconto");
    setChallengeDescription(`Esta ação aplicará um desconto de R$ ${amount.toFixed(2)} na cobrança ${inv.invoiceNumber}. Novo valor será R$ ${(inv.amount - amount).toFixed(2)}.`);
    setChallengeOpen(true);
  };

  const triggerChangeDue = (inv: Invoice) => {
    const newDueStr = prompt("Informe o novo vencimento (AAAA-MM-DD):");
    if (!newDueStr) return;
    setTargetInvoice(inv);
    setChallengeAction("change-due");
    setCustomPayload({ newDueDate: newDueStr });
    setChallengeTitle("Alterar Data de Vencimento");
    setChallengeDescription(`Esta ação alterará a data de vencimento da cobrança ${inv.invoiceNumber} para ${newDueStr}.`);
    setChallengeOpen(true);
  };

  const triggerApplyCoupon = (inv: Invoice) => {
    setCouponInvoice(inv);
    setCouponCode("");
    setCouponError("");
    setCouponSuccess("");
    setCouponModalOpen(true);
  };

  const handleApplyCouponSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!couponInvoice || !couponCode.trim()) return;

    setCouponSubmitting(true);
    setCouponError("");
    setCouponSuccess("");

    try {
      const res = await fetch("/api/admin-saas/coupons/apply-to-invoice", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          invoiceId: couponInvoice.id,
          couponCode: couponCode.trim().toUpperCase()
        })
      });

      const data = await res.json();
      if (!res.ok) {
        throw new Error(data.message || "Erro ao aplicar cupom.");
      }

      setCouponSuccess(`Cupom ${couponCode.toUpperCase()} aplicado com sucesso! Desconto: R$ ${data.discountAmount?.toFixed(2)} | Novo Total: R$ ${data.finalAmount?.toFixed(2)}`);
      setTimeout(() => {
        setCouponModalOpen(false);
        fetchInvoices();
      }, 1500);
    } catch (err: any) {
      setCouponError(err.message || "Erro de conexão ao aplicar cupom.");
    } finally {
      setCouponSubmitting(false);
    }
  };

  // Challenge confirmation callback
  const handleChallengeConfirm = async (creds: { email: string; pass: string; reason: string }) => {
    if (!targetInvoice || !challengeAction) return;
    const token = localStorage.getItem("admin_token");
    let url = `/api/admin-saas/billing/invoices/${targetInvoice.id}/`;

    let payload: any = {
      supervisorEmail: creds.email,
      supervisorPassword: creds.pass,
      reason: creds.reason
    };

    if (challengeAction === "settle") url += "settle";
    if (challengeAction === "cancel") url += "cancel";
    if (challengeAction === "discount") {
      url += "discount";
      payload.discountAmount = customPayload.discountAmount;
    }
    if (challengeAction === "change-due") {
      url += "change-due";
      payload.newDueDate = customPayload.newDueDate;
    }

    const res = await fetch(url, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        "Authorization": `Bearer ${token}`
      },
      body: JSON.stringify(payload)
    });

    if (!res.ok) {
      const data = await res.json().catch(() => null);
      throw new Error(data?.message || "Erro no Supervisor Challenge.");
    }

    setChallengeOpen(false);
    setChallengeAction(null);
    setTargetInvoice(null);
    fetchInvoices();
  };

  // Create invoice handler
  const handleCreateInvoice = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreateError("");
    setCreateSuccess("");
    if (!createTenantId || !createAmount || !createDueDate || !createCompetence) {
      setCreateError("Preencha todos os campos obrigatórios.");
      return;
    }

    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/billing/invoices", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          tenantId: createTenantId,
          amount: parseFloat(createAmount),
          dueDate: createDueDate,
          competence: createCompetence
        })
      });

      if (!res.ok) {
        const body = await res.json().catch(() => null);
        throw new Error(body?.message || "Falha ao gerar cobrança.");
      }

      setCreateSuccess("Cobrança gerada com sucesso no gateway!");
      setCreateTenantId("");
      setCreateAmount("");
      setCreateDueDate("");
      setCreateCompetence("");
      setTimeout(() => {
        setCreateOpen(false);
        setCreateSuccess("");
        fetchInvoices();
      }, 1500);
    } catch (err: any) {
      setCreateError(err.message || "Erro de conexão.");
    }
  };

  return (
    <div className="flex-1 p-6 md:p-8 bg-slate-950 space-y-6 overflow-y-auto">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div className="space-y-1">
          <Link href="/adminhbvisionx/finance" className="text-xs text-slate-500 hover:text-slate-300 flex items-center gap-1">
            <ArrowLeft size={12} /> Voltar ao Painel Financeiro
          </Link>
          <h1 className="text-xl font-bold tracking-tight text-slate-100 flex items-center gap-2">
            Grid de Cobranças HBVision X
          </h1>
        </div>

        <button
          onClick={() => setCreateOpen(true)}
          className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 rounded-lg text-sm font-semibold flex items-center gap-2 shadow-lg shadow-cyan-500/10 transition-all self-start sm:self-center"
        >
          <Plus size={16} />
          Emitir Cobrança
        </button>
      </div>

      {/* Filters bar */}
      <div className="bg-slate-900 border border-slate-800 p-4 rounded-xl shadow-lg">
        <form onSubmit={handleSearchSubmit} className="flex flex-col md:flex-row gap-4 items-center justify-between">
          <div className="relative w-full md:max-w-md">
            <Search className="absolute left-3.5 top-3.5 text-slate-500" size={16} />
            <input
              type="text"
              placeholder="Buscar por fatura, cliente..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="w-full bg-slate-950 border border-slate-800 focus:border-cyan-500 focus:outline-none rounded-lg pl-10 pr-4 py-2.5 text-sm text-slate-300 placeholder-slate-500 transition-colors"
            />
          </div>

          <div className="flex w-full md:w-auto gap-3">
            <select
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              className="bg-slate-950 border border-slate-800 focus:border-cyan-500 focus:outline-none rounded-lg px-4 py-2.5 text-sm text-slate-300 transition-colors"
            >
              <option value="">Todos os status</option>
              <option value="open">Abertas</option>
              <option value="paid">Pagas</option>
              <option value="voided">Canceladas</option>
              <option value="overdue">Vencidas</option>
            </select>
          </div>
        </form>
      </div>

      {/* Grid */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-xl">
        {loading ? (
          <div className="p-12 text-center text-slate-400">Carregando grid...</div>
        ) : error ? (
          <div className="p-12 text-center text-red-400">{error}</div>
        ) : !data || data.items.length === 0 ? (
          <div className="p-12 text-center text-slate-500">Nenhuma cobrança encontrada.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-800 bg-slate-950/40 text-slate-400 font-medium">
                  <th className="p-4">Fatura</th>
                  <th className="p-4">Empresa</th>
                  <th className="p-4">Competência</th>
                  <th className="p-4">Vencimento</th>
                  <th className="p-4">Valor</th>
                  <th className="p-4">Status</th>
                  <th className="p-4">Ações Financeiras</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-850">
                {data.items.map((inv) => (
                  <tr key={inv.id} className="hover:bg-slate-950/20 text-slate-300">
                    <td className="p-4 font-mono font-semibold text-slate-100">{inv.invoiceNumber}</td>
                    <td className="p-4">
                      <div className="flex flex-col gap-0.5">
                        <div className="flex items-center gap-1.5">
                          <span className="font-semibold text-slate-100">{inv.tenantName}</span>
                          {inv.planCode && (
                            <span className="text-[9px] uppercase px-1 py-0.2 rounded font-bold bg-purple-950 text-purple-300 border border-purple-800">
                              {inv.planCode}
                            </span>
                          )}
                          {inv.appliedCouponCode && (
                            <span className="text-[9px] uppercase px-1.5 py-0.5 rounded font-bold bg-indigo-950 text-indigo-300 border border-indigo-700/60 flex items-center gap-1">
                              <Ticket size={10} /> {inv.appliedCouponCode}
                            </span>
                          )}
                        </div>
                        {(inv.branchName || inv.legalEntityCnpj) && (
                          <span className="text-[11px] text-slate-400">
                            {inv.branchName ? `Loja: ${inv.branchName}` : ""} 
                            {inv.legalEntityCnpj ? ` • CNPJ: ${inv.legalEntityCnpj}` : ""}
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="p-4">{inv.competence}</td>
                    <td className="p-4">{new Date(inv.dueDate).toLocaleDateString("pt-BR")}</td>
                    <td className="p-4 font-semibold text-slate-100">
                      <div>R$ {inv.amount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</div>
                      {inv.discountAmount && inv.discountAmount > 0 && (
                        <div className="text-[10px] text-emerald-400 font-normal">
                          (-R$ {inv.discountAmount.toFixed(2)})
                        </div>
                      )}
                    </td>
                    <td className="p-4">
                      <span className={`px-2.5 py-0.5 rounded text-[10px] font-semibold ${getStatusBadge(inv.status)}`}>
                        {inv.status.toUpperCase()}
                      </span>
                    </td>
                    <td className="p-4 flex flex-wrap gap-2">
                      {inv.status !== "paid" && (
                        <>
                          <button
                            onClick={() => triggerSettle(inv)}
                            className="px-2 py-1 bg-emerald-500/10 hover:bg-emerald-500/20 text-emerald-400 rounded flex items-center gap-1 transition-colors font-semibold"
                            title="Baixar Manual"
                          >
                            <CheckCircle size={12} /> Baixar
                          </button>
                          <button
                            onClick={() => triggerApplyCoupon(inv)}
                            className="px-2 py-1 bg-indigo-500/10 hover:bg-indigo-500/20 text-indigo-400 rounded flex items-center gap-1 transition-colors font-semibold border border-indigo-500/20"
                            title="Inserir Cupom de Desconto"
                          >
                            <Ticket size={12} /> Cupom
                          </button>
                          <button
                            onClick={() => triggerDiscount(inv)}
                            className="px-2 py-1 bg-cyan-500/10 hover:bg-cyan-500/20 text-cyan-400 rounded flex items-center gap-1 transition-colors font-semibold"
                            title="Aplicar Desconto"
                          >
                            <Percent size={12} /> Desconto
                          </button>
                          <button
                            onClick={() => triggerChangeDue(inv)}
                            className="px-2 py-1 bg-purple-500/10 hover:bg-purple-500/20 text-purple-400 rounded flex items-center gap-1 transition-colors font-semibold"
                            title="Alterar Vencimento"
                          >
                            <Calendar size={12} /> Vencimento
                          </button>
                          <button
                            onClick={() => triggerCancel(inv)}
                            className="px-2 py-1 bg-red-500/10 hover:bg-red-500/20 text-red-400 rounded flex items-center gap-1 transition-colors font-semibold"
                            title="Cancelar Cobrança"
                          >
                            <Trash2 size={12} /> Cancelar
                          </button>
                        </>
                      )}
                      {inv.paymentLinkUrl && (
                        <a
                          href={inv.paymentLinkUrl}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="px-2 py-1 bg-slate-800 hover:bg-slate-700 text-slate-300 rounded flex items-center gap-1 transition-colors font-semibold"
                        >
                          <LinkIcon size={12} /> Link
                        </a>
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

      {/* Supervisor Challenge Modal */}
      <SupervisorAuthModal
        isOpen={challengeOpen}
        onClose={() => {
          setChallengeOpen(false);
          setChallengeAction(null);
          setTargetInvoice(null);
        }}
        onConfirm={handleChallengeConfirm}
        actionTitle={challengeTitle}
        description={challengeDescription}
      />

      {/* Emit Invoice Modal */}
      {createOpen && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-xl max-w-md w-full overflow-hidden shadow-2xl">
            <div className="flex justify-between items-center px-6 py-4 border-b border-slate-800">
              <span className="font-semibold text-slate-100">Emitir Nova Cobrança SaaS</span>
              <button onClick={() => setCreateOpen(false)} className="text-slate-400 hover:text-slate-100">X</button>
            </div>

            <form onSubmit={handleCreateInvoice} className="p-6 space-y-4">
              {createError && <div className="text-xs text-red-400 bg-red-500/10 p-3 rounded">{createError}</div>}
              {createSuccess && <div className="text-xs text-emerald-400 bg-emerald-500/10 p-3 rounded">{createSuccess}</div>}

              <div>
                <label className="block text-xs text-slate-400 mb-1">ID do Tenant / Empresa</label>
                <input
                  type="text"
                  placeholder="Guid da empresa"
                  value={createTenantId}
                  onChange={(e) => setCreateTenantId(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div>
                <label className="block text-xs text-slate-400 mb-1">Valor da Assinatura (R$)</label>
                <input
                  type="number"
                  placeholder="299.90"
                  value={createAmount}
                  onChange={(e) => setCreateAmount(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div>
                <label className="block text-xs text-slate-400 mb-1">Competência (ex: 06/2026)</label>
                <input
                  type="text"
                  placeholder="MM/AAAA"
                  value={createCompetence}
                  onChange={(e) => setCreateCompetence(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div>
                <label className="block text-xs text-slate-400 mb-1">Data de Vencimento</label>
                <input
                  type="date"
                  value={createDueDate}
                  onChange={(e) => setCreateDueDate(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded px-3 py-2 text-sm text-slate-200"
                  required
                />
              </div>

              <div className="flex gap-3 justify-end pt-2">
                <button
                  type="button"
                  onClick={() => setCreateOpen(false)}
                  className="px-4 py-2 border border-slate-850 hover:bg-slate-800 rounded text-sm text-slate-400"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 text-slate-950 rounded text-sm font-semibold"
                >
                  Confirmar Emissão
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL INSERIR CUPOM */}
      {couponModalOpen && couponInvoice && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-sm">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-5 animate-in fade-in zoom-in-95 duration-150">
            <div className="flex items-center justify-between pb-3 border-b border-slate-800">
              <div className="flex items-center gap-2">
                <div className="p-2 bg-indigo-500/10 border border-indigo-500/20 rounded-lg text-indigo-400">
                  <Ticket className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-white">Aplicar Cupom de Desconto</h3>
                  <p className="text-xs text-slate-400">Cobrança #{couponInvoice.invoiceNumber}</p>
                </div>
              </div>
              <button
                onClick={() => setCouponModalOpen(false)}
                className="text-slate-400 hover:text-white p-1 rounded-lg"
              >
                ✕
              </button>
            </div>

            <div className="bg-slate-950/70 p-3 rounded-xl border border-slate-800/80 text-xs text-slate-300 space-y-1">
              <div className="flex justify-between">
                <span className="text-slate-400">Cliente:</span>
                <span className="font-semibold text-white">{couponInvoice.tenantName}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-slate-400">Valor Base da Cobrança:</span>
                <span className="font-mono font-semibold text-indigo-300">
                  R$ {couponInvoice.amount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </span>
              </div>
              {couponInvoice.appliedCouponCode && (
                <div className="flex justify-between pt-1 border-t border-slate-800 text-amber-400">
                  <span>Cupom Atual:</span>
                  <span className="font-mono font-bold">{couponInvoice.appliedCouponCode}</span>
                </div>
              )}
            </div>

            {couponError && (
              <div className="p-3 bg-red-950/40 border border-red-800/40 rounded-xl text-red-300 text-xs flex items-center gap-2">
                <AlertCircle className="w-4 h-4 shrink-0" />
                <span>{couponError}</span>
              </div>
            )}

            {couponSuccess && (
              <div className="p-3 bg-emerald-950/40 border border-emerald-800/40 rounded-xl text-emerald-300 text-xs flex items-center gap-2">
                <CheckCircle className="w-4 h-4 shrink-0" />
                <span>{couponSuccess}</span>
              </div>
            )}

            <form onSubmit={handleApplyCouponSubmit} className="space-y-4">
              <div>
                <label className="block text-xs font-semibold text-slate-300 mb-1">
                  Código do Cupom
                </label>
                <div className="relative">
                  <input
                    type="text"
                    required
                    placeholder="DIGITE O CUPOM (EX: PROMO100)"
                    value={couponCode}
                    onChange={(e) => setCouponCode(e.target.value.toUpperCase())}
                    className="w-full px-3 py-2 bg-slate-950/70 border border-slate-800 rounded-xl text-sm font-mono font-bold text-indigo-400 focus:outline-none focus:border-indigo-500 uppercase tracking-wider"
                  />
                </div>
                <p className="text-[11px] text-slate-500 mt-1">
                  O sistema calculará automaticamente o desconto percentual ou fixo e registrará a auditoria.
                </p>
              </div>

              <div className="pt-3 border-t border-slate-800 flex items-center justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setCouponModalOpen(false)}
                  className="px-4 py-2 bg-slate-800 hover:bg-slate-700 text-slate-300 text-sm font-medium rounded-xl transition"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={couponSubmitting || !couponCode.trim()}
                  className="px-5 py-2 bg-indigo-600 hover:bg-indigo-500 text-white text-sm font-semibold rounded-xl shadow-lg shadow-indigo-600/30 transition disabled:opacity-50 flex items-center gap-2"
                >
                  {couponSubmitting ? (
                    <span>Validando e Aplicando...</span>
                  ) : (
                    <>
                      <Sparkles className="w-4 h-4" />
                      <span>Aplicar Cupom</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
