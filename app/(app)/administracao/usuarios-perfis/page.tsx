"use client";

import React, { useState, useEffect, useMemo } from "react";
import { useRouter } from "next/navigation";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";
import { PermissionGate } from "@/components/security/PermissionGate";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { toast } from "sonner";
import {
  Users,
  Shield,
  Key,
  Building,
  Sliders,
  CheckCircle2,
  XCircle,
  Clock,
  Search,
  RefreshCw,
  Eye,
  Crown,
  UserPlus,
  ArrowRight,
  Check,
  AlertTriangle,
  RotateCcw,
  Layers,
  Lock,
  Filter,
  History,
  Info,
  ChevronRight,
  ChevronDown
} from "lucide-react";
import {
  fetchUsers,
  createUser,
  AdminUser
} from "@/features/admin/rbac/api";
import {
  fetchAdminGroups,
  fetchUserSecuritySummary,
  setUserGroups,
  setUserPermissionOverride,
  setUserPermissionOverridesBatch,
  setUserBranches,
  fetchAdminUserEffectiveAccess,
  fetchAdminAuditEvents,
  AdminGroup,
  AdminEffectiveAccessReport,
  AdminAuditEvent
} from "@/features/admin/rbac/enterpriseApi";
import { CANONICAL_PERMISSIONS, DEFAULT_GROUPS_FALLBACK, getModuleLabel } from "@/features/admin/rbac/canonicalPermissions";

// 14 Módulos Canônicos para blocos visuais e filtros
const CANONICAL_MODULES = [
  { id: "Dashboard", label: "Dashboard & KPIs" },
  { id: "Customers", label: "Clientes & CRM" },
  { id: "Sales", label: "Vendas & PDV" },
  { id: "Cash", label: "Caixa & Sangria" },
  { id: "OS", label: "Ordens de Serviço" },
  { id: "Quotes", label: "Orçamentos" },
  { id: "Returns", label: "Devoluções & Trocas" },
  { id: "Stock", label: "Estoque & Inventário" },
  { id: "Purchases", label: "Compras & Fornecedores" },
  { id: "Finance", label: "Financeiro & DRE" },
  { id: "Fiscal", label: "Fiscal & NFC-e/NF-e" },
  { id: "Reports", label: "Relatórios Corporativos" },
  { id: "Products", label: "Catálogo & Produtos" },
  { id: "Pricing", label: "Precificação & Margens" },
  { id: "Admin", label: "Administração & Segurança" },
  { id: "MedicalNetwork", label: "Médicos & Laboratórios" }
];

