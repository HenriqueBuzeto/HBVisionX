"use client";

import React, { useState, useEffect } from "react";
import { 
  Building2, 
  Search, 
  Filter, 
  ArrowLeft, 
  ChevronLeft, 
  ChevronRight,
  Eye, 
  ShieldAlert,
  AlertCircle
} from "lucide-react";
import Link from "next/link";

interface Tenant {
  id: string;
  name: string;
  status: string;
  subscriptionStatus: string;
  cnpjRoot: string | null;
  cnpj: string | null;
  billingEmail: string | null;
  domainSlug: string | null;
  planCode: string | null;
  createdAt: string;
  nextBillingAt: string | null;
  trialEndsAt: string | null;
}

function formatCnpj(v: string | null | undefined): string {
  if (!v) return "-";
  const clean = v.replace(/\D/g, "");
  if (clean.length !== 14) return v;
  return clean.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, "$1.$2.$3/$4-$5");
}

interface PagedResult {
  items: Tenant[];
  totalItems: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export default function AdminTenantsPage() {
  const [data, setData] = useState<PagedResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);

  async function fetchTenants() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      let url = `/api/admin-saas/tenants?page=${page}&pageSize=10`;
      if (search) url += `&search=${encodeURIComponent(search)}`;
      if (status) url += `&status=${encodeURIComponent(status)}`;

