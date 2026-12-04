"use client";

import React, { useState, useEffect } from "react";
import { 
  Building2, 
  ArrowLeft, 
  AlertTriangle,
  CheckCircle,
  Clock,
  Unlock,
  Receipt,
  FileText,
  ShieldCheck,
  History,
  Layers,
  DollarSign,
  Download,
  CheckCircle2,
  XCircle,
  AlertCircle,
  Info,
  User,
  Phone,
  Mail
} from "lucide-react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { formatCurrency } from "@/lib/utils";
import { toast } from "sonner";

function formatCnpj(v: string | null | undefined): string {
  if (!v) return "-";
  const clean = v.replace(/\D/g, "");
  if (clean.length !== 14) return v;
  return clean.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, "$1.$2.$3/$4-$5");
}

function formatCpf(v: string | null | undefined): string {
  if (!v) return "-";
  const clean = v.replace(/\D/g, "");
  if (clean.length !== 11) return v;
  return clean.replace(/^(\d{3})(\d{3})(\d{3})(\d{2})$/, "$1.$2.$3-$4");
}

function parseDateOnly(dateStr: string | null | undefined): string {
  if (!dateStr) return "-";
  // Se for no formato YYYY-MM-DD
  const parts = String(dateStr).split("T")[0].split("-");
  if (parts.length === 3) {
    const [y, m, d] = parts;
    return `${d.padStart(2, "0")}/${m.padStart(2, "0")}/${y}`;
  }
  return new Date(dateStr).toLocaleDateString("pt-BR");
}

function formatPhoneBr(v: string | null | undefined): string {
  if (!v) return "-";
  const clean = v.replace(/\D/g, "");
  if (clean.length === 11) {
    return clean.replace(/^(\d{2})(\d{5})(\d{4})$/, "($1) $2-$3");
  }
  if (clean.length === 10) {
    return clean.replace(/^(\d{2})(\d{4})(\d{4})$/, "($1) $2-$3");
  }
  return v;
}

