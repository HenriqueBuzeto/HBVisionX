"use client";

import React, { useState, useEffect } from "react";
import { 
  History, 
  Search, 
  Filter, 
  ChevronLeft, 
  ChevronRight,
  ShieldAlert,
  User,
  Clock,
  Terminal
} from "lucide-react";

interface AuditLogDto {
  id: string;
  internalAdminUserId: string | null;
  action: string;
  targetEntity: string;
  targetId: string;
  description: string;
  ipAddress: string;
  createdAt: string;
  oldValues: string;
  newValues: string;
}

interface PagedResult {
  items: AuditLogDto[];
  totalItems: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export default function AdminAuditPage() {
  const [data, setData] = useState<PagedResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [actionFilter, setActionFilter] = useState("");
  const [page, setPage] = useState(1);

  async function fetchAuditLogs() {
    setLoading(true);
    try {
      const token = localStorage.getItem("admin_token");
      let url = `/api/admin-saas/ceo/audit-logs?page=${page}&pageSize=25`;
      if (actionFilter) url += `&action=${encodeURIComponent(actionFilter)}`;

      const response = await fetch(url, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });

      if (!response.ok) {
        throw new Error("Erro ao listar trilha de auditoria.");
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
    fetchAuditLogs();
  }, [page]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    fetchAuditLogs();
  };

  return (
    <div className="space-y-8 animate-in fade-in duration-300">
      <div>
        <div className="flex items-center gap-2">
          <span className="px-2 py-0.5 rounded text-[10px] font-mono font-bold uppercase bg-cyan-950 text-cyan-400 border border-cyan-800/40">
            Control Plane Security
          </span>
        </div>
        <h1 className="text-3xl font-bold tracking-tight bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent mt-1">
          Trilha de Auditoria Administrativa
        </h1>
        <p className="text-slate-400 text-sm mt-1">
          Registro imutável de todas as ações críticas executadas pelo CEO, financeiro e suporte no Control Plane.
        </p>
      </div>

      {/* Barra de Filtro */}
      <div className="bg-slate-900/40 border border-slate-800 p-4 rounded-2xl flex flex-col md:flex-row gap-4 justify-between items-center">
        <form onSubmit={handleSearchSubmit} className="relative w-full md:w-96">
          <Search className="absolute left-3.5 top-3 text-slate-500" size={16} />
          <input
            type="text"
            placeholder="Filtrar por ação (ex: tenant, invoice, supervisor)..."
            value={actionFilter}
            onChange={(e) => setActionFilter(e.target.value)}
            className="w-full pl-10 pr-4 py-2 bg-slate-950 border border-slate-800 rounded-xl text-sm text-slate-200 placeholder-slate-500 focus:outline-none focus:border-cyan-500 transition-colors"
          />
        </form>
      </div>

      {loading ? (
        <div className="flex flex-col items-center justify-center py-20 gap-4">
          <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
          <p className="text-sm text-slate-400">Carregando trilha de auditoria...</p>
        </div>
      ) : error ? (
        <div className="p-6 border border-red-500/20 bg-red-950/20 text-red-400 rounded-xl text-center">
          <p className="text-sm font-semibold">{error}</p>
        </div>
      ) : (
        <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-950/60 text-slate-400 text-xs uppercase font-mono border-b border-slate-800">
              <tr>
                <th className="py-3 px-4">Ação</th>
                <th className="py-3 px-4">Entidade Alvo</th>
                <th className="py-3 px-4">Descrição da Operação</th>
                <th className="py-3 px-4">IP / Origem</th>
                <th className="py-3 px-4">Data / Hora</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {data?.items.length === 0 ? (
                <tr>
                  <td colSpan={5} className="py-12 text-center text-slate-500">Nenhum registro de auditoria encontrado.</td>
                </tr>
              ) : data?.items.map((log) => (
                <tr key={log.id} className="hover:bg-slate-800/20">
                  <td className="py-3 px-4 font-mono font-bold text-cyan-400 text-xs">{log.action}</td>
                  <td className="py-3 px-4 font-mono text-slate-400 text-xs">{log.targetEntity}</td>
                  <td className="py-3 px-4 text-slate-200 text-xs">{log.description}</td>
                  <td className="py-3 px-4 font-mono text-slate-500 text-[11px]">{log.ipAddress}</td>
                  <td className="py-3 px-4 text-slate-400 text-xs whitespace-nowrap">
                    {new Date(log.createdAt).toLocaleString("pt-BR")}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          {/* Paginação */}
          {data && data.totalPages > 1 && (
            <div className="p-4 border-t border-slate-800/60 flex items-center justify-between text-xs text-slate-400">
              <span>Página {data.page} de {data.totalPages} ({data.totalItems} registros)</span>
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
    </div>
  );
}
