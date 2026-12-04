"use client";

import React, { useState, useEffect } from "react";
import { 
  FileText, 
  Search, 
  Filter, 
  ArrowLeft, 
  ChevronLeft, 
  ChevronRight,
  ShieldCheck,
  CheckCircle,
  Clock,
  Download,
  CheckCircle2,
  XCircle,
  AlertCircle,
  Eye,
  X,
  Building,
  UserCheck,
  Calendar,
  Lock,
  Printer
} from "lucide-react";
import Link from "next/link";
import { toast } from "sonner";

interface ContractDto {
  id: string;
  tenantId: string;
  contractNumber: string;
  status: string;
  approvalStatus: string;
  reviewedAt: string | null;
  reviewedByName: string | null;
  reviewedByRole: string | null;
  reviewNotes: string | null;
  version: number;
  startDate: string;
  endDate: string | null;
  billingDay: number;
  acceptedAt: string | null;
  acceptedByName: string | null;
  acceptedByCpf: string | null;
  acceptedByIp: string | null;
  termsHashSha256: string | null;
  contractorCnpj: string;
  contractorRazaoSocial: string;
  contractorNomeFantasia: string;
}

interface ContractTermsDetail {
  id: string;
  contractNumber: string;
  status: string;
  approvalStatus: string;
  billingDay: number;
  startDate: string;
  endDate: string | null;
  termsContent: string;
  acceptedAt: string | null;
  acceptedByName: string | null;
  acceptedByCpf: string | null;
  reviewedAt: string | null;
  reviewedByName: string | null;
  reviewedByRole: string | null;
  reviewNotes: string | null;
  contractor: {
    razaoSocial?: string;
    nomeFantasia?: string;
    cnpj?: string;
    emailFinanceiro?: string;
    telefone?: string;
  };
}

interface PagedResult {
  items: ContractDto[];
  totalItems: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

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

export default function AdminContractsPage() {
  const [data, setData] = useState<PagedResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);

  // Modal de Detalhes / Termos do Contrato
  const [selectedContractId, setSelectedContractId] = useState<string | null>(null);
  const [contractDetails, setContractDetails] = useState<ContractTermsDetail | null>(null);
  const [loadingDetails, setLoadingDetails] = useState(false);

  // Ações de Aceite / Recusa
  const [actionLoading, setActionLoading] = useState<string | null>(null);

  async function fetchContracts() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      let url = `/api/admin-saas/ceo/contracts?page=${page}&pageSize=15`;
      if (search) url += `&search=${encodeURIComponent(search)}`;

