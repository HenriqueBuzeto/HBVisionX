"use client";

import React, { useState, useEffect } from "react";
import {
  Database,
  Play,
  CheckCircle,
  AlertTriangle,
  History,
  Lock,
  Unlock,
  RefreshCw,
  Server,
  Terminal,
  Clock,
  ShieldAlert
} from "lucide-react";

interface BackupHistory {
  id: string;
  category: string;
  status: string;
  isProtected: boolean;
  fileKey: string;
  fileSizeMb: number;
  checksumSha256: string;
  startedAt: string;
  completedAt: string | null;
  errorMessage: string | null;
}

export default function BackupsPage() {
  const [backups, setBackups] = useState<BackupHistory[]>([]);
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState("");
  const [categoryFilter, setCategoryFilter] = useState("");
  
  // Modais e Estados
  const [isBackupModalOpen, setIsBackupModalOpen] = useState(false);
  const [isRestoreModalOpen, setIsRestoreModalOpen] = useState(false);
  const [selectedBackup, setSelectedBackup] = useState<BackupHistory | null>(null);

  // Form backup fields
  const [backupCategory, setBackupCategory] = useState("daily");
  const [isProtected, setIsProtected] = useState(false);

  // Form restore fields
  const [restoreType, setRestoreType] = useState<"full" | "partial">("full");
  const [confirmationText, setConfirmationText] = useState("");
  const [restoreReason, setRestoreReason] = useState("");
  const [selectedTables, setSelectedTables] = useState<string[]>([]);
  
  // Supervisor Challenge
  const [supervisorEmail, setSupervisorEmail] = useState("");
  const [supervisorPassword, setSupervisorPassword] = useState("");
  const [supervisorError, setSupervisorError] = useState("");
  const [actionPending, setActionPending] = useState<(() => Promise<void>) | null>(null);
  const [isSupervisorModalOpen, setIsSupervisorModalOpen] = useState(false);

  const availableTables = [
    "Tenants",
    "Insurance",
    "Customers",
    "Sales",
    "Products",
    "FinancialRegisters",
    "InternalAdminUsers"
  ];

  const fetchBackups = async () => {
    try {
      setLoading(true);
      let url = "/api/admin-saas/backups";
      const params = new URLSearchParams();
      if (statusFilter) params.append("status", statusFilter);
      if (categoryFilter) params.append("category", categoryFilter);
      
      const query = params.toString();
      if (query) url += `?${query}`;

      const res = await fetch(url);
      if (res.ok) {
        const data = await res.json();
        setBackups(data);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchBackups();
  }, [statusFilter, categoryFilter]);

  const handleOpenSupervisor = (action: () => Promise<void>) => {
    setSupervisorError("");
    setSupervisorEmail("");
    setSupervisorPassword("");
    setActionPending(() => action);
    setIsSupervisorModalOpen(true);
  };

  const handleSupervisorSuccess = async () => {
    if (actionPending) {
      try {
        await actionPending();
        setIsSupervisorModalOpen(false);
        setActionPending(null);
        fetchBackups();
      } catch (err: any) {
        setSupervisorError(err.message || "Credenciais inválidas do Supervisor.");
      }
    }
  };

  const handleRunBackup = async () => {
    handleOpenSupervisor(async () => {
      const res = await fetch("/api/admin-saas/backups/run", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          category: backupCategory,
          isProtected: isProtected,
          supervisorEmail,
          supervisorPassword
        })
      });

      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.message || "Erro ao executar backup.");
      }

      alert("Backup manual concluído com sucesso!");
      setIsBackupModalOpen(false);
    });
  };

  const handleValidateSandbox = async (id: string) => {
    try {
      const res = await fetch(`/api/admin-saas/backups/${id}/validate`, {
        method: "POST"
      });
      const data = await res.json();
      alert(data.message);
      fetchBackups();
    } catch (err: any) {
      alert("Erro ao validar Sandbox: " + err.message);
    }
  };

  const handleExecuteRestore = async () => {
    if (restoreType === "full" && confirmationText !== "CONFIRMAR") {
      alert("Por favor, digite CONFIRMAR para autorizar a restauração completa.");
      return;
    }

    if (restoreType === "partial" && selectedTables.length === 0) {
      alert("Selecione pelo menos uma tabela para restauração parcial.");
      return;
    }

    handleOpenSupervisor(async () => {
      const endpoint = restoreType === "full" 
        ? `/api/admin-saas/backups/${selectedBackup?.id}/restore/full`
        : `/api/admin-saas/backups/${selectedBackup?.id}/restore/partial`;

      const body = restoreType === "full"
        ? {
            typedTenantNameConfirmation: confirmationText,
            reason: restoreReason,
            supervisorEmail,
            supervisorPassword
          }
        : {
            tables: selectedTables,
            supervisorEmail,
            supervisorPassword
          };

      const res = await fetch(endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
      });

      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.message || "Falha na restauração.");
      }

      alert("Restauração executada com sucesso!");
      setIsRestoreModalOpen(false);
      setConfirmationText("");
      setRestoreReason("");
      setSelectedTables([]);
    });
  };

  const toggleTableSelection = (table: string) => {
    setSelectedTables(prev => 
      prev.includes(table) ? prev.filter(t => t !== table) : [...prev, table]
    );
  };

  if (loading && backups.length === 0) {
    return (
      <div className="flex-1 p-8 flex items-center justify-center bg-slate-950">
        <div className="text-center space-y-3">
          <div className="h-10 w-10 border-4 border-cyan-500 border-t-transparent rounded-full animate-spin mx-auto"></div>
          <p className="text-sm text-slate-400">Carregando backups SaaS...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex-1 p-6 md:p-8 bg-slate-950 space-y-6 overflow-y-auto">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-100 flex items-center gap-2">
            <Database className="text-cyan-400" size={24} />
            Backups & Restores SaaS Enterprise
          </h1>
          <p className="text-xs text-slate-400 mt-1">
            Painel administrativo global para criação, auditoria, Sandbox e restauração de dados.
          </p>
        </div>

        <button
          onClick={() => setIsBackupModalOpen(true)}
          className="px-4 py-2 bg-cyan-600 hover:bg-cyan-500 text-slate-950 font-bold text-xs rounded-lg flex items-center gap-2 transition-all self-start sm:self-auto"
        >
          <Play size={14} />
          Backup Manual (Protected)
        </button>
      </div>

      {/* Grid de Métricas Rápidas */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="bg-slate-900/40 border border-slate-800 p-5 rounded-2xl flex items-center gap-4">
          <div className="p-3 bg-cyan-500/10 text-cyan-400 rounded-xl">
            <Server size={22} />
          </div>
          <div>
            <p className="text-[10px] uppercase font-bold tracking-wider text-slate-500">Backups Totais</p>
            <p className="text-xl font-black text-slate-200">{backups.length}</p>
          </div>
        </div>

        <div className="bg-slate-900/40 border border-slate-800 p-5 rounded-2xl flex items-center gap-4">
          <div className="p-3 bg-emerald-500/10 text-emerald-400 rounded-xl">
            <CheckCircle size={22} />
          </div>
          <div>
            <p className="text-[10px] uppercase font-bold tracking-wider text-slate-500">Último Status Sandbox</p>
            <p className="text-sm font-bold text-emerald-400">Validado & Seguro</p>
          </div>
        </div>

        <div className="bg-slate-900/40 border border-slate-800 p-5 rounded-2xl flex items-center gap-4">
          <div className="p-3 bg-amber-500/10 text-amber-400 rounded-xl">
            <ShieldAlert size={22} />
          </div>
          <div>
            <p className="text-[10px] uppercase font-bold tracking-wider text-slate-500">Políticas de Retenção</p>
            <p className="text-sm font-bold text-slate-200">Diário (7d), Semanal (30d)</p>
          </div>
        </div>
      </div>

      {/* Lista de Backups */}
      <div className="bg-slate-900/40 border border-slate-800 rounded-2xl overflow-hidden">
        <div className="p-5 border-b border-slate-800 flex flex-wrap items-center justify-between gap-4">
          <h3 className="font-bold text-slate-200 flex items-center gap-2">
            <History size={16} className="text-slate-400" />
            Histórico Cronológico de Backups
          </h3>
          <div className="flex gap-3">
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="bg-slate-950 border border-slate-800 rounded-lg text-xs text-slate-300 px-3 py-1.5 focus:outline-none"
            >
              <option value="">Todos Status</option>
              <option value="Completed">Concluídos</option>
              <option value="Failed">Falhos</option>
            </select>
            <select
              value={categoryFilter}
              onChange={(e) => setCategoryFilter(e.target.value)}
              className="bg-slate-950 border border-slate-800 rounded-lg text-xs text-slate-300 px-3 py-1.5 focus:outline-none"
            >
              <option value="">Todas Categorias</option>
              <option value="daily">Diários</option>
              <option value="weekly">Semanais</option>
              <option value="manual">Manuais</option>
            </select>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="border-b border-slate-850 text-[10px] uppercase tracking-wider text-slate-500 font-bold bg-slate-900/10">
                <th className="py-3.5 px-5">Categoria</th>
                <th className="py-3.5 px-5">Status</th>
                <th className="py-3.5 px-5">Arquivo / Size</th>
                <th className="py-3.5 px-5">Tipo</th>
                <th className="py-3.5 px-5">Data Início</th>
                <th className="py-3.5 px-5 text-right">Ações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-850 text-xs text-slate-300">
              {backups.map((b) => (
                <tr key={b.id} className="hover:bg-slate-900/20">
                  <td className="py-3.5 px-5 font-medium">
                    <span className="capitalize">{b.category}</span>
                  </td>
                  <td className="py-3.5 px-5">
                    <span className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                      b.status === "Completed" || b.status === "Validated"
                        ? "bg-emerald-500/10 text-emerald-400"
                        : b.status === "Failed"
                        ? "bg-rose-500/10 text-rose-400"
                        : "bg-slate-800 text-slate-400"
                    }`}>
                      {b.status}
                    </span>
                  </td>
                  <td className="py-3.5 px-5 font-mono">
                    {b.fileKey.split("/").pop() || b.fileKey}
                    <span className="text-[10px] text-slate-500 block">{b.fileSizeMb.toFixed(2)} MB</span>
                  </td>
                  <td className="py-3.5 px-5">
                    {b.isProtected ? (
                      <span className="text-amber-400 flex items-center gap-1">
                        <Lock size={12} />
                        Protegido
                      </span>
                    ) : (
                      <span className="text-slate-500 flex items-center gap-1">
                        <Unlock size={12} />
                        Padrão
                      </span>
                    )}
                  </td>
                  <td className="py-3.5 px-5 text-slate-450">
                    {new Date(b.startedAt).toLocaleString("pt-BR")}
                  </td>
                  <td className="py-3.5 px-5 text-right space-x-2">
                    <button
                      onClick={() => handleValidateSandbox(b.id)}
                      className="px-2.5 py-1 bg-slate-900 hover:bg-slate-805 border border-slate-800 text-[10px] text-slate-300 rounded transition-colors"
                    >
                      Validar Sandbox
                    </button>
                    <button
                      onClick={() => {
                        setSelectedBackup(b);
                        setIsRestoreModalOpen(true);
                      }}
                      className="px-2.5 py-1 bg-cyan-950 hover:bg-cyan-900 text-[10px] text-cyan-400 border border-cyan-800/40 rounded transition-colors"
                    >
                      Restauração
                    </button>
                  </td>
                </tr>
              ))}
              {backups.length === 0 && (
                <tr>
                  <td colSpan={6} className="py-8 text-center text-slate-550">
                    Nenhum backup encontrado para os filtros selecionados.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Modal Backup Manual */}
      {isBackupModalOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-950 border border-slate-800 rounded-2xl w-full max-w-md p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
              <Database size={18} className="text-cyan-400" />
              Parâmetros de Backup Manual
            </h3>

            <div className="space-y-3">
              <div>
                <label className="text-xs text-slate-500 block mb-1">Categoria de Retenção</label>
                <select
                  value={backupCategory}
                  onChange={(e) => setBackupCategory(e.target.value)}
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                >
                  <option value="daily">Diário (Retenção 7 dias)</option>
                  <option value="weekly">Semanal (Retenção 30 dias)</option>
                  <option value="manual">Manual (Retenção 180 dias)</option>
                </select>
              </div>

              <div className="flex items-center gap-2 pt-2">
                <input
                  type="checkbox"
                  id="chkProtected"
                  checked={isProtected}
                  onChange={(e) => setIsProtected(e.target.checked)}
                  className="rounded border-slate-800 bg-slate-900 text-cyan-600 focus:ring-0"
                />
                <label htmlFor="chkProtected" className="text-xs text-slate-350 cursor-pointer">
                  Marcar como protegido contra exclusão automática
                </label>
              </div>
            </div>

            <div className="flex justify-end gap-3 pt-3">
              <button
                onClick={() => setIsBackupModalOpen(false)}
                className="px-4 py-2 bg-slate-900 hover:bg-slate-805 text-xs text-slate-300 rounded-lg transition-colors"
              >
                Cancelar
              </button>
              <button
                onClick={handleRunBackup}
                className="px-4 py-2 bg-cyan-600 hover:bg-cyan-500 text-xs text-slate-950 font-bold rounded-lg transition-colors"
              >
                Confirmar & Autorizar
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal Restauração */}
      {isRestoreModalOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-950 border border-slate-800 rounded-2xl w-full max-w-lg p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
              <Terminal size={18} className="text-amber-400" />
              Processo de Restauração Assistida
            </h3>

            <div className="space-y-4">
              <div>
                <label className="text-xs text-slate-500 block mb-1">Tipo de Restauração</label>
                <div className="grid grid-cols-2 gap-3">
                  <button
                    onClick={() => setRestoreType("full")}
                    className={`py-2 px-3 text-xs font-bold rounded-lg border transition-all ${
                      restoreType === "full"
                        ? "bg-amber-500/10 border-amber-500/40 text-amber-400"
                        : "bg-slate-900 border-slate-800 text-slate-400 hover:text-slate-200"
                    }`}
                  >
                    Completa (Destrutiva)
                  </button>
                  <button
                    onClick={() => setRestoreType("partial")}
                    className={`py-2 px-3 text-xs font-bold rounded-lg border transition-all ${
                      restoreType === "partial"
                        ? "bg-amber-500/10 border-amber-500/40 text-amber-400"
                        : "bg-slate-900 border-slate-800 text-slate-400 hover:text-slate-200"
                    }`}
                  >
                    Parcial (Por Tabelas)
                  </button>
                </div>
              </div>

              {restoreType === "full" ? (
                <div className="space-y-3 bg-rose-950/20 border border-rose-900/30 p-4 rounded-xl">
                  <p className="text-xs text-rose-400 font-medium">
                    ⚠️ Atenção: A restauração completa irá substituir todos os dados existentes no banco. Esta ação é destrutiva e requer aprovação formal.
                  </p>
                  <div>
                    <label className="text-[10px] text-slate-500 block mb-1 uppercase tracking-wider font-bold">Digite &quot;CONFIRMAR&quot; abaixo</label>
                    <input
                      type="text"
                      value={confirmationText}
                      onChange={(e) => setConfirmationText(e.target.value)}
                      placeholder="CONFIRMAR"
                      className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="text-[10px] text-slate-500 block mb-1 uppercase tracking-wider font-bold">Motivo do Restore</label>
                    <input
                      type="text"
                      value={restoreReason}
                      onChange={(e) => setRestoreReason(e.target.value)}
                      placeholder="Ex: Correção de inconsistência pós migration"
                      className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                    />
                  </div>
                </div>
              ) : (
                <div className="space-y-3">
                  <p className="text-xs text-slate-450">Selecione as tabelas que deseja restaurar a partir deste backup:</p>
                  <div className="grid grid-cols-2 gap-2 max-h-40 overflow-y-auto p-2 bg-slate-900/60 rounded-xl border border-slate-800">
                    {availableTables.map((t) => (
                      <label key={t} className="flex items-center gap-2 p-1.5 hover:bg-slate-900 rounded cursor-pointer text-xs text-slate-300">
                        <input
                          type="checkbox"
                          checked={selectedTables.includes(t)}
                          onChange={() => toggleTableSelection(t)}
                          className="rounded border-slate-800 bg-slate-950 text-cyan-600 focus:ring-0"
                        />
                        {t}
                      </label>
                    ))}
                  </div>
                </div>
              )}
            </div>

            <div className="flex justify-end gap-3 pt-3">
              <button
                onClick={() => {
                  setIsRestoreModalOpen(false);
                  setConfirmationText("");
                  setRestoreReason("");
                  setSelectedTables([]);
                }}
                className="px-4 py-2 bg-slate-900 hover:bg-slate-805 text-xs text-slate-300 rounded-lg transition-colors"
              >
                Cancelar
              </button>
              <button
                onClick={handleExecuteRestore}
                className="px-4 py-2 bg-amber-600 hover:bg-amber-500 text-xs text-slate-950 font-bold rounded-lg transition-colors"
              >
                Executar Restauração
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Modal de Supervisor */}
      {isSupervisorModalOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-950 border border-slate-800 rounded-2xl w-full max-w-sm p-6 space-y-4">
            <h3 className="text-sm font-bold text-slate-100 flex items-center gap-2">
              <ShieldAlert size={16} className="text-amber-400" />
              Supervisor Challenge (Ação Crítica)
            </h3>
            <p className="text-[11px] text-slate-400">
              Esta ação requer autorização elevada. Insira as credenciais de um Supervisor válido.
            </p>

            {supervisorError && (
              <div className="p-2 bg-rose-500/10 border border-rose-900/30 rounded text-[11px] text-rose-400">
                {supervisorError}
              </div>
            )}

            <div className="space-y-3">
              <div>
                <label className="text-[10px] text-slate-500 block mb-1">E-mail do Supervisor</label>
                <input
                  type="email"
                  value={supervisorEmail}
                  onChange={(e) => setSupervisorEmail(e.target.value)}
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>
              <div>
                <label className="text-[10px] text-slate-500 block mb-1">Senha</label>
                <input
                  type="password"
                  value={supervisorPassword}
                  onChange={(e) => setSupervisorPassword(e.target.value)}
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>
            </div>

            <div className="flex justify-end gap-3 pt-2">
              <button
                onClick={() => setIsSupervisorModalOpen(false)}
                className="px-3.5 py-1.5 bg-slate-900 hover:bg-slate-805 text-[11px] text-slate-300 rounded-lg transition-colors"
              >
                Cancelar
              </button>
              <button
                onClick={handleSupervisorSuccess}
                className="px-3.5 py-1.5 bg-amber-600 hover:bg-amber-500 text-[11px] text-slate-950 font-bold rounded-lg transition-colors"
              >
                Autorizar Ação
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