export default function TenantDetails360Page() {
  const params = useParams();
  const router = useRouter();
  const tenantId = (params?.id ?? "") as string;

  const [activeTab, setActiveTab] = useState<"overview" | "branches" | "subscriptions" | "contracts" | "invoices" | "audit">("overview");
  const [data, setData] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  // Modal de Condição Comercial / Desconto
  const [discountModalOpen, setDiscountModalOpen] = useState(false);
  const [selectedSubscription, setSelectedSubscription] = useState<any>(null);
  const [discountPercentage, setDiscountPercentage] = useState(0);
  const [discountType, setDiscountType] = useState<"standard" | "single_cycle" | "temporary" | "permanent">("standard");
  const [remainingCycles, setRemainingCycles] = useState<number>(1);
  const [discountReason, setDiscountReason] = useState("");
  const [supervisorEmail, setSupervisorEmail] = useState("");
  const [supervisorPassword, setSupervisorPassword] = useState("");
  const [savingDiscount, setSavingDiscount] = useState(false);
  const [discountMessage, setDiscountMessage] = useState("");

  async function handleApplyDiscount(e: React.FormEvent) {
    e.preventDefault();
    if (!selectedSubscription) return;
    setSavingDiscount(true);
    setDiscountMessage("");

    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/ceo/subscriptions/${selectedSubscription.id}/commercial-discount`, {
        method: "POST",
        headers: {
          "Authorization": `Bearer ${token}`,
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          discountPercentage,
          discountType,
          remainingCycles: discountType === "single_cycle" ? 1 : discountType === "temporary" ? remainingCycles : null,
          reason: discountReason,
          supervisorEmail: discountPercentage === 100 ? supervisorEmail : null,
          supervisorPassword: discountPercentage === 100 ? supervisorPassword : null
        })
      });

      const resJson = await res.json();
      if (!res.ok) {
        throw new Error(resJson.message ?? "Erro ao aplicar condição comercial.");
      }

      setDiscountMessage("Condição comercial aplicada com sucesso!");
      setTimeout(() => {
        setDiscountModalOpen(false);
        fetch360();
      }, 1200);
    } catch (err: any) {
      setDiscountMessage(err.message ?? "Erro de conexão.");
    } finally {
      setSavingDiscount(false);
    }
  }

  async function fetch360() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      const response = await fetch(`/api/admin-saas/ceo/companies/${tenantId}/360`, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });

      if (!response.ok) {
        if (response.status === 404) throw new Error("Empresa não encontrada.");
        throw new Error("Erro ao buscar Ficha 360° da empresa.");
      }

      const resData = await response.json();
      setData(resData);
    } catch (err: any) {
      setError(err.message ?? "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (tenantId) fetch360();
  }, [tenantId]);

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center py-20 gap-4">
        <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
        <p className="text-sm text-slate-400">Carregando Ficha 360° da Empresa...</p>
      </div>
    );
  }

  if (error || !data) {
    return (
      <div className="space-y-4">
        <Link href="/adminhbvisionx/tenants" className="inline-flex items-center gap-1.5 text-slate-400 hover:text-slate-200 text-sm transition-colors">
          <ArrowLeft size={16} />
          <span>Voltar para listagem</span>
        </Link>
        <div className="p-6 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl text-center">
          <p className="text-sm font-semibold">{error || "Empresa não encontrada."}</p>
        </div>
      </div>
    );
  }

  const { company, responsible, branches, subscriptions, contracts, invoices, activeTrustRelease, auditLogs } = data;

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      {/* Top Header */}
      <div className="space-y-4">
        <Link href="/adminhbvisionx/tenants" className="inline-flex items-center gap-1.5 text-slate-400 hover:text-slate-200 text-xs font-semibold uppercase tracking-wider transition-colors">
          <ArrowLeft size={14} />
          <span>Voltar para listagem de empresas</span>
        </Link>
        <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
          <div className="flex items-center gap-4">
            <div className="h-12 w-12 rounded-xl bg-slate-800 border border-slate-700 flex items-center justify-center text-slate-300">
              <Building2 size={24} />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-2xl font-bold text-slate-100">{company.name}</h1>
                <span className="px-2 py-0.5 rounded text-[10px] font-mono font-bold uppercase bg-slate-800 text-slate-300 border border-slate-700">
                  {company.planCode ?? "BASIC"}
                </span>
              </div>
              <p className="text-xs text-slate-500 font-mono mt-0.5">CNPJ: {formatCnpj(company.cnpj || company.cnpjRoot)} • ID: {company.id}</p>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <span className={`inline-flex items-center px-3 py-1 rounded-full text-xs font-bold border ${
              company.status === "active" ? "bg-emerald-500/10 text-emerald-400 border-emerald-500/20" : "bg-red-500/10 text-red-400 border-red-500/20"
            }`}>
              {company.status === "active" ? "Ativo" : "Suspenso / Bloqueado"}
            </span>
          </div>
        </div>
      </div>

      {/* Tabs Navigation */}
      <div className="flex items-center gap-2 border-b border-slate-800 overflow-x-auto pb-1 text-sm">
        <button
          onClick={() => setActiveTab("overview")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap ${
            activeTab === "overview" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          Visão Geral & Cadastro
        </button>
        <button
          onClick={() => setActiveTab("branches")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap flex items-center gap-1.5 ${
            activeTab === "branches" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          <span>Filiais & Lojas</span>
          <span className="text-xs px-1.5 py-0.2 rounded-full bg-slate-800 text-slate-300">{branches.length}</span>
        </button>
        <button
          onClick={() => setActiveTab("subscriptions")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap flex items-center gap-1.5 ${
            activeTab === "subscriptions" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          <span>Licenças por Loja</span>
          <span className="text-xs px-1.5 py-0.2 rounded-full bg-slate-800 text-slate-300">{subscriptions.length}</span>
        </button>
        <button
          onClick={() => setActiveTab("contracts")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap flex items-center gap-1.5 ${
            activeTab === "contracts" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          <span>Contratos HBVision X</span>
          <span className="text-xs px-1.5 py-0.2 rounded-full bg-slate-800 text-slate-300">{contracts.length}</span>
        </button>
        <button
          onClick={() => setActiveTab("invoices")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap flex items-center gap-1.5 ${
            activeTab === "invoices" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          <span>Mensalidades</span>
          <span className="text-xs px-1.5 py-0.2 rounded-full bg-slate-800 text-slate-300">{invoices.length}</span>
        </button>
        <button
          onClick={() => setActiveTab("audit")}
          className={`px-4 py-2 font-medium border-b-2 transition-colors whitespace-nowrap flex items-center gap-1.5 ${
            activeTab === "audit" ? "border-cyan-500 text-cyan-400" : "border-transparent text-slate-400 hover:text-slate-200"
          }`}
        >
          <span>Auditoria</span>
          <span className="text-xs px-1.5 py-0.2 rounded-full bg-slate-800 text-slate-300">{auditLogs.length}</span>
        </button>
      </div>

      {/* Tab 1: Overview */}
      {activeTab === "overview" && (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div className="lg:col-span-2 space-y-6">
            <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
              <h2 className="text-base font-bold text-slate-200 flex items-center gap-2">
                <Info size={16} className="text-cyan-400" />
                <span>Dados da Empresa</span>
              </h2>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Razão Social</p>
                  <p className="text-slate-200 font-semibold mt-0.5">{company.razaoSocial || company.name || "Não informada"}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Nome Fantasia</p>
                  <p className="text-slate-200 font-semibold mt-0.5">{company.nomeFantasia || company.name || "Não informado"}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">CNPJ (Completo)</p>
                  <p className="text-slate-200 font-mono mt-0.5 font-bold">{formatCnpj(company.cnpj || company.cnpjRoot)}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">E-mail Financeiro</p>
                  <p className="text-slate-200 mt-0.5">{company.billingEmail ?? "Não informado"}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Domínio / Slug</p>
                  <p className="text-cyan-400 font-mono mt-0.5 font-medium">{company.domainSlug ?? "N/A"}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Data de Criação</p>
                  <p className="text-slate-200 mt-0.5">{new Date(company.createdAt).toLocaleDateString("pt-BR")}</p>
                </div>
                <div className="sm:col-span-2 p-3 bg-slate-950/40 rounded-xl border border-slate-800 flex items-center justify-between">
                  <div>
                    <p className="text-xs text-slate-400 font-medium uppercase">Próxima Renovação / Vencimento</p>
                    <p className="text-xs text-slate-500">Calculado automaticamente com base no ciclo de faturamento e gratuidade</p>
                  </div>
                  <span className="px-3 py-1 rounded-lg text-sm font-bold bg-cyan-500/10 text-cyan-400 border border-cyan-500/30 font-mono">
                    {company.nextBillingAt ? parseDateOnly(company.nextBillingAt) : "N/A"}
                  </span>
                </div>
              </div>
            </div>

            {/* Dados do Responsável Legal / Contato Comercial */}
            <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
              <div className="flex items-center justify-between">
                <h2 className="text-base font-bold text-slate-200 flex items-center gap-2">
                  <User size={16} className="text-orange-400" />
                  <span>Dados do Responsável / Contato</span>
                </h2>
                {(() => {
                  const phoneRaw = responsible?.phone || responsible?.Phone || company?.telefone || company?.Telefone;
                  if (!phoneRaw) return null;
                  const phoneDigits = phoneRaw.replace(/\D/g, "");
                  if (!phoneDigits) return null;
                  return (
                    <a
                      href={`https://wa.me/55${phoneDigits}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg text-xs font-semibold bg-emerald-500/10 hover:bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 transition-colors"
                    >
                      <Phone size={12} />
                      <span>Chamar no WhatsApp</span>
                    </a>
                  );
                })()}
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Nome do Responsável</p>
                  <p className="text-slate-200 font-semibold mt-0.5">
                    {responsible?.name || responsible?.Name || contracts?.[0]?.acceptedByName || "Não identificado"}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">CPF do Responsável</p>
                  <p className="text-slate-200 font-mono mt-0.5 font-bold">
                    {formatCpf(responsible?.cpf || responsible?.Cpf || contracts?.[0]?.acceptedByCpf)}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">Telefone / WhatsApp</p>
                  <p className="text-slate-200 font-mono mt-0.5">
                    {formatPhoneBr(responsible?.phone || responsible?.Phone || company?.telefone || company?.Telefone) || "Não cadastrado"}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500 font-medium uppercase">E-mail Principal de Acesso</p>
                  <p className="text-slate-200 mt-0.5 font-mono text-xs">
                    {responsible?.email || responsible?.Email || company?.billingEmail || "Não informado"}
                  </p>
                </div>
                {(responsible?.secondaryEmail || responsible?.SecondaryEmail || company?.billingEmail) && (
                  <div className="sm:col-span-2">
                    <p className="text-xs text-slate-500 font-medium uppercase">E-mail de Notificação / Pessoal</p>
                    <p className="text-slate-200 mt-0.5">
                      {responsible?.secondaryEmail || responsible?.SecondaryEmail || company?.billingEmail}
                    </p>
                  </div>
                )}
              </div>
            </div>

            {activeTrustRelease && (
              <div className="bg-amber-950/20 border border-amber-800/40 p-6 rounded-2xl space-y-2">
                <div className="flex items-center gap-2 text-amber-400 font-bold text-sm">
                  <Clock size={16} />
                  <span>Modo Confiança Ativo (Até 72 Horas)</span>
                </div>
                <p className="text-xs text-slate-300">
                  Motivo: {activeTrustRelease.reason} • Expira em: {new Date(activeTrustRelease.expiresAt).toLocaleString("pt-BR")}
                </p>
              </div>
            )}
          </div>

          <div className="space-y-6">
            <div className="bg-slate-900/40 border border-slate-800 p-6 rounded-2xl space-y-4">
              <h2 className="text-base font-bold text-slate-200">Resumo Comercial</h2>
              <div className="space-y-3 text-sm">
                <div className="flex justify-between py-1.5 border-b border-slate-800/50">
                  <span className="text-slate-400">Total de Filiais:</span>
                  <span className="font-bold text-slate-200">{branches.length}</span>
                </div>
                <div className="flex justify-between py-1.5 border-b border-slate-800/50">
                  <span className="text-slate-400">Licenças Ativas:</span>
                  <span className="font-bold text-emerald-400">{subscriptions.filter((s: any) => s.status === "active").length}</span>
                </div>
                <div className="flex justify-between py-1.5 border-b border-slate-800/50">
                  <span className="text-slate-400">Contratos Registrados:</span>
                  <span className="font-bold text-cyan-400">{contracts.length}</span>
                </div>
                <div className="flex justify-between py-1.5">
                  <span className="text-slate-400">Faturas Geradas:</span>
                  <span className="font-bold text-slate-200">{invoices.length}</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Tab 2: Branches */}
      {activeTab === "branches" && (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
              <tr>
                <th className="py-3 px-4">Código</th>
                <th className="py-3 px-4">Nome da Loja</th>
                <th className="py-3 px-4">CNPJ da Filial</th>
                <th className="py-3 px-4">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {branches.map((b: any) => (
                <tr key={b.id} className="hover:bg-slate-800/20">
                  <td className="py-3 px-4 font-mono text-cyan-400 font-bold">{b.code ?? "01"}</td>
                  <td className="py-3 px-4 font-semibold text-slate-200">{b.name}</td>
                  <td className="py-3 px-4 font-mono text-slate-400">{b.cnpj ?? "Não informado"}</td>
                  <td className="py-3 px-4">
                    <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                      {b.isActive ? "Ativa" : "Inativa"}
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Tab 3: Subscriptions per Store */}
      {activeTab === "subscriptions" && (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
              <tr>
                <th className="py-3 px-4">Ordem Rede</th>
                <th className="py-3 px-4">Plano</th>
                <th className="py-3 px-4">Preço Base</th>
                <th className="py-3 px-4">Desconto</th>
                <th className="py-3 px-4">Preço Final</th>
                <th className="py-3 px-4">CNPJ Faturado</th>
                <th className="py-3 px-4">Próximo Vencimento</th>
                <th className="py-3 px-4">Status</th>
                <th className="py-3 px-4 text-right">Ações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {subscriptions.map((s: any) => (
                <tr key={s.id} className="hover:bg-slate-800/20">
                  <td className="py-3 px-4 font-mono text-slate-400 font-bold">#{s.networkStorePosition}</td>
                  <td className="py-3 px-4">
                    <span className={`px-2 py-0.5 rounded text-[10px] font-bold ${
                      s.planCode === "PRO" ? "bg-cyan-950 text-cyan-400 border border-cyan-800/40" : "bg-slate-800 text-slate-300"
                    }`}>
                      {s.planCode}
                    </span>
                  </td>
                  <td className="py-3 px-4 text-slate-400">{formatCurrency(s.baseMonthlyPrice)}</td>
                  <td className="py-3 px-4 text-cyan-400 font-semibold">
                    {s.discountPercentage}%
                    {s.commercialDiscountType && s.commercialDiscountType !== "standard" && (
                      <span className="block text-[10px] text-amber-400 font-mono">
                        ({s.commercialDiscountType})
                      </span>
                    )}
                  </td>
                  <td className="py-3 px-4 font-bold text-slate-100">{formatCurrency(s.finalMonthlyPrice)}</td>
                  <td className="py-3 px-4 font-mono text-xs text-slate-400">{s.legalEntityCnpj ?? "Matriz"}</td>
                  <td className="py-3 px-4 text-xs text-slate-400">{parseDateOnly(s.nextBillingDate)}</td>
                  <td className="py-3 px-4">
                    <span className={`px-2 py-0.5 rounded text-[10px] font-bold ${
                      s.status === "active" ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20" :
                      s.status === "pending" || s.status === "pending_approval" ? "bg-amber-500/10 text-amber-400 border border-amber-500/20" :
                      "bg-rose-500/10 text-rose-400 border border-rose-500/20"
                    }`}>
                      {s.status === "active" ? "Ativo" : s.status === "pending" || s.status === "pending_approval" ? "Pendente" : "Suspenso"}
                    </span>
                  </td>
                  <td className="py-3 px-4 text-right">
                    <button
                      onClick={() => {
                        setSelectedSubscription(s);
                        setDiscountPercentage(s.discountPercentage ?? 0);
                        setDiscountType(s.commercialDiscountType ?? "standard");
                        setRemainingCycles(s.commercialDiscountRemainingCycles ?? 1);
                        setDiscountReason(s.commercialDiscountReason ?? "");
                        setDiscountMessage("");
                        setDiscountModalOpen(true);
                      }}
                      className="px-2.5 py-1 text-xs rounded bg-cyan-950/80 hover:bg-cyan-900 border border-cyan-800/50 text-cyan-300 font-medium transition"
                    >
                      Condição Comercial
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Tab 4: Contracts */}
      {activeTab === "contracts" && (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
              <tr>
                <th className="py-3 px-4">Número</th>
                <th className="py-3 px-4">Contratante (Razão Social / CNPJ)</th>
                <th className="py-3 px-4">Versão</th>
                <th className="py-3 px-4">Vigência</th>
                <th className="py-3 px-4">Dia Venc.</th>
                <th className="py-3 px-4">Aceite Digital</th>
                <th className="py-3 px-4">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {contracts.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-8 text-center text-slate-500">Nenhum contrato formalizado.</td>
                </tr>
              ) : contracts.map((c: any) => (
                <tr key={c.id} className="hover:bg-slate-800/20">
                  <td className="py-3 px-4 font-mono text-cyan-400 font-bold">{c.contractNumber}</td>
                  <td className="py-3 px-4">
                    <p className="font-semibold text-slate-200">{c.contractorRazaoSocial || company.name}</p>
                    <p className="text-xs font-mono text-slate-400">{c.contractorCnpj || company.cnpjRoot}</p>
                  </td>
                  <td className="py-3 px-4 font-mono text-slate-400">v{c.version}</td>
                  <td className="py-3 px-4 text-xs text-slate-300">
                    {parseDateOnly(c.startDate)} até {c.endDate ? parseDateOnly(c.endDate) : "Indeterminado"}
                  </td>
                  <td className="py-3 px-4 font-mono text-slate-400">Dia {c.billingDay}</td>
                  <td className="py-3 px-4 text-xs">
                    {c.acceptedAt ? (
                      <div>
                        <span className="text-emerald-400 font-semibold">Aceito em {new Date(c.acceptedAt).toLocaleDateString("pt-BR")}</span>
                        <p className="text-[10px] text-slate-500">{c.acceptedByName}</p>
                      </div>
                    ) : (
                      <span className="text-amber-400 font-semibold">Pendente</span>
                    )}
                  </td>
                  <td className="py-3 px-4">
                    {c.approvalStatus === "approved" ? (
                      <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                        Aceito / Liberado
                      </span>
                    ) : c.approvalStatus === "rejected" ? (
                      <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-rose-500/10 text-rose-400 border border-rose-500/20">
                        Acesso Recusado
                      </span>
                    ) : (
                      <span className="px-2 py-0.5 rounded text-[10px] font-bold bg-amber-500/10 text-amber-400 border border-amber-500/20 animate-pulse">
                        Acesso Pendente
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Tab 5: Invoices */}
      {activeTab === "invoices" && (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
          <div className="p-4 border-b border-slate-800 bg-slate-950/40 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
            <div>
              <h3 className="text-sm font-bold text-slate-200">Cronograma de Mensalidades (Projeção de 6 Meses)</h3>
              <p className="text-xs text-slate-500">Boletos e links de cobrança são disponibilizados automaticamente 15 dias antes da data de vencimento.</p>
            </div>
            <span className="text-xs font-mono text-cyan-400 bg-cyan-950/60 border border-cyan-800/40 px-2.5 py-1 rounded-lg">
              {invoices.length} fatura(s) projetada(s)
            </span>
          </div>
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
              <tr>
                <th className="py-3 px-4">Fatura</th>
                <th className="py-3 px-4">Comp.</th>
                <th className="py-3 px-4">Valor Base</th>
                <th className="py-3 px-4">Desconto</th>
                <th className="py-3 px-4">Valor Final</th>
                <th className="py-3 px-4">Vencimento</th>
                <th className="py-3 px-4">Status</th>
                <th className="py-3 px-4 text-center">Boleto Bancário</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {invoices.length === 0 ? (
                <tr>
                  <td colSpan={8} className="py-8 text-center text-slate-500">Nenhuma fatura emitida para esta empresa.</td>
                </tr>
              ) : invoices.map((inv: any) => {
                const isPaid = inv.status === "paid" || inv.status === "pago";
                const dueDate = new Date(inv.dueDate);
                const isOverdue = !isPaid && dueDate < new Date();
                const boletoAvailable = !!inv.boletoUrl;

                return (
                  <tr key={inv.id} className="hover:bg-slate-800/20 transition-colors">
                    <td className="py-3 px-4 font-mono text-cyan-400 font-bold">{inv.invoiceNumber}</td>
                    <td className="py-3 px-4 font-mono text-slate-200 font-semibold">{inv.competence}</td>
                    <td className="py-3 px-4 text-slate-400">{formatCurrency(inv.baseAmount)}</td>
                    <td className="py-3 px-4 text-cyan-400 font-semibold">{formatCurrency(inv.discountAmount)}</td>
                    <td className="py-3 px-4 font-bold text-slate-100">{formatCurrency(inv.amount)}</td>
                    <td className="py-3 px-4 text-xs font-mono text-slate-300">
                      {parseDateOnly(inv.dueDate)}
                    </td>
                    <td className="py-3 px-4">
                      {isPaid ? (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                          <CheckCircle2 size={13} />
                          PAGO
                        </span>
                      ) : isOverdue ? (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-red-500/10 text-red-400 border border-red-500/20">
                          <XCircle size={13} />
                          VENCIDO
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-amber-500/10 text-amber-400 border border-amber-500/20">
                          <AlertCircle size={13} />
                          PENDENTE
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-4 text-center">
                      {isPaid ? (
                        <span className="text-xs text-emerald-400/80 font-medium">Fatura Liquidada</span>
                      ) : boletoAvailable ? (
                        <a
                          href={inv.boletoUrl}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-bold bg-emerald-600 hover:bg-emerald-500 text-white shadow-sm transition-all"
                        >
                          <Download size={13} />
                          <span>Baixar Boleto</span>
                        </a>
                      ) : (
                        <div className="inline-flex items-center gap-1 text-[11px] text-slate-400 bg-slate-800/80 border border-slate-700/60 px-2.5 py-1 rounded-md">
                          <Clock size={12} className="text-slate-400" />
                          <span>Boleto Indisponível</span>
                        </div>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* Tab 6: Audit Logs */}
      {activeTab === "audit" && (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden p-6 space-y-4">
          <h2 className="text-base font-bold text-slate-200">Trilha de Auditoria Administrativa</h2>
          <div className="space-y-3">
            {auditLogs.length === 0 ? (
              <p className="text-sm text-slate-500">Nenhum evento registrado para esta empresa.</p>
            ) : auditLogs.map((log: any) => (
              <div key={log.id} className="p-3 bg-slate-950/60 border border-slate-800 rounded-xl flex items-center justify-between text-xs">
                <div>
                  <span className="font-mono font-bold text-cyan-400">{log.action}</span>
                  <p className="text-slate-300 mt-0.5">{log.description}</p>
                </div>
                <div className="text-right text-slate-500">
                  <p>{new Date(log.createdAt).toLocaleString("pt-BR")}</p>
                  <p className="font-mono text-[10px]">{log.ipAddress}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Modal de Condição Comercial / Desconto Personalizado */}
      {discountModalOpen && selectedSubscription && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 backdrop-blur-sm p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-lg p-6 shadow-2xl space-y-6">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3">
              <div>
                <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
                  <DollarSign className="w-5 h-5 text-cyan-400" />
                  Condição Comercial da Assinatura
                </h3>
                <p className="text-xs text-slate-400 mt-0.5">
                  Filial #{selectedSubscription.networkStorePosition} · Plano {selectedSubscription.planCode} (Base: {formatCurrency(selectedSubscription.baseMonthlyPrice)})
                </p>
              </div>
              <button
                onClick={() => setDiscountModalOpen(false)}
                className="text-slate-400 hover:text-slate-200 text-sm font-bold p-1"
              >
                ✕
              </button>
            </div>

            <form onSubmit={handleApplyDiscount} className="space-y-4 text-sm">
              <div>
                <div className="flex justify-between items-center mb-1.5">
                  <label className="text-xs font-semibold text-slate-300">Desconto Comercial</label>
                  <span className={`text-sm font-mono font-bold ${
                    discountPercentage === 100 ? "text-emerald-400" : discountPercentage > 20 ? "text-amber-400" : "text-cyan-400"
                  }`}>
                    {discountPercentage}% {discountPercentage === 100 && "(Gratuidade 100%)"}
                  </span>
                </div>
                <input
                  type="range"
                  min="0"
                  max="100"
                  step="5"
                  value={discountPercentage}
                  onChange={(e) => setDiscountPercentage(Number(e.target.value))}
                  className="w-full accent-cyan-500 cursor-pointer"
                />
                <div className="flex justify-between text-[10px] text-slate-500 font-mono mt-1">
                  <span>0% (Sem desconto)</span>
                  <span>20% (Alçada Padrão)</span>
                  <span>50%</span>
                  <span>100% (Cortesia Total)</span>
                </div>
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-300 block mb-1.5">Validade da Condição</label>
                <div className="grid grid-cols-3 gap-2 text-xs">
                  <button
                    type="button"
                    onClick={() => setDiscountType("single_cycle")}
                    className={`p-2 rounded-lg border text-center transition ${
                      discountType === "single_cycle" ? "bg-cyan-950 border-cyan-500 text-cyan-300 font-bold" : "bg-slate-950 border-slate-800 text-slate-400 hover:border-slate-700"
                    }`}
                  >
                    1 Mensalidade (Pontual)
                  </button>
                  <button
                    type="button"
                    onClick={() => setDiscountType("temporary")}
                    className={`p-2 rounded-lg border text-center transition ${
                      discountType === "temporary" ? "bg-cyan-950 border-cyan-500 text-cyan-300 font-bold" : "bg-slate-950 border-slate-800 text-slate-400 hover:border-slate-700"
                    }`}
                  >
                    Temporário (Ciclos)
                  </button>
                  <button
                    type="button"
                    onClick={() => setDiscountType("permanent")}
                    className={`p-2 rounded-lg border text-center transition ${
                      discountType === "permanent" ? "bg-cyan-950 border-cyan-500 text-cyan-300 font-bold" : "bg-slate-950 border-slate-800 text-slate-400 hover:border-slate-700"
                    }`}
                  >
                    Permanente (Contrato)
                  </button>
                </div>
              </div>

              {discountType === "temporary" && (
                <div>
                  <label className="text-xs font-semibold text-slate-300 block mb-1">Quantidade de Mensalidades com Desconto</label>
                  <input
                    type="number"
                    min="1"
                    max="12"
                    value={remainingCycles}
                    onChange={(e) => setRemainingCycles(Number(e.target.value))}
                    className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2 text-slate-200 text-xs font-mono"
                    placeholder="Ex: 3 meses"
                  />
                </div>
              )}

              {/* Simulação de Valores */}
              <div className="p-3 bg-slate-950/70 border border-slate-800/80 rounded-xl space-y-1.5 text-xs">
                <div className="flex justify-between text-slate-400">
                  <span>Plano Original:</span>
                  <span>{formatCurrency(selectedSubscription.baseMonthlyPrice)}</span>
                </div>
                <div className="flex justify-between text-cyan-400">
                  <span>Desconto Aplicado ({discountPercentage}%):</span>
                  <span>- {formatCurrency(selectedSubscription.baseMonthlyPrice * (discountPercentage / 100))}</span>
                </div>
                <div className="flex justify-between font-bold text-slate-100 text-sm pt-1.5 border-t border-slate-800">
                  <span>Valor Final da Mensalidade:</span>
                  <span className={discountPercentage === 100 ? "text-emerald-400" : "text-cyan-300"}>
                    {formatCurrency(selectedSubscription.baseMonthlyPrice * (1 - discountPercentage / 100))}
                  </span>
                </div>
                {discountPercentage === 100 && (
                  <p className="text-[11px] text-emerald-400/90 font-medium mt-1">
                    ✓ Mensalidade integralmente bonificada (R$ 0,00). Nenhuma cobrança bancária externa será emitida.
                  </p>
                )}
              </div>

              {discountPercentage === 100 && (
                <div className="p-3 bg-amber-950/30 border border-amber-500/40 rounded-xl space-y-3">
                  <div className="flex items-center gap-1.5 text-amber-400 font-semibold text-xs">
                    <ShieldCheck className="w-4 h-4" />
                    <span>Autenticação Obrigatória de Supervisor (Dupla Autorização)</span>
                  </div>
                  <p className="text-[11px] text-slate-400">
                    A gratuidade total de 100% exige validação de credenciais de um supervisor ou diretor (autoaprovação não permitida).
                  </p>
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
                    <div>
                      <label className="text-[11px] font-semibold text-slate-300 block mb-1">E-mail do Supervisor</label>
                      <input
                        type="email"
                        required
                        value={supervisorEmail}
                        onChange={(e) => setSupervisorEmail(e.target.value)}
                        className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2 text-slate-200 text-xs font-mono"
                        placeholder="supervisor@hbvisionx.com.br"
                      />
                    </div>
                    <div>
                      <label className="text-[11px] font-semibold text-slate-300 block mb-1">Senha do Supervisor</label>
                      <input
                        type="password"
                        required
                        value={supervisorPassword}
                        onChange={(e) => setSupervisorPassword(e.target.value)}
                        className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2 text-slate-200 text-xs font-mono"
                        placeholder="Senha do supervisor"
                      />
                    </div>
                  </div>
                </div>
              )}

              <div>
                <label className="text-xs font-semibold text-slate-300 block mb-1">Motivo Comercial (Obrigatório para Auditoria)</label>
                <textarea
                  required
                  rows={2}
                  value={discountReason}
                  onChange={(e) => setDiscountReason(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2 text-slate-200 text-xs resize-none"
                  placeholder="Ex: Parceria institucional, bonificação de onboarding ou acordo comercial da diretoria."
                />
              </div>

              {discountMessage && (
                <div className={`p-2.5 rounded-lg text-xs font-medium ${
                  discountMessage.includes("sucesso") ? "bg-emerald-950/60 border border-emerald-500/30 text-emerald-300" : "bg-rose-950/60 border border-rose-500/30 text-rose-300"
                }`}>
                  {discountMessage}
                </div>
              )}

              <div className="flex justify-end gap-2 pt-2 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setDiscountModalOpen(false)}
                  className="px-4 py-2 rounded-lg text-xs font-semibold text-slate-400 hover:bg-slate-800 transition"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={savingDiscount || !discountReason}
                  className="px-4 py-2 rounded-lg text-xs font-bold bg-cyan-600 hover:bg-cyan-500 text-white transition disabled:opacity-50"
                >
                  {savingDiscount ? "Gravando..." : "Confirmar e Aplicar"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