      const response = await fetch(url, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });

      if (!response.ok) {
        throw new Error("Erro ao listar contratos HBVision X.");
      }

      const resData = await response.json();
      setData(resData);
    } catch (err: any) {
      setError(err.message ?? "Erro de conexão.");
    } finally {
      setLoading(false);
    }
  }

  async function openContractModal(contractId: string) {
    setSelectedContractId(contractId);
    setLoadingDetails(true);
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/ceo/contracts/${contractId}/terms`, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      if (!res.ok) throw new Error("Não foi possível carregar os termos do contrato.");
      const details = await res.json();
      setContractDetails(details);
    } catch (err: any) {
      toast.error(err.message ?? "Erro ao carregar detalhes do contrato.");
      setSelectedContractId(null);
    } finally {
      setLoadingDetails(false);
    }
  }

  // Modais customizados de confirmação e recusa (estilo do site)
  const [confirmApproveModal, setConfirmApproveModal] = useState<{ contractId: string; clientName: string } | null>(null);
  const [rejectModal, setRejectModal] = useState<{ contractId: string; clientName: string; reason: string } | null>(null);

  async function executeApprove(contractId: string) {
    setActionLoading(contractId);
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/ceo/contracts/${contractId}/approve`, {
        method: "POST",
        headers: {
          "Authorization": `Bearer ${token}`,
          "Content-Type": "application/json"
        },
        body: JSON.stringify({ notes: "Acesso digital liberado pela equipe HBVision X." })
      });

      if (!res.ok) throw new Error("Falha ao liberar acesso.");
      toast.success("Acesso aceito e liberado com sucesso!");
      setConfirmApproveModal(null);
      fetchContracts();
      if (selectedContractId === contractId) {
        openContractModal(contractId);
      }
    } catch (err: any) {
      toast.error(err.message || "Erro ao processar liberação.");
    } finally {
      setActionLoading(null);
    }
  }

  async function executeReject(contractId: string, reason: string) {
    if (!reason.trim()) {
      toast.error("Por favor, informe o motivo da recusa.");
      return;
    }

    setActionLoading(contractId);
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/ceo/contracts/${contractId}/reject`, {
        method: "POST",
        headers: {
          "Authorization": `Bearer ${token}`,
          "Content-Type": "application/json"
        },
        body: JSON.stringify({ notes: reason.trim() })
      });

      if (!res.ok) throw new Error("Falha ao recusar acesso.");
      toast.info("Acesso recusado e registrado.");
      setRejectModal(null);
      fetchContracts();
      if (selectedContractId === contractId) {
        openContractModal(contractId);
      }
    } catch (err: any) {
      toast.error(err.message || "Erro ao recusar acesso.");
    } finally {
      setActionLoading(null);
    }
  }

  useEffect(() => {
    fetchContracts();
  }, [page]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchContracts();
  };

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <div>
        <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent">
          Contratos HBVision X
        </h1>
        <p className="text-slate-400 text-sm mt-1">
          Contratos jurídicos formalizados com os CNPJs clientes, vigências, termos e evidências de aceite digital.
        </p>
      </div>

      {/* Barra de Filtro */}
      <div className="bg-slate-900/40 border border-slate-800 p-4 rounded-2xl flex flex-col md:flex-row gap-4 justify-between items-center">
        <form onSubmit={handleSearchSubmit} className="relative w-full md:w-96">
          <Search className="absolute left-3.5 top-3 text-slate-500" size={16} />
          <input
            type="text"
            placeholder="Buscar por número, CNPJ ou razão social..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="w-full pl-10 pr-4 py-2 bg-slate-950 border border-slate-800 rounded-xl text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-cyan-500 transition-colors"
          />
        </form>
      </div>

      {loading ? (
        <div className="flex flex-col items-center justify-center py-20 gap-4">
          <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
          <p className="text-sm text-slate-400">Carregando contratos HBVision X...</p>
        </div>
      ) : error ? (
        <div className="p-6 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl text-center">
          <p className="text-sm font-semibold">{error}</p>
        </div>
      ) : (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden shadow-2xl">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
                <tr>
                  <th className="py-3 px-4">Contrato</th>
                  <th className="py-3 px-4">Contratante (Razão Social [Fantasia] / CNPJ)</th>
                  <th className="py-3 px-4">Versão</th>
                  <th className="py-3 px-4">Vigência</th>
                  <th className="py-3 px-4">Dia Venc.</th>
                  <th className="py-3 px-4">Aceite Digital no Cadastro</th>
                  <th className="py-3 px-4">Liberação de Acesso (Suporte/CEO)</th>
                  <th className="py-3 px-4 text-center">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60">
                {data?.items.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="py-12 text-center text-slate-500">Nenhum contrato encontrado.</td>
                  </tr>
                ) : data?.items.map((c) => {
                  const isPending = !c.approvalStatus || c.approvalStatus === "pending";
                  const isApproved = c.approvalStatus === "approved";
                  const isRejected = c.approvalStatus === "rejected";

                  const contractorDisplay = c.contractorNomeFantasia 
                    ? `${c.contractorRazaoSocial || "Empresa Contratante"} (${c.contractorNomeFantasia})`
                    : (c.contractorRazaoSocial || "Empresa Contratante");

                  return (
                    <tr key={c.id} className="hover:bg-slate-800/20 transition-colors">
                      <td className="py-3 px-4 font-mono text-cyan-400 font-bold whitespace-nowrap">
                        {c.contractNumber}
                      </td>
                      <td className="py-3 px-4 min-w-[240px]">
                        <p className="font-semibold text-slate-200 leading-tight">
                          {contractorDisplay}
                        </p>
                        <p className="text-xs font-mono text-cyan-400/80 mt-0.5">
                          {formatCnpj(c.contractorCnpj)}
                        </p>
                      </td>
                      <td className="py-3 px-4 font-mono text-slate-400">v{c.version}</td>
                      <td className="py-3 px-4 text-xs text-slate-300 whitespace-nowrap">
                        {new Date(c.startDate).toLocaleDateString("pt-BR")} até {c.endDate ? new Date(c.endDate).toLocaleDateString("pt-BR") : "Indeterminado"}
                      </td>
                      <td className="py-3 px-4 font-mono font-semibold text-orange-400 whitespace-nowrap">
                        Dia {c.billingDay < 10 ? `0${c.billingDay}` : c.billingDay}
                      </td>
                      <td className="py-3 px-4 text-xs min-w-[210px]">
                        {c.acceptedAt ? (
                          <div>
                            <span className="text-emerald-400 font-semibold inline-flex items-center gap-1">
                              <CheckCircle2 size={13} /> Formalizado em {new Date(c.acceptedAt).toLocaleDateString("pt-BR")}
                            </span>
                            <p className="text-[11px] text-slate-400 mt-0.5">
                              {c.acceptedByName || "Responsável"} ({formatCpf(c.acceptedByCpf)})
                            </p>
                            <p className="text-[10px] text-slate-500">
                              Termos aceitos pelo cliente ao criar a conta
                            </p>
                          </div>
                        ) : (
                          <span className="text-amber-400 font-semibold inline-flex items-center gap-1">
                            <Clock size={13} /> Aguardando Aceite
                          </span>
                        )}
                      </td>
                      <td className="py-3 px-4 text-xs min-w-[200px]">
                        {isApproved ? (
                          <div className="space-y-0.5">
                            <span className="px-2 py-0.5 rounded text-[11px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 inline-flex items-center gap-1">
                              <CheckCircle2 size={12} /> Acesso Aceito
                            </span>
                            <p className="text-[11px] text-slate-400">
                              Por: <strong className="text-slate-300">{c.reviewedByName || "Henrique CEO"}</strong>
                            </p>
                            {c.reviewedAt && (
                              <p className="text-[10px] text-slate-500">
                                {new Date(c.reviewedAt).toLocaleDateString("pt-BR")} {new Date(c.reviewedAt).toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" })}
                              </p>
                            )}
                          </div>
                        ) : isRejected ? (
                          <div className="space-y-0.5">
                            <span className="px-2 py-0.5 rounded text-[11px] font-bold bg-rose-500/10 text-rose-400 border border-rose-500/20 inline-flex items-center gap-1">
                              <XCircle size={12} /> Acesso Recusado
                            </span>
                            <p className="text-[11px] text-slate-400">
                              Por: <strong className="text-slate-300">{c.reviewedByName || "Suporte HBVision X"}</strong>
                            </p>
                          </div>
                        ) : (
                          <div className="space-y-1.5">
                            <span className="px-2 py-0.5 rounded text-[11px] font-bold bg-amber-500/10 text-amber-400 border border-amber-500/20 inline-flex items-center gap-1 animate-pulse">
                              <Clock size={12} /> Acesso Pendente
                            </span>
                            <div className="flex items-center gap-1.5">
                              <button
                                type="button"
                                onClick={() => setConfirmApproveModal({
                                  contractId: c.id,
                                  clientName: contractorDisplay
                                })}
                                disabled={actionLoading === c.id}
                                className="px-2 py-1 text-[11px] font-bold rounded bg-emerald-600 hover:bg-emerald-500 text-white transition-colors cursor-pointer"
                              >
                                Aceitar
                              </button>
                              <button
                                type="button"
                                onClick={() => setRejectModal({
                                  contractId: c.id,
                                  clientName: contractorDisplay,
                                  reason: "Cadastro em desacordo ou dados fiscais não homologados."
                                })}
                                disabled={actionLoading === c.id}
                                className="px-2 py-1 text-[11px] font-bold rounded bg-rose-600/80 hover:bg-rose-600 text-white transition-colors cursor-pointer"
                              >
                                Recusar
                              </button>
                            </div>
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-4 text-center whitespace-nowrap">
                        <button
                          type="button"
                          onClick={() => openContractModal(c.id)}
                          className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold border border-slate-700 transition-colors"
                        >
                          <FileText size={14} className="text-cyan-400" />
                          Ver Contrato
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          {/* Paginação */}
          {data && data.totalPages > 1 && (
            <div className="p-4 border-t border-slate-800/60 flex items-center justify-between text-xs text-slate-400">
              <span>Página {data.page} de {data.totalPages} ({data.totalItems} contratos)</span>
              <div className="flex items-center gap-2">
                <button
                  disabled={data.page <= 1}
                  onClick={() => setPage(data.page - 1)}
                  className="p-1.5 rounded-lg border border-slate-800 hover:bg-slate-800 disabled:opacity-40"
                >
                  <ChevronLeft size={16} />
                </button>
                <button
                  disabled={data.page >= data.totalPages}
                  onClick={() => setPage(data.page + 1)}
                  className="p-1.5 rounded-lg border border-slate-800 hover:bg-slate-800 disabled:opacity-40"
                >
                  <ChevronRight size={16} />
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {/* Modal de Exibição Integral do Contrato Jurídico com Assinaturas */}
      {selectedContractId && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-sm animate-in fade-in duration-200">
          <div className="relative w-full max-w-4xl max-h-[90vh] bg-slate-900 border border-slate-800 rounded-3xl shadow-2xl flex flex-col overflow-hidden">
            {/* Header do Modal */}
            <div className="p-5 border-b border-slate-800 flex items-center justify-between bg-slate-950/80">
              <div className="flex items-center gap-3">
                <div className="size-10 rounded-xl bg-cyan-500/10 border border-cyan-500/20 grid place-items-center text-cyan-400">
                  <FileText size={20} />
                </div>
                <div>
                  <h3 className="font-bold text-lg text-slate-100 flex items-center gap-2">
                    Contrato Formal HBVision X
                    <span className="text-xs font-mono px-2 py-0.5 rounded bg-cyan-950 text-cyan-400 border border-cyan-800">
                      {contractDetails?.contractNumber || "Carregando..."}
                    </span>
                  </h3>
                  <p className="text-xs text-slate-400">
                    Documento jurídico oficial de prestação de serviços e licenciamento de software SaaS
                  </p>
                </div>
              </div>

              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => window.print()}
                  className="p-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 transition-colors"
                  title="Imprimir Contrato"
                >
                  <Printer size={16} />
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setSelectedContractId(null);
                    setContractDetails(null);
                  }}
                  className="p-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 transition-colors"
                >
                  <X size={16} />
                </button>
              </div>
            </div>

            {/* Corpo do Contrato com Estilo Jurídico Papel */}
            <div className="flex-1 overflow-y-auto p-6 space-y-6">
              {loadingDetails ? (
                <div className="py-20 flex flex-col items-center justify-center gap-3">
                  <div className="size-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin" />
                  <p className="text-xs text-slate-400 font-mono">Carregando instrumento contratual...</p>
                </div>
              ) : contractDetails ? (
                <div className="bg-white text-slate-900 p-8 rounded-2xl shadow-inner font-serif text-sm leading-relaxed max-w-3xl mx-auto space-y-6 border border-slate-300">
                  
                  {/* Cabeçalho do Documento */}
                  <div className="text-center border-b border-slate-300 pb-4">
                    <h2 className="text-base font-extrabold uppercase tracking-wide text-slate-900 font-sans">
                      HBVision X - Plataforma Integrada de Gestão Óptica
                    </h2>
                    <p className="text-xs text-slate-600 font-sans mt-0.5">
                      INSTRUMENTO PARTICULAR DE PRESTAÇÃO DE SERVIÇOS SAAS, LICENCIAMENTO DE SOFTWARE E LGPD
                    </p>
                    <p className="text-xs font-mono text-slate-500 mt-1">
                      Registro de Contrato Nº: {contractDetails.contractNumber}
                    </p>
                  </div>

                  {/* Status de Liberação do Contrato */}
                  <div className="bg-slate-50 border border-slate-200 rounded-xl p-3 text-xs font-sans flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <span className="text-slate-500">Status Operacional: </span>
                      <strong className="uppercase font-bold text-slate-800">{contractDetails.status}</strong>
                    </div>
                    <div>
                      <span className="text-slate-500">Liberação Digital: </span>
                      <strong className="uppercase font-bold text-slate-800">
                        {contractDetails.approvalStatus === "approved" ? "Liberado / Aceito" : contractDetails.approvalStatus === "rejected" ? "Recusado" : "Aguardando Liberação"}
                      </strong>
                    </div>
                    <div>
                      <span className="text-slate-500">Vencimento Escolhido: </span>
                      <strong className="font-bold text-orange-600">Todo dia {contractDetails.billingDay}</strong>
                    </div>
                  </div>

                  {/* Texto Integral das Cláusulas Contratuais */}
                  <div className="whitespace-pre-line text-xs font-sans text-slate-800 leading-relaxed bg-slate-50/50 p-4 rounded-xl border border-slate-100">
                    {contractDetails.termsContent}
                  </div>

                  {/* Bloco Oficial de Assinaturas Digitais */}
                  <div className="pt-8 border-t-2 border-slate-300 font-sans">
                    <p className="text-center text-xs font-bold uppercase tracking-wider text-slate-700 mb-8">
                      Formalização e Evidências de Assinatura Digital
                    </p>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
                      {/* Assinatura Contratada (HBVision X - Henrique CEO) */}
                      <div className="border border-slate-300 rounded-xl p-4 bg-slate-50 flex flex-col justify-between">
                        <div>
                          <div className="flex items-center justify-between">
                            <span className="text-[11px] font-bold text-slate-700 uppercase">Contratada</span>
                            <span className="text-[10px] font-mono px-2 py-0.5 bg-emerald-100 text-emerald-800 rounded font-semibold">
                              Certificado Digital
                            </span>
                          </div>
                          <div className="mt-4 pt-4 border-t border-slate-300">
                            <p className="font-bold text-slate-900 text-sm">HBVision X Tecnologia Ltda.</p>
                            <p className="text-xs text-slate-600">Henrique Buzeto - Diretor Executivo (CEO)</p>
                            <p className="text-[11px] font-mono text-slate-500 mt-1">CNPJ: 50.123.456/0001-89</p>
                          </div>
                        </div>
                        <div className="mt-4 pt-3 border-t border-dashed border-slate-200 text-[10px] text-slate-500 space-y-0.5">
                          <p>Homologado por: <strong>{contractDetails.reviewedByName || "Henrique CEO"}</strong></p>
                          <p>Data de Liberação: <strong>{contractDetails.reviewedAt ? new Date(contractDetails.reviewedAt).toLocaleString("pt-BR") : "Aguardando Liberação"}</strong></p>
                        </div>
                      </div>

                      {/* Assinatura Contratante (Cliente) */}
                      <div className="border border-slate-300 rounded-xl p-4 bg-slate-50 flex flex-col justify-between">
                        <div>
                          <div className="flex items-center justify-between">
                            <span className="text-[11px] font-bold text-slate-700 uppercase">Contratante</span>
                            <span className="text-[10px] font-mono px-2 py-0.5 bg-sky-100 text-sky-800 rounded font-semibold">
                              Aceite Eletrônico
                            </span>
                          </div>
                          <div className="mt-4 pt-4 border-t border-slate-300">
                            <p className="font-bold text-slate-900 text-sm">
                              {contractDetails.contractor?.razaoSocial || "Empresa Contratante"}
                              {contractDetails.contractor?.nomeFantasia ? ` (${contractDetails.contractor.nomeFantasia})` : ""}
                            </p>
                            <p className="text-xs text-slate-600">
                              Representante: {contractDetails.acceptedByName || "Responsável Legal"}
                            </p>
                            <p className="text-[11px] font-mono text-slate-500 mt-1">
                              CNPJ: {formatCnpj(contractDetails.contractor?.cnpj)} | CPF: {formatCpf(contractDetails.acceptedByCpf)}
                            </p>
                          </div>
                        </div>
                        <div className="mt-4 pt-3 border-t border-dashed border-slate-200 text-[10px] text-slate-500 space-y-0.5">
                          <p>Aceite em: <strong>{contractDetails.acceptedAt ? new Date(contractDetails.acceptedAt).toLocaleString("pt-BR") : "Pendente"}</strong></p>
                          <p>Validade Jurídica: <strong>Art. 10, § 2º MP 2.200-2/2001</strong></p>
                        </div>
                      </div>
                    </div>
                  </div>

                </div>
              ) : null}
            </div>

            {/* Rodapé com botões de ação do Suporte / CEO */}
            {contractDetails && (
              <div className="p-4 bg-slate-950 border-t border-slate-800 flex items-center justify-between">
                <div className="text-xs text-slate-400">
                  {contractDetails.approvalStatus === "pending" ? (
                    <span className="text-amber-400 font-semibold flex items-center gap-1.5">
                      <AlertCircle size={14} /> Aguardando liberação operacional de acesso ao sistema
                    </span>
                  ) : contractDetails.approvalStatus === "approved" ? (
                    <span className="text-emerald-400 font-semibold flex items-center gap-1.5">
                      <CheckCircle2 size={14} /> Acesso aceito por {contractDetails.reviewedByName}
                    </span>
                  ) : (
                    <span className="text-rose-400 font-semibold flex items-center gap-1.5">
                      <XCircle size={14} /> Acesso recusado por {contractDetails.reviewedByName}
                    </span>
                  )}
                </div>

                <div className="flex items-center gap-2">
                  {contractDetails.approvalStatus === "pending" && (
                    <>
                      <button
                        type="button"
                        onClick={() => setConfirmApproveModal({
                          contractId: contractDetails.id,
                          clientName: contractDetails.contractor?.razaoSocial || contractDetails.contractNumber
                        })}
                        disabled={actionLoading === contractDetails.id}
                        className="px-4 py-2 text-xs font-bold rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white transition-all shadow-lg shadow-emerald-600/20 cursor-pointer"
                      >
                        Aceitar e Liberar Acesso
                      </button>
                      <button
                        type="button"
                        onClick={() => setRejectModal({
                          contractId: contractDetails.id,
                          clientName: contractDetails.contractor?.razaoSocial || contractDetails.contractNumber,
                          reason: "Cadastro em desacordo ou dados fiscais não homologados."
                        })}
                        disabled={actionLoading === contractDetails.id}
                        className="px-4 py-2 text-xs font-bold rounded-xl bg-rose-600/80 hover:bg-rose-600 text-white transition-all cursor-pointer"
                      >
                        Recusar Acesso
                      </button>
                    </>
                  )}
                  <button
                    type="button"
                    onClick={() => {
                      setSelectedContractId(null);
                      setContractDetails(null);
                    }}
                    className="px-4 py-2 text-xs font-semibold rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-300 transition-colors cursor-pointer"
                  >
                    Fechar
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Modal Customizado HBVisionX: Aceitar / Liberar Acesso */}
      {confirmApproveModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-sm animate-in fade-in duration-200">
          <div className="relative w-full max-w-md bg-slate-900 border border-slate-800 rounded-3xl p-6 shadow-2xl text-center space-y-4">
            <div className="mx-auto size-14 rounded-2xl bg-emerald-500/10 border border-emerald-500/20 grid place-items-center text-emerald-400">
              <CheckCircle2 size={28} />
            </div>

            <div className="space-y-1">
              <h3 className="text-lg font-bold text-slate-100">
                Liberar Acesso à Plataforma?
              </h3>
              <p className="text-xs text-slate-400 leading-relaxed">
                Deseja realmente aceitar e liberar o acesso digital de <strong className="text-slate-200">{confirmApproveModal.clientName}</strong> ao sistema HBVision X?
              </p>
            </div>

            <div className="bg-slate-950/60 border border-slate-800/80 rounded-2xl p-3 text-left space-y-1.5 text-xs text-slate-400">
              <p className="flex items-center gap-1.5 text-emerald-400 font-semibold">
                <ShieldCheck size={14} /> Ativação Imediata da Licença
              </p>
              <p className="text-[11px] text-slate-500 leading-normal">
                O cliente terá acesso completo ao período de 30 dias gratuitos e poderá fazer login imediatamente no painel.
              </p>
            </div>

            <div className="flex items-center gap-2 pt-2">
              <button
                type="button"
                onClick={() => setConfirmApproveModal(null)}
                disabled={actionLoading === confirmApproveModal.contractId}
                className="flex-1 py-2.5 rounded-xl border border-slate-800 bg-slate-800/50 hover:bg-slate-800 text-slate-300 text-xs font-semibold transition-colors"
              >
                Cancelar
              </button>
              <button
                type="button"
                onClick={() => executeApprove(confirmApproveModal.contractId)}
                disabled={actionLoading === confirmApproveModal.contractId}
                className="flex-1 py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold transition-all shadow-lg shadow-emerald-600/25 disabled:opacity-50"
              >
                {actionLoading === confirmApproveModal.contractId ? "Liberando..." : "Sim, Liberar Acesso"}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal Customizado HBVisionX: Recusar Acesso */}
      {rejectModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-sm animate-in fade-in duration-200">
          <div className="relative w-full max-w-md bg-slate-900 border border-slate-800 rounded-3xl p-6 shadow-2xl text-left space-y-4">
            <div className="flex items-center gap-3">
              <div className="size-12 rounded-2xl bg-rose-500/10 border border-rose-500/20 grid place-items-center text-rose-400">
                <XCircle size={24} />
              </div>
              <div>
                <h3 className="text-base font-bold text-slate-100">
                  Recusar Acesso
                </h3>
                <p className="text-xs text-slate-400">
                  {rejectModal.clientName}
                </p>
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Motivo da Recusa (Registrado no Contrato):
              </label>
              <textarea
                value={rejectModal.reason}
                onChange={(e) => setRejectModal({ ...rejectModal, reason: e.target.value })}
                rows={3}
                placeholder="Informe o motivo da recusa de acesso..."
                className="w-full p-3 bg-slate-950 border border-slate-800 rounded-xl text-xs text-slate-200 placeholder-slate-500 focus:outline-none focus:border-rose-500 transition-colors"
              />
            </div>

            <div className="flex items-center gap-2 pt-1">
              <button
                type="button"
                onClick={() => setRejectModal(null)}
                disabled={actionLoading === rejectModal.contractId}
                className="flex-1 py-2.5 rounded-xl border border-slate-800 bg-slate-800/50 hover:bg-slate-800 text-slate-300 text-xs font-semibold transition-colors"
              >
                Voltar
              </button>
              <button
                type="button"
                onClick={() => executeReject(rejectModal.contractId, rejectModal.reason)}
                disabled={actionLoading === rejectModal.contractId}
                className="flex-1 py-2.5 rounded-xl bg-rose-600 hover:bg-rose-500 text-white text-xs font-bold transition-all shadow-lg shadow-rose-600/25 disabled:opacity-50"
              >
                {actionLoading === rejectModal.contractId ? "Recusando..." : "Confirmar Recusa"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