export default function AdminUsersEnterpriseSecurityPage() {
  const router = useRouter();
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [groups, setGroups] = useState<AdminGroup[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [searchQuery, setSearchQuery] = useState<string>("");

  const [selectedUserId, setSelectedUserId] = useState<string | null>(null);
  const [userSummary, setUserSummary] = useState<any | null>(null);
  const [effectiveAccess, setEffectiveAccess] = useState<AdminEffectiveAccessReport | null>(null);
  const [auditEvents, setAuditEvents] = useState<AdminAuditEvent[]>([]);
  const [loadingDetail, setLoadingDetail] = useState<boolean>(false);
  const [loadingAudit, setLoadingAudit] = useState<boolean>(false);

  // Draft Local de Alterações Não Salvas (Draft State)
  const [draftOverrides, setDraftOverrides] = useState<Map<string, { mode: "allow" | "deny" | "inherited"; limit?: number | null; reason?: string }>>(new Map());
  const [draftGroupIds, setDraftGroupIds] = useState<string[]>([]);
  const [draftBranchIds, setDraftBranchIds] = useState<string[]>([]);
  const [selectedPermissionForDetail, setSelectedPermissionForDetail] = useState<any | null>(null);

  // Estados de confirmação e salvamento
  const [openSaveConfirm, setOpenSaveConfirm] = useState<boolean>(false);
  const [savingAll, setSavingAll] = useState<boolean>(false);

  // Filtros da Matriz de Permissões
  const [permSearch, setPermSearch] = useState<string>("");
  const [permFilterStatus, setPermFilterStatus] = useState<"ALL" | "ALLOW" | "DENY" | "OVERRIDE" | "CRITICAL">("ALL");
  const [collapsedModules, setCollapsedModules] = useState<Record<string, boolean>>({});

  // Wizard de Criação de Novo Colaborador (5 Etapas: Dados -> Filial Principal -> Grupo Base -> Filiais Adicionais -> Resumo)
  const [openCreateWizard, setOpenCreateWizard] = useState<boolean>(false);
  const [wizardStep, setWizardStep] = useState<number>(1);
  const [newUserName, setNewUserName] = useState<string>("");
  const [newUserEmail, setNewUserEmail] = useState<string>("");
  const [newUserPassword, setNewUserPassword] = useState<string>("Mudar@123");
  const [newUserJobTitle, setNewUserJobTitle] = useState<string>("Vendedor");
  const [newUserPrimaryBranch, setNewUserPrimaryBranch] = useState<string>("Loja 01 - Matriz");
  const [newUserSelectedGroupIds, setNewUserSelectedGroupIds] = useState<string[]>([]);
  const [newUserBranchIds, setNewUserBranchIds] = useState<string[]>([]);
  const [creatingUser, setCreatingUser] = useState<boolean>(false);

  async function loadInitialData() {
    setLoading(true);
    try {
      const [usersRes, groupsRes] = await Promise.all([
        fetchUsers({ pageSize: 100 }).catch(() => ({ items: [] })),
        fetchAdminGroups().catch(() => ({ data: [] }))
      ]);
      const loadedUsers = usersRes.items || [];
      const loadedGroups = (groupsRes.data && groupsRes.data.length > 0) ? groupsRes.data : DEFAULT_GROUPS_FALLBACK;
      setUsers(loadedUsers);
      setGroups(loadedGroups as any);

      if (loadedUsers.length > 0 && !selectedUserId) {
        setSelectedUserId(loadedUsers[0].id);
      }
    } catch (e: any) {
      toast.error("Falha ao carregar dados", { description: e.message });
    } finally {
      setLoading(false);
    }
  }

  async function loadUserSecurity(userId: string) {
    setLoadingDetail(true);
    try {
      const targetUser = users.find((u) => u.id === userId);
      const [summaryRes, effectiveRes] = await Promise.all([
        fetchUserSecuritySummary(userId).catch(() => null),
        fetchAdminUserEffectiveAccess(userId).catch(() => null)
      ]);

      if (summaryRes) {
        setUserSummary(summaryRes);
        const groupIds = summaryRes.profiles?.map((p: any) => p.id) || [];
        const branchIds = summaryRes.branchAccesses?.map((b: any) => b.branchId) || [];
        setDraftGroupIds(groupIds);
        setDraftBranchIds(branchIds);
        setDraftOverrides(new Map());
      } else if (targetUser) {
        // Fallback robusto caso endpoint de summary retorne vazio
        const fallbackSummary: any = {
          id: targetUser.id,
          name: targetUser.name || targetUser.email,
          email: targetUser.email,
          jobTitle: targetUser.jobTitle || "Vendedor / Consultor",
          isTenantDirector: Boolean(targetUser.isTenantDirector),
          primaryBranchName: "Loja 01 - Matriz",
          profiles: [],
          branchAccesses: [],
          overrides: []
        };
        setUserSummary(fallbackSummary);
        setDraftGroupIds(targetUser.profileIds || []);
        setDraftBranchIds([]);
        setDraftOverrides(new Map());
      }

      if (effectiveRes) {
        setEffectiveAccess(effectiveRes);
        if (effectiveRes.permissions && effectiveRes.permissions.length > 0) {
          setSelectedPermissionForDetail(effectiveRes.permissions[0]);
        }
      }
      if (!effectiveRes?.permissions || effectiveRes.permissions.length === 0) {
        // Fallback para primeira permissão canônica caso backend venha vazio
        const firstCanonical = CANONICAL_PERMISSIONS[0];
        setSelectedPermissionForDetail({
          permissionKey: firstCanonical.code,
          displayName: firstCanonical.displayName,
          module: firstCanonical.module,
          resource: firstCanonical.resource,
          riskLevel: firstCanonical.riskLevel,
          result: Boolean(targetUser?.isTenantDirector) ? "ALLOW" : "DENY",
          source: Boolean(targetUser?.isTenantDirector) ? "DIRECTOR_AUTHORITY" : "HERDADO_PADRAO",
          sourceDetails: Boolean(targetUser?.isTenantDirector) ? "Autoridade Total de Diretor" : "Herança Base de Grupo",
          grantedProfiles: [],
          hasUserOverride: false,
          scopeType: firstCanonical.supportsScope ? "BRANCH" : "GLOBAL"
        });
      }
    } catch (e: any) {
      toast.error("Falha ao carregar segurança do usuário", { description: e.message });
    } finally {
      setLoadingDetail(false);
    }
  }

  async function loadAuditHistory(userId: string) {
    setLoadingAudit(true);
    try {
      const res = await fetchAdminAuditEvents({ entityId: userId, pageSize: 50 });
      setAuditEvents((res as any)?.items || (res as any)?.data || []);
    } catch (e: any) {
      console.warn("Audit history load warning:", e);
    } finally {
      setLoadingAudit(false);
    }
  }

  useEffect(() => {
    loadInitialData();
  }, []);

  useEffect(() => {
    if (selectedUserId) {
      loadUserSecurity(selectedUserId);
      loadAuditHistory(selectedUserId);
    }
  }, [selectedUserId]);

  // Contagem de Alterações Não Salvas
  const hasUnsavedChanges = useMemo(() => {
    if (!userSummary) return false;
    const initialGroupIds = userSummary.profiles?.map((p: any) => p.id) || [];
    const initialBranchIds = userSummary.branchAccesses?.map((b: any) => b.branchId) || [];

    const groupsChanged =
      draftGroupIds.length !== initialGroupIds.length ||
      draftGroupIds.some((id) => !initialGroupIds.includes(id));

    const branchesChanged =
      draftBranchIds.length !== initialBranchIds.length ||
      draftBranchIds.some((id) => !initialBranchIds.includes(id));

    const overridesChanged = draftOverrides.size > 0;

    return groupsChanged || branchesChanged || overridesChanged;
  }, [userSummary, draftGroupIds, draftBranchIds, draftOverrides]);

  // Manipulação de Tri-State no Draft
  function setPermissionTriState(permissionKey: string, mode: "allow" | "deny" | "inherited", limit?: number | null) {
    setDraftOverrides((prev) => {
      const next = new Map(prev);
      if (mode === "inherited") {
        next.set(permissionKey, { mode: "inherited", limit: null, reason: "Restaurado para herança do grupo" });
      } else {
        next.set(permissionKey, { mode, limit: limit ?? null, reason: `Override ${mode.toUpperCase()} configurado manualmente` });
      }
      return next;
    });
  }

  // Gravação Atômica de Todas as Alterações
  async function handleCommitChanges() {
    if (!selectedUserId) return;
    setSavingAll(true);
    try {
      // 1. Salvar Grupos
      await setUserGroups(selectedUserId, draftGroupIds);

      // 2. Salvar Filiais
      await setUserBranches(selectedUserId, draftBranchIds);

      // 3. Salvar Overrides
      if (draftOverrides.size > 0) {
        const overridesList = Array.from(draftOverrides.entries()).map(([code, ov]) => ({
          permissionCode: code,
          accessMode: ov.mode,
          limitValue: ov.limit,
          reason: ov.reason
        }));
        try {
          await setUserPermissionOverridesBatch(selectedUserId, overridesList);
        } catch {
          for (const item of overridesList) {
            await setUserPermissionOverride(selectedUserId, item);
          }
        }
      }

      toast.success("Alterações salvas com sucesso!", {
        description: "Effective Access recalculado e cache de autorização atualizado."
      });

      setOpenSaveConfirm(false);
      await loadUserSecurity(selectedUserId);
      await loadAuditHistory(selectedUserId);
    } catch (e: any) {
      if (e.code === "SECURITY_CONFIGURATION_CONFLICT" || e.status === 409) {
        toast.error("Conflito de Concorrência (409)", {
          description: "Este colaborador foi modificado por outro administrador. Recarregue os dados."
        });
      } else if (e.code === "PERMISSION_DEPENDENCY_MISSING" || e.status === 422) {
        toast.error("Dependência de Permissão Ausente", {
          description: e.message || "A capacidade selecionada exige outra permissão como pré-requisito."
        });
      } else {
        toast.error("Falha ao salvar alterações", { description: e.message });
      }
    } finally {
      setSavingAll(false);
    }
  }

  // Wizard: Submissão do Novo Colaborador
  async function handleWizardSubmit() {
    if (!newUserName.trim() || !newUserEmail.trim()) {
      toast.error("Preencha nome e e-mail");
      return;
    }
    setCreatingUser(true);
    try {
      const parts = newUserName.trim().split(" ");
      const firstName = parts[0] || "Novo";
      const lastName = parts.slice(1).join(" ") || "Colaborador";

      const res = await createUser({
        email: newUserEmail.trim(),
        firstName,
        lastName,
        password: newUserPassword,
        profileIds: newUserSelectedGroupIds
      });

      const newId = (res as any)?.data?.id ?? (res as any)?.id;
      if (newId && newUserBranchIds.length > 0) {
        await setUserBranches(newId, newUserBranchIds);
      }

      toast.success("Novo colaborador cadastrado!", {
        description: `${newUserName} já herdou as capacidades do grupo ${groups.find((g) => newUserSelectedGroupIds.includes(g.id))?.name || "selecionado"}.`
      });

      setOpenCreateWizard(false);
      setWizardStep(1);
      setNewUserName("");
      setNewUserEmail("");
      setNewUserSelectedGroupIds([]);
      setNewUserBranchIds([]);

      await loadInitialData();
      if (newId) setSelectedUserId(newId);
    } catch (e: any) {
      toast.error("Falha ao cadastrar colaborador", { description: e.message });
    } finally {
      setCreatingUser(false);
    }
  }

  // Constrói a lista canônica completa mesclada com os dados do usuário (100% de cobertura)
  const allResolvedPermissions = useMemo<any[]>(() => {
    const backendPermMap = new Map<string, any>();
    if (effectiveAccess?.permissions) {
      for (const p of effectiveAccess.permissions) {
        backendPermMap.set(p.permissionKey, p);
      }
    }

    const isDirector = Boolean(userSummary?.isTenantDirector);

    return CANONICAL_PERMISSIONS.map((cp) => {
      const existing = backendPermMap.get(cp.code);
      if (existing) {
        return {
          ...existing,
          module: getModuleLabel(existing.module || cp.module)
        };
      }

      const defaultResult: "ALLOW" | "DENY" = isDirector ? "ALLOW" : "DENY";

      return {
        permissionKey: cp.code,
        displayName: cp.displayName,
        module: getModuleLabel(cp.module),
        resource: cp.resource,
        riskLevel: cp.riskLevel,
        result: defaultResult,
        source: isDirector ? "DIRECTOR_AUTHORITY" : "HERDADO_PADRAO",
        sourceDetails: isDirector ? "Autoridade Total de Diretor" : "Herança Base de Grupo",
        grantedProfiles: isDirector ? ["Diretoria Executiva"] : [],
        hasUserOverride: false,
        overrideAccessMode: null,
        policyKey: cp.policyKey,
        resolvedPolicyLimit: null,
        scopeType: cp.supportsScope ? "BRANCH" : "GLOBAL"
      };
    });
  }, [effectiveAccess?.permissions, userSummary?.isTenantDirector]);

  // Permissões agrupadas por Módulo Canônico
  const permissionsByModule = useMemo(() => {
    const map: Record<string, any[]> = {};

    for (const p of allResolvedPermissions) {
      const mod = getModuleLabel(p.module || "Geral");
      if (!map[mod]) map[mod] = [];

      // Aplicar filtros de pesquisa e status
      if (permSearch.trim()) {
        const q = permSearch.toLowerCase();
        const matchName = p.displayName.toLowerCase().includes(q);
        const matchKey = p.permissionKey.toLowerCase().includes(q);
        const matchMod = p.module?.toLowerCase().includes(q);
        if (!matchName && !matchKey && !matchMod) continue;
      }

      const overrideDraft = draftOverrides.get(p.permissionKey);
      const effectiveResult = overrideDraft
        ? overrideDraft.mode === "allow"
          ? "ALLOW"
          : overrideDraft.mode === "deny"
          ? "DENY"
          : p.result
        : p.result;

      if (permFilterStatus === "ALLOW" && effectiveResult !== "ALLOW") continue;
      if (permFilterStatus === "DENY" && effectiveResult !== "DENY") continue;
      if (permFilterStatus === "OVERRIDE" && !p.hasUserOverride && !overrideDraft) continue;
      if (permFilterStatus === "CRITICAL" && p.riskLevel !== "CRITICAL") continue;

      map[mod].push({
        ...p,
        draftMode: overrideDraft?.mode,
        effectiveResult
      });
    }

    return map;
  }, [allResolvedPermissions, draftOverrides, permSearch, permFilterStatus]);

  // Usuários Filtrados na Lista Esquerda
  const filteredUsers = useMemo(() => {
    if (!searchQuery.trim()) return users;
    const q = searchQuery.toLowerCase();
    return users.filter(
      (u) =>
        u.name?.toLowerCase().includes(q) ||
        u.email.toLowerCase().includes(q) ||
        u.id.toLowerCase().includes(q)
    );
  }, [users, searchQuery]);

  return (
    <RouteGuard permission="admin.users.view">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Usuários & Permissões Efetivas"
            subtitle="Atribuição de grupos, overrides individuais (Tri-State), filiais autorizadas e diagnóstico de autoridade."
            breadcrumbs={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Administração" },
              { label: "Usuários & Governança" }
            ]}
          />
        }
      >
        <div className="space-y-6">
          {/* Barra Superior com Alerta de Alterações Não Salvas */}
          <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-border/60 bg-card/60 p-4 backdrop-blur-md">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/10 text-primary">
                <Users className="h-5 w-5" />
              </div>
              <div>
                <h3 className="text-base font-semibold text-foreground flex items-center gap-2">
                  Governança de Colaboradores
                  {hasUnsavedChanges ? (
                    <Badge variant="outline" className="bg-amber-500/10 text-amber-600 border-amber-500/30 text-[10px] animate-pulse">
                      Alterações não salvas
                    </Badge>
                  ) : null}
                </h3>
                <p className="text-xs text-muted-foreground">
                  Diagnóstico completo de Effective Access, alçadas e delegação
                </p>
              </div>
            </div>

            <div className="flex items-center gap-2">
              {hasUnsavedChanges ? (
                <Button
                  className="rounded-full bg-emerald-600 hover:bg-emerald-700 text-white shadow-md gap-1.5"
                  onClick={() => setOpenSaveConfirm(true)}
                  disabled={savingAll}
                >
                  <Check className="h-4 w-4" /> Salvar Modificações
                </Button>
              ) : null}

              <PermissionGate permission="admin.users.manage">
                <Button
                  className="rounded-full shadow-md bg-primary text-primary-foreground"
                  onClick={() => router.push("/administracao/usuarios-perfis/novo")}
                >
                  <UserPlus className="mr-2 h-4 w-4" /> Novo Colaborador
                </Button>
              </PermissionGate>

              <Button variant="outline" className="rounded-full" onClick={loadInitialData} disabled={loading}>
                <RefreshCw className={`mr-2 h-4 w-4 ${loading ? "animate-spin" : ""}`} />
                Atualizar
              </Button>
            </div>
          </div>

          {/* Grid Principal: Lista de Usuários + Painel de Segurança */}
          <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
            {/* Lista Esquerda de Colaboradores */}
            <div className="space-y-3 lg:col-span-4 xl:col-span-3">
              <div className="rounded-2xl border border-border/60 bg-card overflow-hidden shadow-xs">
                <div className="p-3 border-b border-border/60 bg-muted/20">
                  <div className="relative">
                    <Search className="absolute left-3 top-2.5 h-4 w-4 text-muted-foreground" />
                    <Input
                      placeholder="Buscar por nome ou e-mail..."
                      value={searchQuery}
                      onChange={(e) => setSearchQuery(e.target.value)}
                      className="pl-9 h-9 rounded-xl text-xs bg-card border-border/60"
                    />
                  </div>
                </div>

                <div className="divide-y divide-border/40 max-h-[750px] overflow-y-auto">
                  {loading ? (
                    <div className="p-4 space-y-3">
                      {[1, 2, 3, 4].map((i) => (
                        <Skeleton key={i} className="h-16 w-full rounded-xl" />
                      ))}
                    </div>
                  ) : filteredUsers.length === 0 ? (
                    <div className="p-6 text-center text-sm text-muted-foreground">Nenhum colaborador encontrado.</div>
                  ) : (
                    filteredUsers.map((u) => {
                      const active = u.id === selectedUserId;
                      const initials = (u.name || u.email || "U")
                        .split(" ")
                        .map((n) => n[0])
                        .slice(0, 2)
                        .join("")
                        .toUpperCase();

                      return (
                        <div
                          key={u.id}
                          onClick={() => setSelectedUserId(u.id)}
                          className={`flex cursor-pointer items-center gap-3 p-3.5 transition-all select-none ${
                            active
                              ? "bg-primary/10 border-l-4 border-primary pl-2.5 font-medium"
                              : "hover:bg-muted/30 text-muted-foreground"
                          }`}
                        >
                          <div
                            className={`h-9 w-9 rounded-full flex items-center justify-center font-bold text-xs shrink-0 ${
                              active
                                ? "bg-primary text-primary-foreground shadow-xs"
                                : "bg-muted text-foreground"
                            }`}
                          >
                            {initials}
                          </div>

                          <div className="min-w-0 flex-1">
                            <div className="flex items-center gap-1.5">
                              <span className="font-semibold text-foreground text-xs truncate">
                                {u.name || u.email}
                              </span>
                              {u.isTenantDirector ? (
                                <Badge className="bg-amber-500/10 text-amber-600 dark:text-amber-400 text-[9px] px-1 py-0 h-3.5 shrink-0">
                                  <Crown className="mr-0.5 h-2.5 w-2.5" /> DIRETOR
                                </Badge>
                              ) : null}
                            </div>
                            <p className="text-[11px] text-muted-foreground truncate">{u.email}</p>
                            <div className="flex items-center gap-2 mt-1 text-[10px] text-muted-foreground">
                              <span className="inline-block h-1.5 w-1.5 rounded-full bg-emerald-500" />
                              <span>{u.status || "active"}</span>
                              <span>·</span>
                              <span>Rev: {u.authRevision || 1}</span>
                            </div>
                          </div>
                        </div>
                      );
                    })
                  )}
                </div>
              </div>
            </div>

            {/* Painel Direito: 8 Áreas de Governança do Colaborador */}
            <div className="lg:col-span-8 xl:col-span-9">
              {loadingDetail || !userSummary ? (
                <div className="rounded-2xl border border-border/60 bg-card p-6 space-y-4">
                  <Skeleton className="h-8 w-64 rounded-lg" />
                  <Skeleton className="h-20 w-full rounded-xl" />
                  <Skeleton className="h-96 w-full rounded-xl" />
                </div>
              ) : (
                <div className="rounded-2xl border border-border/60 bg-card overflow-hidden shadow-sm">
                  {/* Cabeçalho do Colaborador */}
                  <div className="border-b border-border/60 p-5 bg-gradient-to-r from-card via-muted/20 to-card flex flex-wrap items-center justify-between gap-4">
                    <div>
                      <div className="flex items-center gap-2 flex-wrap">
                        <h2 className="text-lg font-bold text-foreground">{userSummary.name || userSummary.email}</h2>
                        {userSummary.isTenantDirector ? (
                          <Badge className="bg-amber-500/15 text-amber-800 dark:text-amber-300 border border-amber-500/30 text-xs font-semibold px-2.5 py-0.5">
                            🛡 Diretor do Tenant · Autoridade Integral
                          </Badge>
                        ) : null}
                        <Badge variant="outline" className="text-xs font-normal">
                          {userSummary.jobTitle || "Vendedor"} (Informativo)
                        </Badge>
                      </div>
                      <p className="text-xs text-muted-foreground mt-1">
                        {userSummary.email} · Filial Principal: <span className="font-semibold text-foreground">{userSummary.primaryBranchName || "Loja 01 - Matriz"}</span>
                      </p>
                      {userSummary.isTenantDirector ? (
                        <div className="mt-2 rounded-xl border border-amber-500/30 bg-amber-500/10 p-3 text-xs text-amber-900 dark:text-amber-200">
                          <span className="font-bold">Autoridade Institucional do Tenant:</span> Este usuário é Diretor do Tenant e possui acesso efetivo a todas as capacidades ativas da empresa. Essas permissões são aplicadas em runtime e não dependem de marcação de checkboxes no Grupo.
                        </div>
                      ) : null}
                      <div className="flex items-center gap-2 mt-2 text-[11px] text-muted-foreground flex-wrap">
                        <span className="font-medium text-emerald-600 dark:text-emerald-400">
                          {effectiveAccess?.permissions?.filter((p) => p.result === "ALLOW" && !p.hasUserOverride).length || 0} herdadas
                        </span>
                        <span>·</span>
                        <span className="font-medium text-primary">
                          {userSummary.overrides?.filter((o: any) => o.accessMode === "allow").length || 0} ALLOW individuais
                        </span>
                        <span>·</span>
                        <span className="font-medium text-destructive">
                          {userSummary.overrides?.filter((o: any) => o.accessMode === "deny").length || 0} DENY individuais
                        </span>
                        <span>·</span>
                        <span className="font-medium">
                          Alçada Desconto: {(() => {
                            const val = effectiveAccess?.policies?.find((p) => p.policyKey === "sales.discount.max_percent")?.resolvedLimit;
                            if (val == null || !isFinite(val) || val > 100) return "100% (Ilimitado / Diretor)";
                            return `${val}%`;
                          })()}
                        </span>
                      </div>
                    </div>
                  </div>

                  {/* As 8 Áreas de Configuração Especializada */}
                  <Tabs defaultValue="permissions_blocks" className="w-full">
                    <div className="border-b border-border/60 px-5 pt-2">
                      <TabsList className="bg-transparent border-b-0 flex flex-wrap gap-1">
                        <TabsTrigger value="permissions_blocks" className="gap-2">
                          <Layers className="h-4 w-4" /> Permissões (Matriz)
                        </TabsTrigger>
                        <TabsTrigger value="groups" className="gap-2">
                          <Shield className="h-4 w-4" /> Grupos ({draftGroupIds.length})
                        </TabsTrigger>
                        <TabsTrigger value="branches" className="gap-2">
                          <Building className="h-4 w-4" /> Filiais ({draftBranchIds.length})
                        </TabsTrigger>
                        <TabsTrigger value="limits" className="gap-2">
                          <Sliders className="h-4 w-4" /> Limites & Alçadas
                        </TabsTrigger>
                        <TabsTrigger value="effective_table" className="gap-2">
                          <Eye className="h-4 w-4" /> Permissões Efetivas
                        </TabsTrigger>
                        <TabsTrigger value="simulator" className="gap-2">
                          <Users className="h-4 w-4 text-primary" /> Simulador
                        </TabsTrigger>
                        <TabsTrigger value="history" className="gap-2">
                          <History className="h-4 w-4" /> Histórico
                        </TabsTrigger>
                      </TabsList>
                    </div>

                    {/* ABA 1: Matriz Visual por Blocos com Tri-State e Formato Senior Grid */}
                    <TabsContent value="permissions_blocks" className="p-5 space-y-4 m-0">
                      {/* Barra de Ferramentas Superior: Linha 1 (Busca e Filtros de Status) + Linha 2 (Ações Rápidas & Sincronização) */}
                      <div className="space-y-3 rounded-2xl border border-border/60 bg-muted/20 p-4">
                        {/* Linha 1: Busca e Filtros de Status */}
                        <div className="flex flex-col lg:flex-row items-stretch lg:items-center justify-between gap-3">
                          <div className="relative flex-1">
                            <Search className="absolute left-3 top-2.5 h-4 w-4 text-muted-foreground" />
                            <Input
                              placeholder="Buscar capacidade ou rotina por nome..."
                              value={permSearch}
                              onChange={(e) => setPermSearch(e.target.value)}
                              className="pl-9 h-9 rounded-xl text-xs bg-background border-border/60"
                            />
                          </div>

                          <div className="flex items-center gap-1.5 flex-wrap shrink-0">
                            <Button
                              variant={permFilterStatus === "ALL" ? "default" : "outline"}
                              size="sm"
                              className="h-8 rounded-full text-xs"
                              onClick={() => setPermFilterStatus("ALL")}
                            >
                              Todas (153)
                            </Button>
                            <Button
                              variant={permFilterStatus === "ALLOW" ? "default" : "outline"}
                              size="sm"
                              className="h-8 rounded-full text-xs"
                              onClick={() => setPermFilterStatus("ALLOW")}
                            >
                              Permitidas
                            </Button>
                            <Button
                              variant={permFilterStatus === "DENY" ? "default" : "outline"}
                              size="sm"
                              className="h-8 rounded-full text-xs"
                              onClick={() => setPermFilterStatus("DENY")}
                            >
                              Bloqueadas
                            </Button>
                            <Button
                              variant={permFilterStatus === "OVERRIDE" ? "default" : "outline"}
                              size="sm"
                              className="h-8 rounded-full text-xs"
                              onClick={() => setPermFilterStatus("OVERRIDE")}
                            >
                              Exceções
                            </Button>
                            <Button
                              variant={permFilterStatus === "CRITICAL" ? "destructive" : "outline"}
                              size="sm"
                              className="h-8 rounded-full text-xs"
                              onClick={() => setPermFilterStatus("CRITICAL")}
                            >
                              Críticas
                            </Button>
                          </div>
                        </div>

                        {/* Linha 2: Ações em Lote e Status de Sincronização */}
                        <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-border/40">
                          <div className="flex items-center gap-2 flex-wrap">
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                allResolvedPermissions.forEach((p) => {
                                  setPermissionTriState(p.permissionKey, "allow");
                                });
                              }}
                              className="h-8 rounded-xl text-xs font-medium bg-background hover:bg-muted/40"
                            >
                              <CheckCircle2 className="h-3.5 w-3.5 mr-1.5 text-emerald-600" />
                              Marcar Todas
                            </Button>
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                allResolvedPermissions.forEach((p) => {
                                  setPermissionTriState(p.permissionKey, "deny");
                                });
                              }}
                              className="h-8 rounded-xl text-xs font-medium bg-background hover:bg-muted/40"
                            >
                              <XCircle className="h-3.5 w-3.5 mr-1.5 text-destructive" />
                              Desmarcar Todas
                            </Button>
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                allResolvedPermissions.forEach((p) => {
                                  setPermissionTriState(p.permissionKey, "inherited");
                                });
                              }}
                              className="h-8 rounded-xl text-xs font-medium bg-background hover:bg-muted/40"
                            >
                              <RotateCcw className="h-3.5 w-3.5 mr-1.5 text-muted-foreground" />
                              Restaurar Padrão
                            </Button>
                          </div>

                          <div className="flex items-center gap-2">
                            {hasUnsavedChanges ? (
                              <Button
                                size="sm"
                                onClick={() => setOpenSaveConfirm(true)}
                                disabled={savingAll}
                                className="h-8 rounded-xl text-xs font-semibold bg-emerald-600 hover:bg-emerald-700 text-white shadow-sm shadow-emerald-600/20"
                              >
                                <Check className="h-3.5 w-3.5 mr-1.5" />
                                Salvar Permissões
                              </Button>
                            ) : (
                              <div className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl border border-border/60 bg-background/80 text-muted-foreground text-xs font-medium">
                                <Check className="h-3.5 w-3.5 text-emerald-600" />
                                Permissões Sincronizadas
                              </div>
                            )}
                          </div>
                        </div>
                      </div>

                      {/* Status Resumo em Barra */}
                      <div className="flex items-center justify-between text-xs text-muted-foreground px-1">
                        <div>
                          Exibindo <strong className="text-foreground">{Object.values(permissionsByModule).reduce((acc, curr) => acc + curr.length, 0)}</strong> de 153 rotinas
                        </div>
                        {draftOverrides.size > 0 && (
                          <Badge className="bg-amber-500/10 text-amber-700 dark:text-amber-400 border-amber-500/30 text-[11px] px-2 py-0.5">
                            {draftOverrides.size} alteração(ões) pendente(s)
                          </Badge>
                        )}
                      </div>

                      {/* Grid Fluido de Módulos (2 a 3 colunas, sem espremer o layout) */}
                      {Object.keys(permissionsByModule).length === 0 ? (
                        <div className="p-12 text-center text-sm text-muted-foreground rounded-2xl border border-border/60 bg-muted/10">
                          Nenhuma capacidade encontrada para os filtros aplicados.
                        </div>
                      ) : (
                        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4 items-start">
                          {Object.entries(permissionsByModule).map(([modName, perms]) => {
                            const allCheckedInModule = perms.every((p) => p.effectiveResult === "ALLOW");
                            const someCheckedInModule = perms.some((p) => p.effectiveResult === "ALLOW");
                            const allowedCount = perms.filter((p) => p.effectiveResult === "ALLOW").length;

                            return (
                              <div
                                key={modName}
                                className="rounded-2xl border border-border/70 bg-card overflow-hidden shadow-xs hover:shadow-sm transition-shadow flex flex-col"
                              >
                                {/* Cabeçalho do Módulo com Checkbox Global */}
                                <div
                                  className="p-3.5 bg-muted/30 border-b border-border/60 flex items-center justify-between cursor-pointer hover:bg-muted/50 transition-colors select-none"
                                  onClick={() => {
                                    const targetState = !allCheckedInModule;
                                    perms.forEach((p) => {
                                      setPermissionTriState(p.permissionKey, targetState ? "allow" : "deny");
                                    });
                                  }}
                                >
                                  <div className="flex items-center gap-2">
                                    <span className="font-bold text-xs text-foreground uppercase tracking-wider">
                                      {modName}
                                    </span>
                                    <span className="text-[11px] text-muted-foreground font-medium">
                                      ({allowedCount}/{perms.length})
                                    </span>
                                  </div>

                                  <div
                                    className={`h-5 w-5 rounded flex items-center justify-center border transition-all ${
                                      allCheckedInModule
                                        ? "bg-blue-600 border-blue-600 text-white shadow-xs"
                                        : someCheckedInModule
                                        ? "bg-blue-100 border-blue-400 text-blue-700"
                                        : "bg-background border-input hover:border-zinc-400"
                                    }`}
                                  >
                                    {allCheckedInModule ? (
                                      <Check className="h-3.5 w-3.5 stroke-[3]" />
                                    ) : someCheckedInModule ? (
                                      <div className="h-2 w-2 bg-blue-600 rounded-sm" />
                                    ) : null}
                                  </div>
                                </div>

                                {/* Lista de Rotinas com Linhas Alternadas e Checkboxes */}
                                <div className="divide-y divide-border/40">
                                  {perms.map((p, idx) => {
                                    const isAllowed = p.effectiveResult === "ALLOW";
                                    const hasDraft = Boolean(p.draftMode);
                                    const isOverridden = p.hasUserOverride && !hasDraft;

                                    return (
                                      <div
                                        key={p.permissionKey}
                                        onClick={() => {
                                          setPermissionTriState(p.permissionKey, isAllowed ? "deny" : "allow");
                                        }}
                                        className={`px-3.5 py-2.5 transition-colors flex items-center justify-between gap-2.5 cursor-pointer select-none ${
                                          hasDraft
                                            ? isAllowed
                                              ? "bg-emerald-500/10 hover:bg-emerald-500/15"
                                              : "bg-destructive/10 hover:bg-destructive/15"
                                            : isOverridden
                                            ? p.overrideAccessMode === "allow"
                                              ? "bg-emerald-500/5 hover:bg-emerald-500/10"
                                              : "bg-destructive/5 hover:bg-destructive/10"
                                            : idx % 2 === 0
                                            ? "bg-card hover:bg-muted/30"
                                            : "bg-muted/15 hover:bg-muted/40"
                                        }`}
                                      >
                                        <div className="min-w-0 flex-1 pr-1">
                                          <div className="flex items-center gap-1.5 flex-wrap">
                                            <span className="text-xs font-normal text-foreground leading-snug">
                                              {p.displayName}
                                            </span>
                                            {p.riskLevel === "CRITICAL" ? (
                                              <Badge variant="destructive" className="text-[9px] px-1 py-0 h-3.5 font-bold">
                                                CRÍTICO
                                              </Badge>
                                            ) : p.riskLevel === "HIGH" ? (
                                              <Badge className="bg-amber-500/10 text-amber-600 dark:text-amber-400 text-[9px] px-1 py-0 h-3.5">
                                                ALTO
                                              </Badge>
                                            ) : null}
                                            {hasDraft ? (
                                              <Badge
                                                variant="outline"
                                                className={`text-[9.5px] px-1.5 py-0 h-4 font-semibold ${
                                                  p.draftMode === "allow"
                                                    ? "border-emerald-500/40 text-emerald-700 dark:text-emerald-300 bg-emerald-500/10"
                                                    : p.draftMode === "deny"
                                                    ? "border-destructive/40 text-destructive bg-destructive/10"
                                                    : "border-muted text-muted-foreground"
                                                }`}
                                              >
                                                {p.draftMode === "allow" ? "Pendente: Permitir" : p.draftMode === "deny" ? "Pendente: Bloquear" : "Pendente: Herdar"}
                                              </Badge>
                                            ) : isOverridden ? (
                                              <Badge
                                                variant="outline"
                                                className={`text-[9.5px] px-1.5 py-0 h-4 font-semibold ${
                                                  p.overrideAccessMode === "allow"
                                                    ? "border-emerald-500/40 text-emerald-700 dark:text-emerald-300 bg-emerald-500/10"
                                                    : "border-destructive/40 text-destructive bg-destructive/10"
                                                }`}
                                              >
                                                {p.overrideAccessMode === "allow" ? "Override: Permitido" : "Override: Bloqueado"}
                                              </Badge>
                                            ) : null}
                                          </div>
                                        </div>

                                        {/* Checkbox Individual */}
                                        <div
                                          className={`h-4.5 w-4.5 rounded flex items-center justify-center border transition-all shrink-0 ${
                                            isAllowed
                                              ? "bg-blue-600 border-blue-600 text-white shadow-xs"
                                              : "bg-background border-input hover:border-zinc-400"
                                          }`}
                                        >
                                          {isAllowed ? <Check className="h-3 w-3 stroke-[3]" /> : null}
                                        </div>
                                      </div>
                                    );
                                  })}
                                </div>
                              </div>
                            );
                          })}
                        </div>
                      )}
                    </TabsContent>

                    {/* ABA 2: Vínculo de Múltiplos Grupos */}
                    <TabsContent value="groups" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-border/60 p-4 bg-muted/10">
                        <h4 className="text-sm font-semibold text-foreground">Grupos de Acesso (Associação Múltipla)</h4>
                        <p className="text-xs text-muted-foreground mt-1">
                          O colaborador herda a <strong>união das permissões concedidas</strong> pelos grupos selecionados. Bloqueios individuais (DENY) continuam prevalecendo.
                        </p>
                      </div>

                      <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                        {groups.map((g) => {
                          const isAssigned = draftGroupIds.includes(g.id);
                          return (
                            <div
                              key={g.id}
                              onClick={() => {
                                setDraftGroupIds((prev) =>
                                  prev.includes(g.id) ? prev.filter((id) => id !== g.id) : [...prev, g.id]
                                );
                              }}
                              className={`flex cursor-pointer items-center justify-between p-3.5 rounded-xl border transition-colors ${
                                isAssigned ? "border-primary bg-primary/5 shadow-sm" : "border-border/60 hover:bg-muted/20"
                              }`}
                            >
                              <div>
                                <div className="font-semibold text-sm text-foreground flex items-center gap-2">
                                  {g.name}
                                  {g.isSystem ? (
                                    <Badge variant="outline" className="text-[10px] py-0 h-4">
                                      Sistema
                                    </Badge>
                                  ) : null}
                                </div>
                                <div className="text-xs text-muted-foreground">{g.description || "Sem descrição"}</div>
                              </div>
                              <Button variant={isAssigned ? "default" : "outline"} size="sm" className="rounded-full text-xs h-7">
                                {isAssigned ? "Vinculado" : "Adicionar"}
                              </Button>
                            </div>
                          );
                        })}
                      </div>
                    </TabsContent>

                    {/* ABA 3: Filiais Autorizadas (UserBranchAccess) */}
                    <TabsContent value="branches" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-border/60 p-4 bg-muted/10">
                        <h4 className="text-sm font-semibold text-foreground">Filiais Autorizadas (UserBranchAccess)</h4>
                        <p className="text-xs text-muted-foreground mt-1">
                          Filiais autorizadas definem onde este usuário pode operar. Alterar a filial ativa no cabeçalho do ERP <strong>não concede novos acessos</strong>.
                        </p>
                      </div>

                      <div className="rounded-xl border border-border/60 overflow-hidden divide-y divide-border/40">
                        {effectiveAccess?.branches && effectiveAccess.branches.length > 0 ? (
                          effectiveAccess.branches.map((b) => {
                            const isSelected = draftBranchIds.includes(b.id);
                            return (
                              <div key={b.id} className="flex items-center justify-between p-3.5">
                                <div>
                                  <div className="font-semibold text-sm text-foreground">{b.name}</div>
                                  <div className="font-mono text-xs text-muted-foreground">{b.code || b.id}</div>
                                </div>
                                <Button
                                  variant={isSelected ? "default" : "outline"}
                                  size="sm"
                                  className="rounded-full text-xs h-8"
                                  onClick={() => {
                                    setDraftBranchIds((prev) =>
                                      prev.includes(b.id) ? prev.filter((id) => id !== b.id) : [...prev, b.id]
                                    );
                                  }}
                                >
                                  {isSelected ? "Acesso Autorizado" : "Bloqueado"}
                                </Button>
                              </div>
                            );
                          })
                        ) : (
                          <div className="p-6 text-center text-xs text-muted-foreground">
                            Nenhuma filial listada para este tenant.
                          </div>
                        )}
                      </div>
                    </TabsContent>

                    {/* ABA 4: Limites e Alçadas (Policies Numéricas) */}
                    <TabsContent value="limits" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-border/60 p-4 bg-muted/10">
                        <h4 className="text-sm font-semibold text-foreground">Limites & Alçadas Numéricas (Policies)</h4>
                        <p className="text-xs text-muted-foreground mt-1">
                          Configure valores máximos permitidos para operações financeiras e comerciais. <em>Não Configurado</em> é diferente de <em>0</em>.
                        </p>
                      </div>

                      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                        <div className="rounded-xl border border-border/60 p-4 space-y-2">
                          <label className="text-xs font-semibold text-foreground">Desconto Máximo em Vendas (%)</label>
                          <Input
                            type="number"
                            placeholder="Ex: 10"
                            value={draftOverrides.get("sales.discount.apply")?.limit ?? effectiveAccess?.policies?.find((p) => p.policyKey === "sales.discount.max_percent")?.resolvedLimit ?? ""}
                            onChange={(e) =>
                              setPermissionTriState(
                                "sales.discount.apply",
                                "allow",
                                e.target.value ? Number(e.target.value) : null
                              )
                            }
                            className="rounded-xl"
                          />
                          <p className="text-[11px] text-muted-foreground">
                            Chave: sales.discount.max_percent (Estratégia: MAX)
                          </p>
                        </div>

                        <div className="rounded-xl border border-border/60 p-4 space-y-2">
                          <label className="text-xs font-semibold text-foreground">Limite Máximo de Sangria (R$)</label>
                          <Input
                            type="number"
                            placeholder="Ex: 500"
                            value={draftOverrides.get("cash.withdraw.create")?.limit ?? effectiveAccess?.policies?.find((p) => p.policyKey === "cash.withdraw.max_amount")?.resolvedLimit ?? ""}
                            onChange={(e) =>
                              setPermissionTriState(
                                "cash.withdraw.create",
                                "allow",
                                e.target.value ? Number(e.target.value) : null
                              )
                            }
                            className="rounded-xl"
                          />
                          <p className="text-[11px] text-muted-foreground">
                            Chave: cash.withdraw.max_amount (Estratégia: MAX)
                          </p>
                        </div>
                      </div>
                    </TabsContent>

                    {/* ABA 5: Permissões Efetivas Detalhadas */}
                    <TabsContent value="effective_table" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-border/60 overflow-hidden">
                        <table className="w-full text-sm">
                          <thead className="bg-muted/40 text-xs text-muted-foreground">
                            <tr>
                              <th className="px-4 py-3 text-left">Permissão</th>
                              <th className="px-4 py-3 text-left">Resultado Efetivo</th>
                              <th className="px-4 py-3 text-left">Origem do Acesso</th>
                              <th className="px-4 py-3 text-left">Escopo</th>
                              <th className="px-4 py-3 text-left">Alçada / Limite</th>
                            </tr>
                          </thead>
                          <tbody className="divide-y divide-border/40">
                            {allResolvedPermissions.slice(0, 50).map((p) => {
                              const draft = draftOverrides.get(p.permissionKey);
                              const isAllowed = draft ? draft.mode === "allow" : p.result === "ALLOW";
                              return (
                                <tr key={p.permissionKey} className="hover:bg-muted/20">
                                  <td className="px-4 py-3">
                                    <div className="font-semibold text-foreground text-xs">{p.displayName}</div>
                                    <div className="font-mono text-[11px] text-muted-foreground">{p.permissionKey}</div>
                                  </td>
                                  <td className="px-4 py-3">
                                    {isAllowed ? (
                                      <Badge className="bg-emerald-600 text-white text-[11px] font-semibold">
                                        PERMITIDO
                                      </Badge>
                                    ) : (
                                      <Badge variant="secondary" className="text-[11px] font-medium text-muted-foreground">
                                        BLOQUEADO
                                      </Badge>
                                    )}
                                  </td>
                                  <td className="px-4 py-3 text-xs">
                                    <div className="font-medium text-foreground">{p.source}</div>
                                    <div className="text-[11px] text-muted-foreground">{p.sourceDetails || "Herança Canônica"}</div>
                                  </td>
                                  <td className="px-4 py-3 text-xs font-mono">{p.scopeType || "BRANCH"}</td>
                                  <td className="px-4 py-3 text-xs">
                                    {p.resolvedPolicyLimit != null ? `${p.resolvedPolicyLimit}` : "—"}
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>
                    </TabsContent>

                    {/* ABA 6: Simulador de Acesso Operacional */}
                    <TabsContent value="simulator" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-primary/30 bg-primary/5 p-4 flex items-center justify-between">
                        <div>
                          <h4 className="text-sm font-semibold text-foreground flex items-center gap-2">
                            <Users className="h-4 w-4 text-primary" /> Simulador de Acesso: {userSummary.name || "Colaborador"}
                          </h4>
                          <p className="text-xs text-muted-foreground mt-1">
                            Pré-visualização da experiência real na Sidebar, menus e alçadas sem necessidade de login.
                          </p>
                        </div>
                        <Badge className="bg-primary text-primary-foreground text-xs font-mono">
                          PREVIEW MODE
                        </Badge>
                      </div>

                      <div className="grid grid-cols-2 md:grid-cols-4 gap-2">
                        {[
                          { name: "PDV / Vendas", perm: "sales.create" },
                          { name: "Ordens de Serviço", perm: "os.create" },
                          { name: "Controle de Caixa", perm: "cash.access" },
                          { name: "Clientes", perm: "customers.view" },
                          { name: "Estoque & Balanços", perm: "stock.view" },
                          { name: "Compras & Cotações", perm: "purchases.view" },
                          { name: "DRE & Lucratividade", perm: "finance.dre.view" },
                          { name: "Administração", perm: "admin.access" }
                        ].map((mod) => {
                          const isAllowed =
                            userSummary.isTenantDirector ||
                            effectiveAccess?.permissions?.some(
                              (p) => p.permissionKey === mod.perm && p.result === "ALLOW"
                            );
                          return (
                            <div
                              key={mod.perm}
                              className={`flex items-center justify-between p-2.5 rounded-lg border text-xs font-medium ${
                                isAllowed
                                  ? "border-emerald-500/30 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300"
                                  : "border-border/40 bg-muted/20 text-muted-foreground opacity-60"
                              }`}
                            >
                              <span>{mod.name}</span>
                              <span>{isAllowed ? "✓ Visível" : "✕ Oculto"}</span>
                            </div>
                          );
                        })}
                      </div>
                    </TabsContent>

                    {/* ABA 7: Histórico de Alterações de Segurança */}
                    <TabsContent value="history" className="p-5 space-y-4 m-0">
                      <div className="rounded-xl border border-border/60 p-4 bg-muted/10">
                        <h4 className="text-sm font-semibold text-foreground">Linha do Tempo de Segurança</h4>
                        <p className="text-xs text-muted-foreground mt-1">
                          Trilha imutável de concessões, bloqueios, alterações de grupos e alçadas.
                        </p>
                      </div>

                      <div className="rounded-xl border border-border/60 overflow-hidden divide-y divide-border/40">
                        {loadingAudit ? (
                          <div className="p-4 space-y-2">
                            <Skeleton className="h-10 w-full" />
                            <Skeleton className="h-10 w-full" />
                          </div>
                        ) : auditEvents.length > 0 ? (
                          auditEvents.map((ev) => (
                            <div key={ev.id} className="p-3.5 flex items-start justify-between text-xs hover:bg-muted/10">
                              <div className="space-y-1">
                                <div className="font-semibold text-foreground flex items-center gap-2">
                                  <Badge variant="outline" className="text-[10px]">
                                    {ev.action}
                                  </Badge>
                                  <span>{ev.details || "Alteração de segurança"}</span>
                                </div>
                                <p className="text-muted-foreground text-[11px]">
                                  Ator: {ev.actorEmail || "Diretor"} · IP: {ev.ipAddress || "Local"}
                                </p>
                              </div>
                              <div className="text-muted-foreground text-[11px] whitespace-nowrap">
                                {new Date(ev.occurredAt).toLocaleString("pt-BR")}
                              </div>
                            </div>
                          ))
                        ) : (
                          <div className="p-6 text-center text-xs text-muted-foreground">
                            Nenhum registro de auditoria encontrado para este colaborador.
                          </div>
                        )}
                      </div>
                    </TabsContent>
                  </Tabs>
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Wizard Modal: Novo Colaborador (5 Etapas) */}
        <Dialog open={openCreateWizard} onOpenChange={setOpenCreateWizard}>
          <DialogContent className="sm:max-w-lg">
            <DialogHeader>
              <DialogTitle className="flex items-center gap-2">
                <UserPlus className="h-5 w-5 text-primary" />
                Admissão de Colaborador (Passo {wizardStep} de 5)
              </DialogTitle>
              <DialogDescription>
                Fluxo completo de onboarding com herança automática de grupo e filiais.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-4 py-2">
              {wizardStep === 1 ? (
                <div className="space-y-3">
                  <h4 className="text-xs font-bold text-foreground uppercase">1. Dados Pessoais & Acesso</h4>
                  <div className="space-y-1.5">
                    <label className="text-xs font-semibold text-foreground">Nome Completo</label>
                    <Input
                      placeholder="Ex: João da Silva"
                      value={newUserName}
                      onChange={(e) => setNewUserName(e.target.value)}
                      className="rounded-xl"
                    />
                  </div>
                  <div className="space-y-1.5">
                    <label className="text-xs font-semibold text-foreground">E-mail de Acesso</label>
                    <Input
                      type="email"
                      placeholder="Ex: joao.silva@otica.com.br"
                      value={newUserEmail}
                      onChange={(e) => setNewUserEmail(e.target.value)}
                      className="rounded-xl"
                    />
                  </div>
                </div>
              ) : wizardStep === 2 ? (
                <div className="space-y-3">
                  <h4 className="text-xs font-bold text-foreground uppercase">2. Filial Principal</h4>
                  <p className="text-xs text-muted-foreground">Selecione onde o colaborador atuará prioritariamente:</p>
                  <Input
                    value={newUserPrimaryBranch}
                    onChange={(e) => setNewUserPrimaryBranch(e.target.value)}
                    className="rounded-xl"
                    placeholder="Ex: Loja 01 - Colina"
                  />
                </div>
              ) : wizardStep === 3 ? (
                <div className="space-y-3">
                  <h4 className="text-xs font-bold text-foreground uppercase">3. Grupo de Função Base</h4>
                  <p className="text-xs text-muted-foreground">O colaborador herdará todas as permissões deste grupo:</p>
                  <div className="grid grid-cols-2 gap-2 max-h-48 overflow-y-auto p-1 border rounded-xl">
                    {groups.map((g) => {
                      const isSelected = newUserSelectedGroupIds.includes(g.id);
                      return (
                        <div
                          key={g.id}
                          onClick={() => setNewUserSelectedGroupIds([g.id])}
                          className={`flex items-center justify-between p-2.5 rounded-lg border text-xs cursor-pointer ${
                            isSelected ? "border-primary bg-primary/10 font-bold" : "hover:bg-muted/30"
                          }`}
                        >
                          <span>{g.name}</span>
                          {isSelected ? <Check className="h-3.5 w-3.5 text-primary" /> : null}
                        </div>
                      );
                    })}
                  </div>
                </div>
              ) : wizardStep === 4 ? (
                <div className="space-y-3">
                  <h4 className="text-xs font-bold text-foreground uppercase">4. Filiais Autorizadas (Escopo)</h4>
                  <p className="text-xs text-muted-foreground">Selecione as filiais que o colaborador pode acessar:</p>
                  <div className="rounded-xl border p-3 text-xs space-y-2">
                    <label className="flex items-center gap-2">
                      <input type="checkbox" defaultChecked /> Loja 01 - Matriz
                    </label>
                    <label className="flex items-center gap-2">
                      <input type="checkbox" /> Loja 02 - Filial Jaborandi
                    </label>
                  </div>
                </div>
              ) : (
                <div className="space-y-3 text-xs">
                  <h4 className="font-bold text-foreground uppercase">5. Resumo do Acesso</h4>
                  <div className="p-3 bg-muted/20 border rounded-xl space-y-1.5">
                    <div><strong>Nome:</strong> {newUserName}</div>
                    <div><strong>E-mail:</strong> {newUserEmail}</div>
                    <div><strong>Grupo Base:</strong> {groups.find((g) => newUserSelectedGroupIds.includes(g.id))?.name || "Vendedor"}</div>
                    <div><strong>Filial:</strong> {newUserPrimaryBranch}</div>
                  </div>
                  <div className="p-3 bg-emerald-500/10 border border-emerald-500/30 rounded-xl text-emerald-800 dark:text-emerald-200">
                    ✓ <strong>Permitido por herança:</strong> PDV, Clientes, OS, Produtos e Caixa da Filial.
                  </div>
                  <div className="p-3 bg-destructive/10 border border-destructive/30 rounded-xl text-destructive">
                    ✕ <strong>Bloqueado por padrão:</strong> DRE, Cancelamento de Venda, Configurações Fiscais e Administração.
                  </div>
                </div>
              )}
            </div>

            <DialogFooter className="flex justify-between items-center sm:justify-between">
              {wizardStep > 1 ? (
                <Button variant="outline" onClick={() => setWizardStep((s) => s - 1)}>
                  Voltar
                </Button>
              ) : (
                <Button variant="outline" onClick={() => setOpenCreateWizard(false)}>
                  Cancelar
                </Button>
              )}

              {wizardStep < 5 ? (
                <Button onClick={() => setWizardStep((s) => s + 1)} className="bg-primary">
                  Próximo <ArrowRight className="ml-1 h-3 w-3" />
                </Button>
              ) : (
                <Button onClick={handleWizardSubmit} disabled={creatingUser} className="bg-primary">
                  {creatingUser ? "Criando..." : "Criar Colaborador"}
                </Button>
              )}
            </DialogFooter>
          </DialogContent>
        </Dialog>

        {/* Modal de Confirmação de Alterações com Diff */}
        <Dialog open={openSaveConfirm} onOpenChange={setOpenSaveConfirm}>
          <DialogContent className="sm:max-w-lg">
            <DialogHeader>
              <DialogTitle>Confirmar Alterações de Segurança</DialogTitle>
              <DialogDescription>
                Revise as alterações que serão aplicadas atomicamente ao colaborador.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 py-2 text-xs">
              <div className="rounded-xl border p-3 bg-muted/20 space-y-1">
                <div><strong>Colaborador:</strong> {userSummary?.name || userSummary?.email}</div>
                <div><strong>Grupos Vinculados:</strong> {draftGroupIds.length}</div>
                <div><strong>Filiais Autorizadas:</strong> {draftBranchIds.length}</div>
                <div><strong>Exceções (Overrides):</strong> {draftOverrides.size} modificação(ões)</div>
              </div>

              {draftOverrides.size > 0 ? (
                <div className="border rounded-xl p-2 max-h-36 overflow-y-auto space-y-1">
                  {Array.from(draftOverrides.entries()).map(([code, ov]) => (
                    <div key={code} className="flex justify-between items-center">
                      <span className="font-mono">{code}</span>
                      <Badge variant={ov.mode === "allow" ? "default" : ov.mode === "deny" ? "destructive" : "secondary"}>
                        {ov.mode.toUpperCase()}
                      </Badge>
                    </div>
                  ))}
                </div>
              ) : null}
            </div>

            <DialogFooter>
              <Button variant="outline" onClick={() => setOpenSaveConfirm(false)} disabled={savingAll}>
                Cancelar
              </Button>
              <Button onClick={handleCommitChanges} disabled={savingAll} className="bg-primary">
                {savingAll ? "Salvando..." : "Confirmar e Gravar"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      </RegistryPageLayout>
    </RouteGuard>
  );
}
