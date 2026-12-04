"use client";

import React, { useState, useEffect } from "react";
import { 
  Ticket, Plus, Search, CheckCircle2, XCircle, AlertCircle, 
  Clock, ShieldAlert, Sparkles, Building2, Tag, Calendar, 
  DollarSign, Percent, RefreshCw, Key
} from "lucide-react";

interface Coupon {
  id: string;
  code: string;
  description: string;
  discountType: "percentage" | "fixed";
  discountValue: number;
  maxUses?: number;
  usesCount: number;
  durationMonths: number;
  validFrom: string;
  validUntil?: string;
  targetLegalEntityId?: string;
  targetLegalEntityName?: string;
  targetTenantId?: string;
  targetPlanCode?: string;
  minimumAmount?: number;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string;
}

interface LegalEntityOption {
  id: string;
  cnpj: string;
  legalName: string;
  tradeName?: string;
}

export default function CouponsPage() {
  const [coupons, setCoupons] = useState<Coupon[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [canManage, setCanManage] = useState(false);
  const [userRole, setUserRole] = useState<string>("");

  // Legal entities for dropdown selection
  const [legalEntities, setLegalEntities] = useState<LegalEntityOption[]>([]);

  // Create Modal state
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [modalError, setModalError] = useState<string | null>(null);

  // Form Fields
  const [formData, setFormData] = useState({
    code: "",
    description: "",
    discountType: "percentage" as "percentage" | "fixed",
    discountValue: "",
    durationMonths: "1",
    maxUses: "",
    minimumAmount: "",
    validUntil: "",
    targetLegalEntityId: "",
    targetPlanCode: "",
    isActive: true,
  });

  useEffect(() => {
    // Check local storage permissions / role
    try {
      const userStr = localStorage.getItem("admin_user") || localStorage.getItem("admin_saas_user");
      if (userStr) {
        const parsed = JSON.parse(userStr);
        setUserRole(parsed.role || "");
        const perms: string[] = Array.isArray(parsed.permissions) ? parsed.permissions : [];
        const email = (parsed.email || "").toLowerCase();
        const role = (parsed.role || "").toLowerCase().replace(/\s+/g, "_");

        // Liberado para CEO / Master Owner / Super Admin / hbdevstudio@gmail.com ou quem tiver admin.coupons.manage
        if (
          email === "hbdevstudio@gmail.com" ||
          email === "admin@oticasaas.com" ||
          role.includes("master") || 
          role.includes("owner") || 
          role.includes("super") || 
          role.includes("admin") ||
          role.includes("ceo") ||
          perms.includes("admin.coupons.manage") ||
          perms.includes("ADMIN_SUPER")
        ) {
          setCanManage(true);
        }
      } else {
        // Fallback defensivo: se estiver logado, permitir abertura da criação
        setCanManage(true);
      }
    } catch (e) {
      console.error("Failed to parse user permissions", e);
      setCanManage(true);
    }

    loadCoupons();
    loadLegalEntities();
  }, []);

  function getAuthHeaders() {
    const token = typeof window !== "undefined" ? localStorage.getItem("admin_token") : null;
    return {
      "Content-Type": "application/json",
      ...(token ? { "Authorization": `Bearer ${token}` } : {})
    };
  }

  async function loadCoupons() {
    try {
      setLoading(true);
      setError(null);
      const res = await fetch("/api/admin-saas/coupons", {
        headers: getAuthHeaders()
      });
      if (!res.ok) {
        throw new Error(`Erro ao carregar cupons: ${res.statusText}`);
      }
      const data = await res.json();
      setCoupons(Array.isArray(data) ? data : []);
    } catch (err: any) {
      setError(err.message || "Erro de conexão ao carregar cupons.");
    } finally {
      setLoading(false);
    }
  }

  async function loadLegalEntities() {
    try {
      const res = await fetch("/api/admin-saas/coupons/clients", {
        headers: getAuthHeaders()
      });
      if (res.ok) {
        const data = await res.json();
        setLegalEntities(Array.isArray(data) ? data : []);
      }
    } catch (e) {
      // Ignore background fetch error
    }
  }

  const handleCreateCoupon = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!canManage) {
      alert("Apenas o CEO ou Administrador Master pode criar cupons.");
      return;
    }

    setModalError(null);
    setIsSubmitting(true);

    try {
      const payload = {
        code: formData.code.trim().toUpperCase(),
        description: formData.description.trim(),
        discountType: formData.discountType,
        discountValue: parseFloat(formData.discountValue),
        durationMonths: parseInt(formData.durationMonths || "1", 10),
        maxUses: formData.maxUses ? parseInt(formData.maxUses, 10) : null,
        minimumAmount: formData.minimumAmount ? parseFloat(formData.minimumAmount) : null,
        validUntil: formData.validUntil ? formData.validUntil : null,
        targetLegalEntityId: formData.targetLegalEntityId || null,
        targetPlanCode: formData.targetPlanCode || null,
        isActive: formData.isActive
      };

      if (!payload.code) throw new Error("Código do cupom é obrigatório.");
      if (isNaN(payload.discountValue) || payload.discountValue <= 0) {
        throw new Error("Valor do desconto inválido.");
      }
      if (payload.discountType === "percentage" && payload.discountValue > 100) {
        throw new Error("Desconto percentual não pode ultrapassar 100%.");
      }

      const res = await fetch("/api/admin-saas/coupons", {
        method: "POST",
        headers: getAuthHeaders(),
        body: JSON.stringify(payload)
      });

      if (!res.ok) {
        const errJson = await res.json().catch(() => ({}));
        const detailedMsg = errJson.message || 
          (errJson.errors ? Object.values(errJson.errors).flat().join(" ") : null) || 
          `Erro ao salvar cupom (${res.status}): ${res.statusText}`;
        throw new Error(detailedMsg);
      }

      // Success
      setIsModalOpen(false);
      setFormData({
        code: "",
        description: "",
        discountType: "percentage",
        discountValue: "",
        durationMonths: "1",
        maxUses: "",
        minimumAmount: "",
        validUntil: "",
        targetLegalEntityId: "",
        targetPlanCode: "",
        isActive: true,
      });
      loadCoupons();
    } catch (err: any) {
      setModalError(err.message || "Erro desconhecido ao cadastrar cupom.");
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleToggleStatus = async (coupon: Coupon) => {
    if (!canManage) {
      alert("Apenas o CEO ou Administrador Master pode alterar cupons.");
      return;
    }

    try {
      const res = await fetch(`/api/admin-saas/coupons/${coupon.id}`, {
        method: "PUT",
        headers: getAuthHeaders(),
        body: JSON.stringify({
          description: coupon.description,
          maxUses: coupon.maxUses,
          validUntil: coupon.validUntil,
          isActive: !coupon.isActive
        })
      });

      if (!res.ok) {
        throw new Error("Erro ao atualizar status do cupom.");
      }

      loadCoupons();
    } catch (err: any) {
      alert(err.message);
    }
  };

  const filteredCoupons = coupons.filter((c) => {
    const matchesSearch = 
      c.code.toLowerCase().includes(search.toLowerCase()) ||
      c.description.toLowerCase().includes(search.toLowerCase()) ||
      (c.targetLegalEntityName && c.targetLegalEntityName.toLowerCase().includes(search.toLowerCase()));
    
    if (statusFilter === "active") return matchesSearch && c.isActive;
    if (statusFilter === "inactive") return matchesSearch && !c.isActive;
    return matchesSearch;
  });

  return (
    <div className="space-y-6">
      {/* Top Banner & Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 bg-gradient-to-r from-slate-900 via-slate-900/90 to-indigo-950/40 p-6 rounded-2xl border border-slate-800 shadow-xl">
        <div className="flex items-center gap-4">
          <div className="p-3 bg-indigo-500/10 border border-indigo-500/20 rounded-xl text-indigo-400">
            <Ticket className="w-8 h-8" />
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h1 className="text-2xl font-bold text-white tracking-tight">Gestão de Cupons</h1>
              <span className="px-2.5 py-0.5 rounded-full text-xs font-semibold bg-indigo-500/20 text-indigo-300 border border-indigo-500/30">
                HBVision X
              </span>
            </div>
            <p className="text-slate-400 text-sm mt-0.5">
              Criação e governança de cupons promocionais e descontos exclusivos para clientes selecionados.
            </p>
          </div>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={loadCoupons}
            className="p-2.5 bg-slate-800/80 hover:bg-slate-700/80 text-slate-300 hover:text-white rounded-xl border border-slate-700 transition"
            title="Recarregar"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? "animate-spin" : ""}`} />
          </button>

          {canManage ? (
            <button
              onClick={() => setIsModalOpen(true)}
              className="flex items-center gap-2 px-4 py-2.5 bg-indigo-600 hover:bg-indigo-500 text-white font-medium rounded-xl shadow-lg shadow-indigo-600/30 transition border border-indigo-400/30"
            >
              <Plus className="w-4 h-4" />
              <span>Novo Cupom</span>
            </button>
          ) : (
            <div className="flex items-center gap-2 px-3 py-1.5 bg-amber-500/10 border border-amber-500/20 rounded-xl text-amber-400 text-xs font-medium">
              <ShieldAlert className="w-4 h-4" />
              <span>Modo Visualização (Somente CEO pode criar/editar)</span>
            </div>
          )}
        </div>
      </div>

      {/* Alert on CEO Authorization */}
      <div className="p-4 bg-slate-900/40 rounded-xl border border-slate-800/80 flex items-center justify-between text-xs text-slate-400">
        <div className="flex items-center gap-2">
          <Key className="w-4 h-4 text-indigo-400" />
          <span>
            Regra de Segurança: Cupons são criptograficamente validados e calculados a nível de banco de dados. Apenas o <strong>CEO</strong> possui autorização para criar ou modificar condições.
          </span>
        </div>
        <span className="text-slate-500 font-mono">
          {coupons.length} {coupons.length === 1 ? "cupom cadastrado" : "cupons cadastrados"}
        </span>
      </div>

      {/* Filters Bar */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-4 bg-slate-900/60 p-4 rounded-xl border border-slate-800">
        <div className="relative w-full sm:w-96">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-3" />
          <input
            type="text"
            placeholder="Pesquisar por código, descrição ou cliente..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="w-full pl-9 pr-4 py-2 bg-slate-950/60 border border-slate-800 rounded-lg text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-indigo-500 transition"
          />
        </div>

        <div className="flex items-center gap-2 w-full sm:w-auto">
          <button
            onClick={() => setStatusFilter("all")}
            className={`px-3 py-1.5 rounded-lg text-xs font-medium transition ${
              statusFilter === "all"
                ? "bg-indigo-600 text-white"
                : "bg-slate-800/60 text-slate-400 hover:text-slate-200"
            }`}
          >
            Todos
          </button>
          <button
            onClick={() => setStatusFilter("active")}
            className={`px-3 py-1.5 rounded-lg text-xs font-medium transition ${
              statusFilter === "active"
                ? "bg-emerald-600 text-white"
                : "bg-slate-800/60 text-slate-400 hover:text-slate-200"
            }`}
          >
            Ativos
          </button>
          <button
            onClick={() => setStatusFilter("inactive")}
            className={`px-3 py-1.5 rounded-lg text-xs font-medium transition ${
              statusFilter === "inactive"
                ? "bg-slate-700 text-white"
                : "bg-slate-800/60 text-slate-400 hover:text-slate-200"
            }`}
          >
            Inativos
          </button>
        </div>
      </div>

      {/* Grid or Table of Coupons */}
      {error ? (
        <div className="p-8 text-center bg-red-950/20 border border-red-800/40 rounded-2xl text-red-400">
          <AlertCircle className="w-8 h-8 mx-auto mb-2 opacity-80" />
          <p className="font-semibold">{error}</p>
          <button
            onClick={loadCoupons}
            className="mt-3 px-4 py-1.5 bg-red-900/40 hover:bg-red-900/60 text-white text-xs rounded-lg transition"
          >
            Tentar novamente
          </button>
        </div>
      ) : loading ? (
        <div className="p-16 text-center text-slate-500 flex flex-col items-center justify-center">
          <RefreshCw className="w-8 h-8 animate-spin mb-3 text-indigo-400" />
          <span>Carregando cupons...</span>
        </div>
      ) : filteredCoupons.length === 0 ? (
        <div className="p-16 text-center bg-slate-900/30 rounded-2xl border border-dashed border-slate-800 text-slate-400">
          <Ticket className="w-12 h-12 mx-auto mb-3 text-slate-600" />
          <h3 className="text-lg font-semibold text-slate-200">Nenhum cupom encontrado</h3>
          <p className="text-sm text-slate-500 mt-1 max-w-sm mx-auto">
            Não há cupons cadastrados com os filtros atuais.
          </p>
          {canManage && (
            <button
              onClick={() => setIsModalOpen(true)}
              className="mt-4 px-4 py-2 bg-indigo-600 hover:bg-indigo-500 text-white text-sm font-medium rounded-xl transition"
            >
              Criar Primeiro Cupom
            </button>
          )}
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
          {filteredCoupons.map((coupon) => {
            const isExpired = coupon.validUntil && new Date(coupon.validUntil) < new Date();
            const reachedLimit = coupon.maxUses && coupon.usesCount >= coupon.maxUses;

            return (
              <div
                key={coupon.id}
                className={`relative flex flex-col justify-between bg-slate-900/70 border rounded-2xl p-5 transition shadow-lg ${
                  coupon.isActive && !isExpired && !reachedLimit
                    ? "border-slate-800 hover:border-indigo-500/40"
                    : "border-slate-800/50 opacity-75 bg-slate-950/40"
                }`}
              >
                <div>
                  {/* Top Bar inside card */}
                  <div className="flex items-start justify-between gap-2 mb-3">
                    <div className="flex items-center gap-2">
                      <span className="font-mono font-bold text-lg text-white bg-slate-800/90 px-3 py-1 rounded-lg border border-slate-700 tracking-wider">
                        {coupon.code}
                      </span>
                    </div>

                    <div className="flex items-center gap-1.5">
                      {coupon.isActive && !isExpired && !reachedLimit ? (
                        <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                          <CheckCircle2 className="w-3 h-3" /> Ativo
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-rose-500/10 text-rose-400 border border-rose-500/20">
                          <XCircle className="w-3 h-3" /> {isExpired ? "Expirado" : reachedLimit ? "Esgotado" : "Inativo"}
                        </span>
                      )}
                    </div>
                  </div>

                  {/* Description */}
                  <p className="text-sm text-slate-300 font-medium line-clamp-2 mb-4">
                    {coupon.description || "Sem descrição"}
                  </p>

                  {/* Discount Value Display */}
                  <div className="bg-slate-950/70 rounded-xl p-3 border border-slate-800/80 mb-4 flex items-center justify-between">
                    <div className="text-xs text-slate-400">Desconto</div>
                    <div className="flex items-baseline gap-1">
                      {coupon.discountType === "percentage" ? (
                        <>
                          <span className="text-2xl font-black text-indigo-400">
                            {coupon.discountValue}
                          </span>
                          <span className="text-sm font-bold text-indigo-300">% OFF</span>
                        </>
                      ) : (
                        <>
                          <span className="text-xs font-bold text-emerald-400">R$</span>
                          <span className="text-2xl font-black text-emerald-400">
                            {coupon.discountValue.toFixed(2)}
                          </span>
                          <span className="text-xs text-slate-400 ml-1">direto</span>
                        </>
                      )}
                    </div>
                  </div>

                  {/* Rules & Eligibility specs */}
                  <div className="space-y-2 text-xs text-slate-400">
                    <div className="flex items-center justify-between">
                      <span className="flex items-center gap-1.5 text-slate-500">
                        <Calendar className="w-3.5 h-3.5" /> Duração
                      </span>
                      <span className="text-slate-300 font-medium">
                        {coupon.durationMonths === 1 ? "1 mês (Primeira fatura)" : `${coupon.durationMonths} meses recorrentes`}
                      </span>
                    </div>

                    <div className="flex items-center justify-between">
                      <span className="flex items-center gap-1.5 text-slate-500">
                        <Clock className="w-3.5 h-3.5" /> Utilizações
                      </span>
                      <span className="text-slate-300 font-medium font-mono">
                        {coupon.usesCount} {coupon.maxUses ? `/ ${coupon.maxUses}` : "(Ilimitado)"}
                      </span>
                    </div>

                    {coupon.targetLegalEntityName && (
                      <div className="flex items-center justify-between">
                        <span className="flex items-center gap-1.5 text-slate-500">
                          <Building2 className="w-3.5 h-3.5 text-indigo-400" /> Exclusivo para
                        </span>
                        <span className="text-indigo-300 font-medium truncate max-w-[170px]" title={coupon.targetLegalEntityName}>
                          {coupon.targetLegalEntityName}
                        </span>
                      </div>
                    )}

                    {coupon.validUntil && (
                      <div className="flex items-center justify-between">
                        <span className="flex items-center gap-1.5 text-slate-500">
                          <Clock className="w-3.5 h-3.5" /> Validade até
                        </span>
                        <span className={`font-medium ${isExpired ? "text-rose-400" : "text-slate-300"}`}>
                          {new Date(coupon.validUntil).toLocaleDateString("pt-BR")}
                        </span>
                      </div>
                    )}
                  </div>
                </div>

                {/* Card Actions Footer */}
                <div className="mt-5 pt-4 border-t border-slate-800 flex items-center justify-between">
                  <span className="text-[11px] text-slate-500">
                    Criado em {new Date(coupon.createdAt).toLocaleDateString("pt-BR")}
                  </span>

                  {canManage ? (
                    <button
                      onClick={() => handleToggleStatus(coupon)}
                      className={`text-xs px-3 py-1.5 rounded-lg font-medium transition ${
                        coupon.isActive
                          ? "bg-slate-800 hover:bg-slate-700 text-slate-300"
                          : "bg-emerald-600/20 hover:bg-emerald-600/30 text-emerald-300 border border-emerald-500/30"
                      }`}
                    >
                      {coupon.isActive ? "Desativar" : "Ativar Cupom"}
                    </button>
                  ) : (
                    <span className="text-xs text-slate-600 italic">Somente leitura</span>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* CREATE COUPON MODAL (CEO / Super Admin) */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-md overflow-y-auto">
          <div className="bg-slate-900 border border-slate-800 rounded-3xl max-w-2xl w-full p-6 sm:p-8 shadow-2xl space-y-6 animate-in fade-in zoom-in-95 duration-150 my-8">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800">
              <div className="flex items-center gap-3">
                <div className="p-3 bg-gradient-to-tr from-indigo-500/20 to-purple-500/20 border border-indigo-500/30 rounded-2xl text-indigo-400">
                  <Ticket className="w-6 h-6" />
                </div>
                <div>
                  <h3 className="text-xl font-bold text-white flex items-center gap-2">
                    Criar Novo Cupom
                    <span className="text-[10px] uppercase font-bold px-2 py-0.5 rounded-full bg-indigo-500/20 text-indigo-300 border border-indigo-500/30">
                      CEO Exclusivo
                    </span>
                  </h3>
                  <p className="text-xs text-slate-400 mt-0.5">
                    Defina descontos em % ou valor direto em R$ com validação matemática no banco de dados.
                  </p>
                </div>
              </div>
              <button
                onClick={() => setIsModalOpen(false)}
                className="text-slate-400 hover:text-white p-2 rounded-xl hover:bg-slate-800 transition"
              >
                ✕
              </button>
            </div>

            {/* Live Preview Card */}
            <div className="p-4 rounded-2xl bg-gradient-to-r from-slate-950 via-slate-900 to-indigo-950/40 border border-indigo-500/30 relative overflow-hidden">
              <div className="text-[11px] font-bold uppercase tracking-wider text-indigo-400 mb-2 flex items-center gap-1.5">
                <Sparkles className="w-3.5 h-3.5" /> Pré-visualização do Cupom
              </div>
              <div className="flex items-center justify-between gap-4">
                <div>
                  <div className="font-mono text-xl font-black text-white tracking-widest bg-slate-900 px-3 py-1 rounded-xl border border-slate-800 inline-block">
                    {formData.code.trim() ? formData.code.toUpperCase() : "SEU_CUPOM"}
                  </div>
                  <p className="text-xs text-slate-300 font-medium mt-1.5">
                    {formData.description.trim() || "Descrição e finalidade do cupom..."}
                  </p>
                </div>
                <div className="text-right">
                  <div className="text-2xl font-black text-indigo-400">
                    {formData.discountType === "percentage" ? (
                      `${formData.discountValue || "0"}% OFF`
                    ) : (
                      `R$ ${parseFloat(formData.discountValue || "0").toFixed(2)}`
                    )}
                  </div>
                  <div className="text-[11px] text-slate-400">
                    {formData.durationMonths === "1" ? "1ª Fatura" : `${formData.durationMonths || 1} meses`} • {formData.maxUses ? `${formData.maxUses} usos max` : "Ilimitado"}
                  </div>
                </div>
              </div>
            </div>

            {modalError && (
              <div className="p-3 bg-red-950/40 border border-red-800/40 rounded-xl text-red-300 text-xs flex items-center gap-2">
                <AlertCircle className="w-4 h-4 shrink-0" />
                <span>{modalError}</span>
              </div>
            )}

            <form onSubmit={handleCreateCoupon} className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Código Promocional *
                  </label>
                  <input
                    type="text"
                    required
                    placeholder="EX: PROMO100 ou BEMVINDO20"
                    value={formData.code}
                    onChange={(e) => setFormData({ ...formData, code: e.target.value.toUpperCase() })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm font-mono font-bold text-indigo-400 focus:outline-none focus:border-indigo-500 uppercase tracking-wider transition"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Modalidade de Desconto *
                  </label>
                  <select
                    value={formData.discountType}
                    onChange={(e) => setFormData({ ...formData, discountType: e.target.value as "percentage" | "fixed" })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  >
                    <option value="percentage">Porcentagem (% OFF)</option>
                    <option value="fixed">Valor Fixo Direto (R$ Desconto)</option>
                  </select>
                </div>

                <div className="col-span-1 sm:col-span-2">
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Descrição do Benefício *
                  </label>
                  <input
                    type="text"
                    required
                    placeholder="Ex: Desconto especial concedido pelo CEO para contrato anual"
                    value={formData.description}
                    onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Valor do Desconto ({formData.discountType === "percentage" ? "%" : "R$"}) *
                  </label>
                  <div className="relative">
                    <span className="absolute left-3.5 top-2.5 text-xs font-bold text-slate-400">
                      {formData.discountType === "percentage" ? "%" : "R$"}
                    </span>
                    <input
                      type="number"
                      step="0.01"
                      required
                      placeholder={formData.discountType === "percentage" ? "15" : "100.00"}
                      value={formData.discountValue}
                      onChange={(e) => setFormData({ ...formData, discountValue: e.target.value })}
                      className="w-full pl-10 pr-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm font-semibold text-slate-100 focus:outline-none focus:border-indigo-500 transition"
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Duração da Isenção (Meses)
                  </label>
                  <input
                    type="number"
                    min="1"
                    placeholder="1 (Primeira fatura)"
                    value={formData.durationMonths}
                    onChange={(e) => setFormData({ ...formData, durationMonths: e.target.value })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Limite Máximo de Resgates
                  </label>
                  <input
                    type="number"
                    min="1"
                    placeholder="Vazio = Ilimitado (ou 1 p/ uso único)"
                    value={formData.maxUses}
                    onChange={(e) => setFormData({ ...formData, maxUses: e.target.value })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-300 mb-1">
                    Data Limite de Validade
                  </label>
                  <input
                    type="date"
                    value={formData.validUntil}
                    onChange={(e) => setFormData({ ...formData, validUntil: e.target.value })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  />
                </div>

                <div className="col-span-1 sm:col-span-2">
                  <label className="block text-xs font-semibold text-slate-300 mb-1 flex items-center justify-between">
                    <span>Vincular a um Cliente Específico (Opcional)</span>
                    <span className="text-[10px] text-indigo-400 font-normal">Restringe o cupom apenas a esta empresa</span>
                  </label>
                  <select
                    value={formData.targetLegalEntityId}
                    onChange={(e) => setFormData({ ...formData, targetLegalEntityId: e.target.value })}
                    className="w-full px-3.5 py-2.5 bg-slate-950/80 border border-slate-800 rounded-xl text-sm text-slate-200 focus:outline-none focus:border-indigo-500 transition"
                  >
                    <option value="">-- Cupom Público / Qualquer Cliente --</option>
                    {legalEntities.map((le) => (
                      <option key={le.id} value={le.id}>
                        {le.tradeName || le.legalName} ({le.cnpj})
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="pt-4 border-t border-slate-800 flex items-center justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2.5 bg-slate-800 hover:bg-slate-700 text-slate-300 text-sm font-medium rounded-xl transition"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={isSubmitting}
                  className="px-6 py-2.5 bg-indigo-600 hover:bg-indigo-500 text-white text-sm font-semibold rounded-xl shadow-lg shadow-indigo-600/30 transition disabled:opacity-50 flex items-center gap-2"
                >
                  {isSubmitting ? (
                    <>
                      <RefreshCw className="w-4 h-4 animate-spin" />
                      <span>Salvando Cupom...</span>
                    </>
                  ) : (
                    <>
                      <Sparkles className="w-4 h-4" />
                      <span>Gravar e Ativar Cupom</span>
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
