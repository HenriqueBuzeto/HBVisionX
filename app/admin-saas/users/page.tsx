"use client";

import React, { useState, useEffect } from "react";
import { 
  Shield, 
  UserPlus, 
  Search, 
  Mail, 
  Key, 
  CheckCircle2, 
  XCircle, 
  Clock, 
  Lock, 
  ShieldCheck,
  UserCheck,
  Edit2,
  Check,
  X
} from "lucide-react";

interface AdminUserDto {
  id: string;
  name: string;
  email: string;
  status: string;
  mfaEnabled: boolean;
  createdAt: string;
  lastLoginAt: string | null;
  permissions: string[];
}

const AVAILABLE_PERMISSIONS: { key: string; label: string; group: string; desc: string }[] = [
  { key: "admin.dashboard.view", label: "Dashboard CEO & KPIs", group: "Dashboard", desc: "Acessar métricas financeiras, MRR e gráficos" },
  { key: "admin.tenants.view", label: "Visualizar Empresas", group: "Empresas", desc: "Ver listagem e detalhes das óticas clientes" },
  { key: "admin.tenants.manage", label: "Gerenciar Empresas", group: "Empresas", desc: "Cadastrar e editar dados de empresas/filiais" },
  { key: "admin.tenants.manage_status", label: "Bloquear / Ativar Empresas", group: "Empresas", desc: "Suspender ou liberar acesso de tenants" },
  { key: "admin.finance.view", label: "Visualizar Financeiro", group: "Financeiro", desc: "Consultar faturas, mensalidades e balanços" },
  { key: "admin.finance.commercial_discount", label: "Aplicar Descontos", group: "Financeiro", desc: "Conceder descontos comerciais em mensalidades" },
  { key: "admin.finance.cancel_invoice", label: "Cancelar Cobranças", group: "Financeiro", desc: "Efetuar cancelamento lógico de faturas" },
  { key: "admin.finance.manual_settlement", label: "Baixa Manual de Faturas", group: "Financeiro", desc: "Registrar quitação manual de cobrança" },
  { key: "admin.finance.trust_release", label: "Modo Confiança (72h)", group: "Financeiro", desc: "Conceder prazo emergencial de regularização" },
  { key: "admin.backups.view", label: "Visualizar Backups", group: "Operações", desc: "Consultar rotinas e snapshots de backup" },
  { key: "admin.backups.manage", label: "Gerenciar Backups", group: "Operações", desc: "Executar restauração e backups manuais" },
  { key: "admin.migrations.view", label: "Visualizar Migração", group: "Migração", desc: "Ver projetos de migração de legado" },
  { key: "admin.migrations.map_tables", label: "Mapear Tabelas Migração", group: "Migração", desc: "Configurar ETL e mapeamento de dados" },
  { key: "admin.coupons.view", label: "Visualizar Cupons", group: "Comercial", desc: "Consultar lista e regras de cupons promocionais" },
  { key: "admin.coupons.manage", label: "Gerenciar Cupons (CEO)", group: "Comercial", desc: "Criar, editar e inativar cupons de desconto HBVision X" },
  { key: "admin.users.view", label: "Visualizar Usuários", group: "Equipe", desc: "Ver membros da equipe administrativa" },
  { key: "admin.users.create", label: "Criar Administradores", group: "Equipe", desc: "Cadastrar novos colaboradores de suporte" },
  { key: "admin.users.manage_permissions", label: "Gerenciar Permissões e Perfis", group: "Equipe", desc: "Alterar permissões soberanas e dados de equipe" },
  { key: "admin.audit.view", label: "Trilha de Auditoria", group: "Segurança", desc: "Auditar logs e ações críticas de equipe" },
  { key: "admin.observability.view", label: "Observabilidade & Health", group: "Segurança", desc: "Monitorar telemetria e integridade da infra" },
];