      const response = await fetch(url, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });

      if (!response.ok) {
        if (response.status === 403) {
          throw new Error("Acesso negado. Você não possui a permissão 'admin.tenants.view'.");
        }
        throw new Error("Erro ao listar tenants.");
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
    fetchTenants();
  }, [page, status]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchTenants();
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

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent">
            Empresas / Tenants Reais
          </h1>
          <p className="text-slate-400 text-sm mt-1">Gerencie o acesso, assinaturas e status operacionais das óticas.</p>
        </div>
      </div>

      {/* Barra de Filtros e Busca */}
      <div className="bg-slate-900/40 border border-slate-800 p-4 rounded-xl">
        <form onSubmit={handleSearchSubmit} className="flex flex-col md:flex-row gap-4 items-center justify-between">
          <div className="relative w-full md:max-w-md">
            <Search className="absolute left-3 top-2.5 text-slate-500 h-4.5 w-4.5" />
            <input 
              type="text" 
              placeholder="Buscar por Nome, CNPJ..." 
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="pl-10 pr-4 py-2 w-full text-sm bg-slate-950 border border-slate-800 rounded-lg text-slate-200 placeholder-slate-500 focus:outline-none focus:border-cyan-500/50 transition-colors"
            />
          </div>

          <div className="flex w-full md:w-auto gap-4 items-center justify-end">
            <div className="flex items-center gap-2 text-slate-400 text-sm">
              <Filter size={16} />
              <span>Filtrar por:</span>
            </div>
            <select
              value={status}
              onChange={(e) => {
                setStatus(e.target.value);
                setPage(1);
              }}
              className="px-3 py-2 text-sm bg-slate-950 border border-slate-800 rounded-lg text-slate-300 focus:outline-none focus:border-cyan-500/50 transition-colors"
            >
              <option value="">Todos os Status</option>
              <option value="active">Ativos</option>
              <option value="trialing">Trial</option>
              <option value="overdue">Atrasados</option>
              <option value="blocked">Bloqueados</option>
              <option value="suspended">Suspensos</option>
            </select>

            <button 
              type="submit" 
              className="px-4 py-2 text-xs font-semibold bg-cyan-600 hover:bg-cyan-500 text-slate-950 rounded-lg transition-colors"
            >
              Filtrar
            </button>
          </div>
        </form>
      </div>

      {error && (
        <div className="p-4 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl flex items-center gap-3">
          <AlertCircle size={18} />
          <p className="text-sm font-medium">{error}</p>
        </div>
      )}

      {/* Tabela de Dados */}
      {loading ? (
        <div className="flex flex-col items-center justify-center py-20 gap-4">
          <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
          <p className="text-sm text-slate-400">Consultando base de dados real...</p>
        </div>
      ) : (
        <div className="bg-slate-900/20 border border-slate-900 rounded-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-slate-900 bg-slate-900/30 text-slate-400 text-xs font-semibold uppercase tracking-wider">
                  <th className="px-6 py-4">Ótica / Empresa</th>
                  <th className="px-6 py-4">CNPJ</th>
                  <th className="px-6 py-4">Plano</th>
                  <th className="px-6 py-4">Criado em</th>
                  <th className="px-6 py-4">Status Acesso</th>
                  <th className="px-6 py-4 text-right">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-900 text-sm text-slate-300">
                {data && data.items.length > 0 ? (
                  data.items.map((tenant) => (
                    <tr key={tenant.id} className="hover:bg-slate-900/10 transition-colors">
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-3">
                          <div className="h-8 w-8 rounded-lg bg-slate-800 border border-slate-700 flex items-center justify-center text-slate-400">
                            <Building2 size={16} />
                          </div>
                          <div>
                            <p className="font-semibold text-slate-200">{tenant.name}</p>
                            <p className="text-xs text-slate-500">{tenant.billingEmail}</p>
                          </div>
                        </div>
                      </td>
                      <td className="px-6 py-4 font-mono text-xs text-slate-300 font-medium">
                        {formatCnpj(tenant.cnpj || tenant.cnpjRoot)}
                      </td>
                      <td className="px-6 py-4 text-xs font-semibold text-slate-400">
                        {tenant.planCode ? tenant.planCode.toUpperCase() : "BÁSICO"}
                      </td>
                      <td className="px-6 py-4 text-xs text-slate-400">
                        {new Date(tenant.createdAt).toLocaleDateString("pt-BR")}
                      </td>
                      <td className="px-6 py-4">
                        <span className={`inline-flex items-center px-2 py-0.5 rounded-full text-xs font-semibold border ${getStatusColor(tenant.status, tenant.subscriptionStatus)}`}>
                          {getStatusLabel(tenant.status, tenant.subscriptionStatus)}
                        </span>
                      </td>
                      <td className="px-6 py-4 text-right">
                        <Link 
                          href={`/adminhbvisionx/tenants/${tenant.id}`}
                          className="inline-flex items-center gap-1.5 px-3 py-1.5 bg-slate-800 hover:bg-slate-750 border border-slate-700 text-xs font-bold text-slate-200 rounded-lg transition-colors"
                        >
                          <Eye size={12} />
                          <span>Detalhes</span>
                        </Link>
                      </td>
                    </tr>
                  ))
                ) : (
                  <tr>
                    <td colSpan={6} className="px-6 py-10 text-center text-slate-500">
                      Nenhuma empresa real encontrada para os filtros aplicados.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          {/* Paginação */}
          {data && data.totalPages > 1 && (
            <div className="bg-slate-900/30 px-6 py-4 border-t border-slate-900 flex items-center justify-between text-xs text-slate-400">
              <p>Exibindo página <span className="text-slate-200 font-semibold">{data.page}</span> de <span className="text-slate-200 font-semibold">{data.totalPages}</span> ({data.totalItems} empresas no total)</p>
              <div className="flex gap-2">
                <button
                  onClick={() => setPage(p => Math.max(p - 1, 1))}
                  disabled={page === 1}
                  className="p-1.5 bg-slate-800 hover:bg-slate-750 disabled:opacity-40 text-slate-200 border border-slate-700 rounded-lg transition-colors"
                >
                  <ChevronLeft size={16} />
                </button>
                <button
                  onClick={() => setPage(p => Math.min(p + 1, data.totalPages))}
                  disabled={page === data.totalPages}
                  className="p-1.5 bg-slate-800 hover:bg-slate-750 disabled:opacity-40 text-slate-200 border border-slate-700 rounded-lg transition-colors"
                >
                  <ChevronRight size={16} />
                </button>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