export default function AdminUsersManagementPage() {
  const [users, setUsers] = useState<AdminUserDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchTerm, setSearchTerm] = useState("");
  const [currentUserPermissions, setCurrentUserPermissions] = useState<string[]>([]);
  const [currentUserEmail, setCurrentUserEmail] = useState<string>("");

  // Edit User Modal
  const [editModalOpen, setEditModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<AdminUserDto | null>(null);
  const [editName, setEditName] = useState("");
  const [editStatus, setEditStatus] = useState("active");
  const [editNewPassword, setEditNewPassword] = useState("");
  const [editPermissions, setEditPermissions] = useState<string[]>([]);
  const [isSubmittingEdit, setIsSubmittingEdit] = useState(false);
  const [editError, setEditError] = useState("");
  const [editSuccess, setEditSuccess] = useState("");

  // Create User Modal
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [createName, setCreateName] = useState("");
  const [createEmail, setCreateEmail] = useState("");
  const [createPassword, setCreatePassword] = useState("");
  const [createRole, setCreateRole] = useState<"MASTER" | "SUPPORT" | "FINANCE">("SUPPORT");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [createError, setCreateError] = useState("");
  const [createSuccess, setCreateSuccess] = useState("");

  // Change Password Modal
  const [changePwdModalOpen, setChangePwdModalOpen] = useState(false);
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [pwdError, setPwdError] = useState("");
  const [pwdSuccess, setPwdSuccess] = useState("");
  const [isSavingPwd, setIsSavingPwd] = useState(false);

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    setPwdError("");
    setPwdSuccess("");

    if (newPassword.length < 6) {
      setPwdError("A nova senha deve ter pelo menos 6 caracteres.");
      return;
    }
    if (newPassword !== confirmPassword) {
      setPwdError("As senhas digitadas não coincidem.");
      return;
    }

    setIsSavingPwd(true);
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/users/change-password", {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({ newPassword })
      });

      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.message || "Erro ao alterar senha.");
      }

      setPwdSuccess("Senha atualizada com sucesso no banco de dados!");
      setNewPassword("");
      setConfirmPassword("");
      setTimeout(() => {
        setChangePwdModalOpen(false);
        setPwdSuccess("");
      }, 1500);
    } catch (err: any) {
      setPwdError(err.message || "Falha na comunicação com o servidor.");
    } finally {
      setIsSavingPwd(false);
    }
  };

  async function fetchUsers() {
    setLoading(true);
    setError("");
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/users", {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (!res.ok) {
        throw new Error("Erro ao carregar equipe administrativa.");
      }
      const data = await res.json();
      const list = Array.isArray(data) ? data : [];
      setUsers(list);

      // Auto-sincroniza o nome do usuário logado caso tenha sido alterado no banco
      try {
        const stored = localStorage.getItem("admin_user");
        if (stored) {
          const parsed = JSON.parse(stored);
          const currentInList = list.find((u: any) => u.id === parsed.id || u.email === parsed.email);
          if (currentInList && currentInList.name && currentInList.name !== parsed.name) {
            parsed.name = currentInList.name;
            localStorage.setItem("admin_user", JSON.stringify(parsed));
            window.dispatchEvent(new Event("admin_user_updated"));
          }
        }
      } catch (e) {
        // ignore
      }
    } catch (err: any) {
      setError(err.message || "Erro de conexão ao carregar equipe.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    fetchUsers();
    try {
      const userStr = localStorage.getItem("admin_user");
      if (userStr) {
        const u = JSON.parse(userStr);
        setCurrentUserEmail(u.email || "");
        setCurrentUserPermissions(Array.isArray(u.permissions) ? u.permissions : []);
      }
    } catch (e) {
      // ignore
    }
  }, []);

  const canManagePermissions = 
    currentUserEmail === "hbdevstudio@gmail.com" ||
    currentUserPermissions.includes("admin.users.manage_permissions") ||
    currentUserPermissions.includes("ADMIN_SUPER");

  const handleOpenEdit = (user: AdminUserDto) => {
    setEditingUser(user);
    setEditName(user.name);
    setEditStatus(user.status || "active");
    setEditNewPassword("");
    setEditPermissions([...user.permissions]);
    setEditError("");
    setEditSuccess("");
    setEditModalOpen(true);
  };

  const handleTogglePermission = (permKey: string) => {
    if (!canManagePermissions) return;
    setEditPermissions(prev => 
      prev.includes(permKey) 
        ? prev.filter(p => p !== permKey) 
        : [...prev, permKey]
    );
  };

  const handleSaveEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingUser) return;
    setIsSubmittingEdit(true);
    setEditError("");
    setEditSuccess("");

    try {
      const token = localStorage.getItem("admin_token");
      const payload: any = {
        name: editName,
        status: editStatus
      };

      if (canManagePermissions) {
        payload.permissions = editPermissions;
      }
      if (editNewPassword.trim().length > 0) {
        if (editNewPassword.trim().length < 6) {
          throw new Error("A nova senha deve ter no mínimo 6 caracteres.");
        }
        payload.newPassword = editNewPassword.trim();
      }

      const res = await fetch(`/api/admin-saas/users/${editingUser.id}`, {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify(payload)
      });

      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.message || "Falha ao atualizar dados do usuário.");
      }

      setEditSuccess("Usuário e permissões atualizados com sucesso!");
      
      // Se o usuário editado for o usuário logado, atualiza o localStorage imediatamente
      try {
        const stored = localStorage.getItem("admin_user");
        if (stored) {
          const parsed = JSON.parse(stored);
          if (parsed.id === editingUser.id || parsed.email === editingUser.email) {
            parsed.name = editName;
            localStorage.setItem("admin_user", JSON.stringify(parsed));
            window.dispatchEvent(new Event("admin_user_updated"));
          }
        }
      } catch (e) {
        // ignore
      }

      fetchUsers();
      setTimeout(() => {
        setEditModalOpen(false);
        setEditSuccess("");
      }, 1200);
    } catch (err: any) {
      setEditError(err.message || "Erro ao salvar alterações.");
    } finally {
      setIsSubmittingEdit(false);
    }
  };

  const handleCreateUser = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSubmitting(true);
    setCreateError("");
    setCreateSuccess("");

    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/users", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          name: createName,
          email: createEmail,
          password: createPassword,
          role: createRole
        })
      });

      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.message || "Falha ao criar usuário administrativo.");
      }

      setCreateSuccess("Usuário administrativo cadastrado com sucesso!");
      setCreateName("");
      setCreateEmail("");
      setCreatePassword("");
      fetchUsers();
      setTimeout(() => {
        setCreateModalOpen(false);
        setCreateSuccess("");
      }, 1500);
    } catch (err: any) {
      setCreateError(err.message || "Erro ao processar criação de usuário.");
    } finally {
      setIsSubmitting(false);
    }
  };

  const filteredUsers = users.filter((u) => 
    u.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
    u.email.toLowerCase().includes(searchTerm.toLowerCase())
  );

  return (
    <div className="space-y-6">
      {/* Top Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 border-b border-slate-800 pb-5">
        <div>
          <h1 className="text-2xl font-bold bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent flex items-center gap-2.5">
            <Shield className="h-6 w-6 text-cyan-400" />
            Equipe Administrativa & Perfis
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Gestão de credenciais, permissões soberanas e segurança da equipe interna da HBVision X.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={() => setChangePwdModalOpen(true)}
            className="flex items-center gap-2 px-4 py-2 bg-slate-900 hover:bg-slate-800 border border-slate-700/80 text-cyan-400 font-semibold text-sm rounded-xl transition-all cursor-pointer"
          >
            <Key size={16} />
            Alterar Minha Senha
          </button>

          <button
            onClick={() => setCreateModalOpen(true)}
            className="flex items-center gap-2 px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 font-semibold text-sm rounded-xl shadow-lg shadow-cyan-500/20 transition-all cursor-pointer"
          >
            <UserPlus size={16} />
            Novo Administrador
          </button>
        </div>
      </div>

      {/* Filter / Search Bar */}
      <div className="flex items-center gap-3 bg-slate-900/40 border border-slate-800/80 p-3 rounded-xl max-w-md">
        <Search className="text-slate-500" size={16} />
        <input
          type="text"
          value={searchTerm}
          onChange={(e) => setSearchTerm(e.target.value)}
          placeholder="Filtrar por nome ou e-mail..."
          className="bg-transparent text-sm text-slate-200 placeholder-slate-500 outline-none w-full"
        />
      </div>

      {/* Errors */}
      {error && (
        <div className="p-4 rounded-xl border border-red-500/20 bg-red-950/20 text-red-400 text-sm">
          {error}
        </div>
      )}

      {/* Table */}
      {loading ? (
        <div className="flex flex-col items-center justify-center min-h-[300px] gap-3">
          <div className="h-8 w-8 rounded-full border-4 border-cyan-500/20 border-t-cyan-500 animate-spin"></div>
          <p className="text-sm text-slate-400">Carregando membros da equipe...</p>
        </div>
      ) : (
        <div className="bg-slate-900/30 border border-slate-800/80 rounded-2xl overflow-hidden backdrop-blur-sm">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-900/70 border-b border-slate-800 text-xs uppercase font-semibold text-slate-400 tracking-wider">
                <tr>
                  <th className="py-3.5 px-4">Nome & Identidade</th>
                  <th className="py-3.5 px-4">E-mail Corporativo</th>
                  <th className="py-3.5 px-4">Status</th>
                  <th className="py-3.5 px-4">Segundo Fator (MFA)</th>
                  <th className="py-3.5 px-4">Último Acesso</th>
                  <th className="py-3.5 px-4">Permissões</th>
                  <th className="py-3.5 px-4 text-right">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/60">
                {filteredUsers.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-500 text-sm">
                      Nenhum administrador encontrado.
                    </td>
                  </tr>
                ) : (
                  filteredUsers.map((u) => {
                    const isMaster = u.permissions.includes("admin.users.manage_permissions") || u.permissions.includes("ADMIN_SUPER") || u.email === "hbdevstudio@gmail.com";
                    return (
                      <tr 
                        key={u.id} 
                        onClick={() => handleOpenEdit(u)}
                        className="hover:bg-slate-900/60 transition-colors cursor-pointer group"
                      >
                        <td className="py-3.5 px-4 font-medium text-slate-200">
                          <div className="flex items-center gap-2.5">
                            <div className="h-8 w-8 rounded-lg bg-cyan-950/50 border border-cyan-500/30 text-cyan-400 flex items-center justify-center font-bold text-xs group-hover:scale-105 transition-transform">
                              {u.name.charAt(0).toUpperCase()}
                            </div>
                            <div>
                              <p className="font-semibold text-slate-100 group-hover:text-cyan-400 transition-colors flex items-center gap-2">
                                {u.name}
                                <Edit2 size={12} className="opacity-0 group-hover:opacity-100 text-cyan-400 transition-opacity" />
                              </p>
                              <span className="text-[11px] text-slate-500">ID: {u.id.substring(0, 8)}...</span>
                            </div>
                          </div>
                        </td>
                        <td className="py-3.5 px-4 text-slate-300 font-mono text-xs">{u.email}</td>
                        <td className="py-3.5 px-4">
                          {u.status.toLowerCase() === "active" ? (
                            <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-emerald-950/50 text-emerald-400 border border-emerald-500/30">
                              <CheckCircle2 size={12} />
                              Ativo
                            </span>
                          ) : (
                            <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-red-950/50 text-red-400 border border-red-500/30">
                              <XCircle size={12} />
                              Bloqueado
                            </span>
                          )}
                        </td>
                        <td className="py-3.5 px-4">
                          {u.mfaEnabled ? (
                            <span className="inline-flex items-center gap-1 text-xs text-cyan-400 font-medium">
                              <ShieldCheck size={14} /> Ativo
                            </span>
                          ) : (
                            <span className="text-xs text-slate-500">Inativo</span>
                          )}
                        </td>
                        <td className="py-3.5 px-4 text-slate-400 text-xs">
                          {u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleString("pt-BR") : "Nunca acessou"}
                        </td>
                        <td className="py-3.5 px-4">
                          {isMaster ? (
                            <span className="px-2 py-0.5 rounded text-[11px] font-semibold bg-gradient-to-r from-amber-500/20 to-orange-500/20 text-amber-300 border border-amber-500/30">
                              Master Owner (Total)
                            </span>
                          ) : (
                            <div className="flex flex-wrap gap-1">
                              {u.permissions.slice(0, 2).map((perm, idx) => (
                                <span key={idx} className="px-1.5 py-0.5 rounded bg-slate-800 text-[10px] text-slate-300 font-mono">
                                  {perm}
                                </span>
                              ))}
                              {u.permissions.length > 2 && (
                                <span className="text-[10px] text-slate-500">+{u.permissions.length - 2}</span>
                              )}
                            </div>
                          )}
                        </td>
                        <td className="py-3.5 px-4 text-right">
                          <button
                            type="button"
                            onClick={(e) => {
                              e.stopPropagation();
                              handleOpenEdit(u);
                            }}
                            className="px-2.5 py-1 text-xs rounded-lg bg-slate-800/80 hover:bg-cyan-950 hover:text-cyan-400 hover:border-cyan-500/40 border border-slate-700/60 text-slate-300 transition-colors inline-flex items-center gap-1.5"
                          >
                            <Edit2 size={12} />
                            <span>Editar</span>
                          </button>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Modal: Novo Administrador */}
      {createModalOpen && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl p-6 w-full max-w-md shadow-2xl relative">
            <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2 mb-1">
              <UserPlus className="text-cyan-400" size={20} />
              Cadastrar Novo Administrador
            </h2>
            <p className="text-xs text-slate-400 mb-5">
              Crie credenciais corporativas com acesso restrito ou perfil de suporte.
            </p>

            {createError && (
              <div className="mb-4 p-3 rounded-lg border border-red-500/20 bg-red-950/20 text-red-400 text-xs text-center">
                {createError}
              </div>
            )}

            {createSuccess && (
              <div className="mb-4 p-3 rounded-lg border border-emerald-500/20 bg-emerald-950/20 text-emerald-400 text-xs text-center">
                {createSuccess}
              </div>
            )}

            <form onSubmit={handleCreateUser} className="space-y-4">
              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">Nome Completo</label>
                <input
                  type="text"
                  required
                  value={createName}
                  onChange={(e) => setCreateName(e.target.value)}
                  placeholder="Ex: João da Silva"
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                />
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">E-mail Corporativo</label>
                <input
                  type="email"
                  required
                  value={createEmail}
                  onChange={(e) => setCreateEmail(e.target.value)}
                  placeholder="suporte@hbvisionx.com.br"
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                />
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">Senha Inicial Provisória</label>
                <input
                  type="password"
                  required
                  value={createPassword}
                  onChange={(e) => setCreatePassword(e.target.value)}
                  placeholder="••••••••"
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                />
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">Perfil de Acesso</label>
                <select
                  value={createRole}
                  onChange={(e) => setCreateRole(e.target.value as any)}
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                >
                  <option value="SUPPORT">Suporte N1 (Visualização e Atendimento)</option>
                  <option value="FINANCE">Financeiro SaaS (Cobranças e Inadimplência)</option>
                  <option value="MASTER">Master Owner (Acesso Total)</option>
                </select>
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setCreateModalOpen(false)}
                  className="px-4 py-2 text-sm text-slate-400 hover:text-slate-200 transition-colors cursor-pointer"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={isSubmitting}
                  className="px-4 py-2 bg-cyan-500 hover:bg-cyan-400 text-slate-950 font-semibold text-sm rounded-xl shadow-lg shadow-cyan-500/20 transition-all cursor-pointer disabled:opacity-50"
                >
                  {isSubmitting ? "Cadastrando..." : "Confirmar Cadastro"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Alterar Minha Senha */}
      {changePwdModalOpen && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl p-6 w-full max-w-md shadow-2xl relative">
            <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2 mb-1">
              <Key className="text-cyan-400" size={20} />
              Definir Minha Senha Pessoal
            </h2>
            <p className="text-xs text-slate-400 mb-5">
              Atualize sua senha de acesso master com criptografia segura BCrypt.
            </p>

            {pwdError && (
              <div className="mb-4 p-3 rounded-lg border border-red-500/20 bg-red-950/20 text-red-400 text-xs text-center">
                {pwdError}
              </div>
            )}

            {pwdSuccess && (
              <div className="mb-4 p-3 rounded-lg border border-emerald-500/20 bg-emerald-950/20 text-emerald-400 text-xs text-center">
                {pwdSuccess}
              </div>
            )}

            <form onSubmit={handleChangePassword} className="space-y-4">
              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">Nova Senha Profissional</label>
                <input
                  type="password"
                  required
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  placeholder="Mínimo 6 caracteres"
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                />
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-400 block mb-1">Confirmar Nova Senha</label>
                <input
                  type="password"
                  required
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                  placeholder="Repita a nova senha"
                  className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 transition-colors"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setChangePwdModalOpen(false)}
                  className="px-4 py-2 text-sm text-slate-400 hover:text-slate-200 transition-colors cursor-pointer"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={isSavingPwd}
                  className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 font-semibold text-sm rounded-xl shadow-lg shadow-cyan-500/20 transition-all cursor-pointer disabled:opacity-50"
                >
                  {isSavingPwd ? "Salvando..." : "Salvar Nova Senha"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
      {/* Modal: Editar Informações e Permissões do Usuário */}
      {editModalOpen && editingUser && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl p-6 w-full max-w-2xl shadow-2xl relative max-h-[90vh] flex flex-col">
            <div className="flex items-center justify-between border-b border-slate-800 pb-3 mb-4">
              <div>
                <h2 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                  <Edit2 className="text-cyan-400" size={20} />
                  Editar Usuário Administrativo
                </h2>
                <p className="text-xs text-slate-400 mt-0.5">
                  ID: <span className="font-mono text-slate-300">{editingUser.id}</span> • {editingUser.email}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setEditModalOpen(false)}
                className="text-slate-500 hover:text-slate-300 transition-colors p-1"
              >
                <X size={20} />
              </button>
            </div>

            {editError && (
              <div className="mb-4 p-3 rounded-lg border border-red-500/20 bg-red-950/20 text-red-400 text-xs">
                {editError}
              </div>
            )}

            {editSuccess && (
              <div className="mb-4 p-3 rounded-lg border border-emerald-500/20 bg-emerald-950/20 text-emerald-400 text-xs">
                {editSuccess}
              </div>
            )}

            {!canManagePermissions && (
              <div className="mb-4 p-3 rounded-lg border border-amber-500/20 bg-amber-950/20 text-amber-400 text-xs flex items-center gap-2">
                <Lock size={14} className="shrink-0" />
                <span>Você possui permissão apenas de visualização. Somente usuários com a permissão soberana <strong>admin.users.manage_permissions</strong> ou Master Owner podem alterar dados e permissões.</span>
              </div>
            )}

            <form onSubmit={handleSaveEdit} className="space-y-4 overflow-y-auto pr-1 flex-1">
              {/* Informações Básicas */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="text-xs font-semibold text-slate-400 block mb-1">Nome Completo</label>
                  <input
                    type="text"
                    required
                    disabled={!canManagePermissions}
                    value={editName}
                    onChange={(e) => setEditName(e.target.value)}
                    className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 disabled:opacity-50 transition-colors"
                  />
                </div>

                <div>
                  <label className="text-xs font-semibold text-slate-400 block mb-1">E-mail Corporativo (Imutável)</label>
                  <input
                    type="email"
                    disabled
                    value={editingUser.email}
                    className="w-full px-3.5 py-2 bg-slate-950/60 border border-slate-800/60 rounded-lg text-sm text-slate-400 cursor-not-allowed font-mono"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="text-xs font-semibold text-slate-400 block mb-1">Status da Conta</label>
                  <select
                    disabled={!canManagePermissions}
                    value={editStatus}
                    onChange={(e) => setEditStatus(e.target.value)}
                    className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 disabled:opacity-50 transition-colors"
                  >
                    <option value="active">Ativo (Acesso Liberado)</option>
                    <option value="blocked">Bloqueado (Sem Acesso)</option>
                  </select>
                </div>

                <div>
                  <label className="text-xs font-semibold text-slate-400 block mb-1">Redefinir Senha (Opcional)</label>
                  <input
                    type="password"
                    disabled={!canManagePermissions}
                    value={editNewPassword}
                    onChange={(e) => setEditNewPassword(e.target.value)}
                    placeholder="Deixe em branco para manter a atual"
                    className="w-full px-3.5 py-2 bg-slate-950 border border-slate-800 rounded-lg text-sm text-slate-200 outline-none focus:border-cyan-500 disabled:opacity-50 transition-colors placeholder:text-slate-600"
                  />
                </div>
              </div>

              {/* Permissões de Acesso */}
              <div className="pt-2 border-t border-slate-800">
                <div className="flex items-center justify-between mb-3">
                  <div>
                    <label className="text-sm font-bold text-slate-200 flex items-center gap-1.5">
                      <ShieldCheck size={16} className="text-cyan-400" />
                      Permissões de Acesso do Administrador
                    </label>
                    <p className="text-[11px] text-slate-400 mt-0.5">
                      Defina exatamente os módulos e poderes concedidos a este membro.
                    </p>
                  </div>
                  {canManagePermissions && (
                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        onClick={() => setEditPermissions(AVAILABLE_PERMISSIONS.map(p => p.key))}
                        className="text-[11px] text-cyan-400 hover:text-cyan-300 font-semibold cursor-pointer underline"
                      >
                        Marcar Todas
                      </button>
                      <span className="text-slate-600 text-xs">•</span>
                      <button
                        type="button"
                        onClick={() => setEditPermissions([])}
                        className="text-[11px] text-slate-400 hover:text-slate-300 cursor-pointer underline"
                      >
                        Limpar
                      </button>
                    </div>
                  )}
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-2.5 max-h-60 overflow-y-auto p-1 border border-slate-800/80 rounded-xl bg-slate-950/40">
                  {AVAILABLE_PERMISSIONS.map((perm) => {
                    const isChecked = editPermissions.includes(perm.key);
                    return (
                      <div
                        key={perm.key}
                        onClick={() => handleTogglePermission(perm.key)}
                        className={`p-2.5 rounded-lg border text-left transition-all ${
                          !canManagePermissions ? "opacity-60 cursor-not-allowed" : "cursor-pointer"
                        } ${
                          isChecked
                            ? "bg-cyan-950/30 border-cyan-500/40 text-slate-100"
                            : "bg-slate-900/50 border-slate-800/70 text-slate-400 hover:border-slate-700"
                        }`}
                      >
                        <div className="flex items-start gap-2.5">
                          <div
                            className={`mt-0.5 h-4 w-4 rounded flex items-center justify-center border transition-colors ${
                              isChecked
                                ? "bg-cyan-500 border-cyan-400 text-slate-950"
                                : "border-slate-700 bg-slate-950"
                            }`}
                          >
                            {isChecked && <Check size={12} strokeWidth={3} />}
                          </div>
                          <div className="flex-1">
                            <div className="flex items-center gap-1.5">
                              <span className="text-xs font-semibold text-slate-200">{perm.label}</span>
                              <span className="text-[9px] uppercase px-1 py-0.2 rounded font-bold bg-slate-800 text-slate-400">
                                {perm.group}
                              </span>
                            </div>
                            <p className="text-[11px] text-slate-400 leading-tight mt-0.5">{perm.desc}</p>
                          </div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>

              <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-800">
                <button
                  type="button"
                  onClick={() => setEditModalOpen(false)}
                  className="px-4 py-2 text-sm text-slate-400 hover:text-slate-200 transition-colors cursor-pointer"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={!canManagePermissions || isSubmittingEdit}
                  className="px-4 py-2 bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-slate-950 font-semibold text-sm rounded-xl shadow-lg shadow-cyan-500/20 transition-all cursor-pointer disabled:opacity-50"
                >
                  {isSubmittingEdit ? "Salvando..." : "Salvar Alterações"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
