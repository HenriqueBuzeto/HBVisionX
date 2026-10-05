"use client";

import { useEffect, useMemo, useState, useCallback } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { StickyFooterActions } from "@/components/second-screen";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { toast } from "sonner";
import {
  Shield,
  Key,
  Building,
  CheckCircle2,
  XCircle,
  Clock,
  Search,
  RefreshCw,
  Eye,
  Sliders,
  AlertTriangle,
  RotateCcw,
  Layers,
  Lock,
  Filter,
  Check,
  ChevronDown,
  ChevronRight,
  UserCheck,
  DollarSign,
  Briefcase,
  Store,
  Sparkles,
  ExternalLink,
  User,
  Phone,
  Mail,
  FileText,
  Tag
} from "lucide-react";
import { useSellerProfile, useUser, useUsers, useUserActions } from "@/features/admin/rbac/hooks";
import {
  fetchAdminGroups,
  fetchUserSecuritySummary,
  setUserGroups,
  setUserPermissionOverride,
  setUserPermissionOverridesBatch,
  setUserBranches,
  fetchAdminUserEffectiveAccess,
  AdminGroup,
  AdminEffectiveAccessReport,
  AdminEffectivePermission
} from "@/features/admin/rbac/enterpriseApi";
import { CANONICAL_PERMISSIONS, DEFAULT_GROUPS_FALLBACK, getModuleLabel } from "@/features/admin/rbac/canonicalPermissions";

function formatCpf(raw: string) {
  const digits = raw.replace(/\D/g, "").slice(0, 11);
  if (!digits) return "";
  return digits
    .replace(/^(\d{3})(\d)/, "$1.$2")
    .replace(/^(\d{3})\.(\d{3})(\d)/, "$1.$2.$3")
    .replace(/\.(\d{3})(\d{1,2})$/, ".$1-$2");
}

const schema = z.object({
  email: z.string().email("Email inválido"),
  firstName: z.string().optional(),
  lastName: z.string().optional(),
  displayName: z.string().optional(),
  username: z.string().optional(),
  phone: z.string().optional(),
  cpf: z.string().optional(),
  jobTitle: z.string().optional(),
  department: z.string().optional(),
  isPdvUser: z.boolean().default(true),
  isBackofficeUser: z.boolean().default(true),
  commissionPercent: z.coerce.number().min(0).max(100).default(0),
  monthlyGoalAmount: z.coerce.number().min(0).default(0),
  sellerNotes: z.string().optional(),
  status: z.string().optional(),
  profileIds: z.array(z.string()).default([])
});

type FormValues = z.infer<typeof schema>;

function displayName(u: { firstName?: string | null; lastName?: string | null; email: string }) {
  const full = `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim();
  return full || u.email;
}

export default function UsuarioEditPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const user = useUser(id);
  const allUsers = useUsers({ pageSize: 200 });
  const sellerProfile = useSellerProfile(id);
  const actions = useUserActions();

  const [saving, setSaving] = useState(false);
  const [activeTab, setActiveTab] = useState("dados-gerais");

  // RBAC Enterprise States
  const [adminGroups, setAdminGroups] = useState<AdminGroup[]>([]);
  const [effectiveAccess, setEffectiveAccess] = useState<AdminEffectiveAccessReport | null>(null);
  const [userSummary, setUserSummary] = useState<any | null>(null);
  const [loadingSecurity, setLoadingSecurity] = useState(false);

  // Security Draft States for Permissions Tab
  const [draftOverrides, setDraftOverrides] = useState<Map<string, { mode: "allow" | "deny" | "inherited"; limit?: number | null; reason?: string }>>(new Map());
  const [persistedOverrides, setPersistedOverrides] = useState<Map<string, { mode: "allow" | "deny" | "inherited"; limit?: number | null; reason?: string }>>(new Map());
  const [draftGroupIds, setDraftGroupIds] = useState<string[]>([]);
  const [permSearch, setPermSearch] = useState("");
  const [permFilterStatus, setPermFilterStatus] = useState<"ALL" | "ALLOW" | "DENY" | "OVERRIDE" | "CRITICAL">("ALL");
  const [collapsedModules, setCollapsedModules] = useState<Record<string, boolean>>({});
  const [savingSecurity, setSavingSecurity] = useState(false);

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: "",
      firstName: "",
      lastName: "",
      displayName: "",
      username: "",
      phone: "",
      cpf: "",
      jobTitle: "",
      department: "",
      isPdvUser: true,
      isBackofficeUser: true,
      commissionPercent: 0,
      monthlyGoalAmount: 0,
      sellerNotes: "",
      status: "active",
      profileIds: []
    }
  });

  const { register, handleSubmit, setValue, watch, formState, reset } = form;

  // Carrega os dados de segurança canônicos (grupos, acesso efetivo e overrides)
  const loadSecurityData = useCallback(async () => {
    if (!id) return;
    setLoadingSecurity(true);
    try {
      const [groupsRes, summaryRes, accessRes] = await Promise.all([
        fetchAdminGroups().catch(() => ({ data: [] })),
        fetchUserSecuritySummary(id).catch(() => null),
        fetchAdminUserEffectiveAccess(id).catch(() => null)
      ]);

      const groups = (groupsRes as any)?.data ?? (Array.isArray(groupsRes) ? groupsRes : []);
      if (Array.isArray(groups)) {
        setAdminGroups(groups);
      }

      if (summaryRes) {
        setUserSummary(summaryRes);
        if (summaryRes.profileIds && summaryRes.profileIds.length > 0) {
          setDraftGroupIds(summaryRes.profileIds);
          setValue("profileIds", summaryRes.profileIds, { shouldDirty: false });
        }

        const map = new Map<string, { mode: "allow" | "deny" | "inherited"; limit?: number | null; reason?: string }>();
        summaryRes.overrides.forEach((ov) => {
          map.set(ov.permissionCode.toLowerCase(), {
            mode: ov.accessMode,
            limit: ov.limitValue ?? null,
            reason: ov.reason || ""
          });
        });
        setPersistedOverrides(map);
      } else {
        setPersistedOverrides(new Map());
      }

      if (accessRes) {
        setEffectiveAccess(accessRes);
      }
    } catch (err: any) {
      console.error("Erro ao carregar dados de segurança:", err);
    } finally {
      setLoadingSecurity(false);
    }
  }, [id, setValue]);

  useEffect(() => {
    loadSecurityData();
  }, [loadSecurityData]);

  useEffect(() => {
    if (!user.data) return;
    const initialProfiles = (user.data.profileIds ?? []) as string[];
    reset({
      email: user.data.email,
      firstName: user.data.firstName ?? "",
      lastName: user.data.lastName ?? "",
      displayName: user.data.displayName ?? "",
      username: user.data.username ?? "",
      phone: user.data.phone ?? "",
      cpf: user.data.cpf ? formatCpf(user.data.cpf) : "",
      jobTitle: user.data.jobTitle ?? "",
      department: user.data.department ?? "",
      isPdvUser: Boolean(user.data.isPdvUser ?? true),
      isBackofficeUser: Boolean(user.data.isBackofficeUser ?? true),
      commissionPercent: sellerProfile.data?.commissionPercent ?? 0,
      monthlyGoalAmount: sellerProfile.data?.monthlyGoalAmount ?? 0,
      sellerNotes: sellerProfile.data?.notes ?? "",
      status: user.data.status ?? "active",
      profileIds: initialProfiles
    });
    if (initialProfiles.length > 0 && draftGroupIds.length === 0) {
      setDraftGroupIds(initialProfiles);
    }
  }, [reset, sellerProfile.data?.commissionPercent, sellerProfile.data?.monthlyGoalAmount, sellerProfile.data?.notes, user.data]);

  // Calcula o código sequencial curto amigável (1, 2, 3...)
  const displaySequentialCode = useMemo(() => {
    if (user.data?.internalCode && /^\d+$/.test(String(user.data.internalCode))) {
      return String(user.data.internalCode);
    }
    const items = (allUsers.data?.items ?? []) as any[];
    const idx = items.findIndex((u) => String(u.id) === String(id));
    if (idx >= 0) return String(idx + 1);
    return "1";
  }, [allUsers.data?.items, id, user.data?.internalCode]);

  const selectedProfileIds = watch("profileIds");
  const cpfValue = watch("cpf") || "";

  // Grupos disponíveis com fallback canônico
  const availableGroups = useMemo(() => {
    if (adminGroups.length > 0) {
      return adminGroups.filter((g) => String(g.status ?? "").toLowerCase() === "active");
    }
    return DEFAULT_GROUPS_FALLBACK;
  }, [adminGroups]);

  const title = user.data ? displayName(user.data) : "Usuário";

  const [savingGroups, setSavingGroups] = useState(false);

  async function onSubmit(values: FormValues) {
    setSaving(true);
    try {
      await actions.saveSellerProfile({
        userId: id,
        patch: {
          commissionPercent: values.commissionPercent,
          monthlyGoalAmount: values.monthlyGoalAmount,
          notes: values.sellerNotes ?? null
        }
      }).catch(() => null);

      await actions.update({
        userId: id,
        patch: {
          email: values.email,
          firstName: values.firstName ?? null,
          lastName: values.lastName ?? null,
          displayName: values.displayName ?? null,
          username: values.username ?? null,
          phone: values.phone ?? null,
          cpf: values.cpf ? values.cpf.replace(/\D/g, "") : null,
          jobTitle: values.jobTitle ?? null,
          department: values.department ?? null,
          isPdvUser: values.isPdvUser,
          isBackofficeUser: values.isBackofficeUser,
          status: values.status ?? null,
          profileIds: values.profileIds
        }
      });

      if (values.profileIds && values.profileIds.length >= 0) {
        await setUserGroups(id, values.profileIds).catch(() => null);
      }

      toast.success("Usuário atualizado com sucesso!");
      await loadSecurityData();
      router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`);
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar usuário");
    } finally {
      setSaving(false);
    }
  }

  const handleSaveGroupsOnly = async (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    setSavingGroups(true);
    try {
      const selectedIds = watch("profileIds") || [];
      await setUserGroups(id, selectedIds);
      await actions.update({
        userId: id,
        patch: {
          profileIds: selectedIds
        }
      }).catch(() => null);

      toast.success("Grupos vinculados com sucesso!");
      await loadSecurityData();
    } catch (err: any) {
      toast.error(err.message || "Erro ao vincular grupos");
    } finally {
      setSavingGroups(false);
    }
  };

  const handleToggleOverride = (permKey: string, currentResult: "ALLOW" | "DENY", hasOverride: boolean) => {
    const existing = draftOverrides.get(permKey);
    let nextMode: "allow" | "deny" | "inherited" = "inherited";

    if (!existing) {
      if (hasOverride) {
        nextMode = "inherited";
      } else {
        nextMode = currentResult === "ALLOW" ? "deny" : "allow";
      }
    } else {
      if (existing.mode === "allow") nextMode = "deny";
      else if (existing.mode === "deny") nextMode = "inherited";
      else nextMode = "allow";
    }

    const nextMap = new Map(draftOverrides);
    nextMap.set(permKey, { mode: nextMode, limit: null, reason: "Ajuste individual no perfil de usuário" });
    setDraftOverrides(nextMap);
  };

  const handleSaveSecurityOverrides = async () => {
    if (draftOverrides.size === 0) return;
    setSavingSecurity(true);
    try {
      const overridesList = Array.from(draftOverrides.entries()).map(([code, override]) => ({
        permissionCode: code,
        accessMode: override.mode,
        limitValue: override.limit,
        reason: override.reason || "Override customizado no cadastro do usuário"
      }));

      await setUserPermissionOverridesBatch(id, overridesList);

      // Limpa os rascunhos pendentes e recarrega os dados soberanos do backend
      setDraftOverrides(new Map());
      toast.success("Permissões salvas com sucesso!");
      await loadSecurityData();
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar permissões");
    } finally {
      setSavingSecurity(false);
    }
  };

  // Constrói a lista de permissões consumindo os dados canônicos e o resultado soberano do backend
  const allResolvedPermissions = useMemo<AdminEffectivePermission[]>(() => {
    const backendPermMap = new Map<string, AdminEffectivePermission>();
    const rawPerms = effectiveAccess?.permissions || (effectiveAccess as any)?.data?.permissions || (effectiveAccess as any)?.data?.data?.permissions || [];
    if (Array.isArray(rawPerms)) {
      for (const p of rawPerms) {
        const key = String(p.permissionKey || (p as any).code || (p as any).Code || "").toLowerCase();
        if (key) {
          backendPermMap.set(key, p);
        }
      }
    }

    return CANONICAL_PERMISSIONS.map((cp) => {
      const codeKey = cp.code.toLowerCase();
      const existing = backendPermMap.get(codeKey);
      const persisted = persistedOverrides.get(codeKey);

      if (persisted) {
        const isAllow = persisted.mode === "allow";
        return {
          permissionKey: cp.code,
          displayName: cp.displayName,
          module: getModuleLabel(cp.module),
          resource: cp.resource,
          riskLevel: cp.riskLevel,
          result: (isAllow ? "ALLOW" : "DENY") as "ALLOW" | "DENY",
          source: isAllow ? "USER_OVERRIDE_ALLOW" : "USER_OVERRIDE_DENY",
          sourceDetails: persisted.reason || "Exceção Individual do Usuário",
          grantedProfiles: existing?.grantedProfiles ?? [],
          hasUserOverride: true,
          overrideAccessMode: persisted.mode,
          policyKey: cp.policyKey,
          resolvedPolicyLimit: persisted.limit ?? null,
          scopeType: cp.supportsScope ? "BRANCH" : "GLOBAL"
        };
      }

      if (existing) {
        return {
          ...existing,
          permissionKey: cp.code,
          module: getModuleLabel(existing.module || cp.module)
        };
      }

      return {
        permissionKey: cp.code,
        displayName: cp.displayName,
        module: getModuleLabel(cp.module),
        resource: cp.resource,
        riskLevel: cp.riskLevel,
        result: "DENY" as "ALLOW" | "DENY",
        source: "DEFAULT_DENY",
        sourceDetails: "Nenhum grupo ou override concedido",
        grantedProfiles: [],
        hasUserOverride: false,
        overrideAccessMode: null,
        policyKey: cp.policyKey,
        resolvedPolicyLimit: null,
        scopeType: cp.supportsScope ? "BRANCH" : "GLOBAL"
      };
    });
  }, [effectiveAccess, persistedOverrides]);

  const filteredPermissions = useMemo(() => {
    return allResolvedPermissions.filter((p) => {
      const matchSearch =
        !permSearch.trim() ||
        p.displayName.toLowerCase().includes(permSearch.toLowerCase()) ||
        p.permissionKey.toLowerCase().includes(permSearch.toLowerCase()) ||
        (p.module && p.module.toLowerCase().includes(permSearch.toLowerCase()));

      if (!matchSearch) return false;

      const hasDraft = draftOverrides.has(p.permissionKey);
      const draftMode = draftOverrides.get(p.permissionKey)?.mode;
      const effectiveRes = hasDraft
        ? draftMode === "allow"
          ? "ALLOW"
          : draftMode === "deny"
          ? "DENY"
          : p.result
        : p.result;

      if (permFilterStatus === "ALLOW") return effectiveRes === "ALLOW";
      if (permFilterStatus === "DENY") return effectiveRes === "DENY";
      if (permFilterStatus === "OVERRIDE") return hasDraft || p.hasUserOverride;
      if (permFilterStatus === "CRITICAL") return p.riskLevel === "CRITICAL" || p.riskLevel === "HIGH";

      return true;
    });
  }, [allResolvedPermissions, permSearch, permFilterStatus, draftOverrides]);

  const groupedPermissionsByModule = useMemo(() => {
    const groupsMap: Record<string, AdminEffectivePermission[]> = {};
    filteredPermissions.forEach((p) => {
      const mod = getModuleLabel(p.module || "Geral");
      if (!groupsMap[mod]) groupsMap[mod] = [];
      groupsMap[mod].push(p);
    });
    return groupsMap;
  }, [filteredPermissions]);

  return (
    <SecondScreenLayout
      title="Editar usuário"
      description={user.loading ? "Carregando..." : "Gerencie dados cadastrais, regras comerciais e autorizações."}
      backHref={`/cadastros/usuarios/${encodeURIComponent(id)}`}
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "#" },
        { label: "Usuários", href: "/cadastros/usuarios" },
        { label: "Editar" }
      ]}
      secondaryActions={
        <Button
          variant="outline"
          size="sm"
          onClick={() => router.push("/administracao/usuarios-perfis")}
          className="gap-2 text-xs h-9 rounded-xl border-orange-500/20 bg-orange-500/5 hover:bg-orange-500/10 text-orange-600 font-medium"
        >
          <ExternalLink className="h-3.5 w-3.5" />
          Painel de Governança RBAC
        </Button>
      }
    >
      {user.error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {user.error?.message ?? "Erro ao carregar"}
        </div>
      ) : null}

      <SecondScreenTabs
        items={[
          { id: "dados-gerais", label: "Dados Cadastrais & Acesso" },
          { id: "regras-comerciais", label: "Regras Comerciais & PDV" },
          { id: "grupos-perfis", label: "Grupos & Perfis" },
          { id: "permissoes", label: "Permissões Efetivas & Overrides" },
        ]}
        value={activeTab}
        onValueChange={setActiveTab}
        panels={{
          // ABA 1: DADOS GERAIS
          "dados-gerais": (
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
              {/* Header do Usuário com Avatar */}
              <div className="flex items-center gap-4 p-5 rounded-2xl bg-gradient-to-r from-zinc-50 via-white to-orange-50/40 border border-black/[0.06] shadow-sm">
                <div className="h-14 w-14 rounded-2xl bg-gradient-to-br from-orange-500 to-amber-600 text-white font-bold text-xl flex items-center justify-center shadow-md shadow-orange-500/20 shrink-0">
                  {user.data?.firstName ? user.data.firstName[0].toUpperCase() : user.data?.email ? user.data.email[0].toUpperCase() : "U"}
                </div>
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <h4 className="font-semibold text-foreground text-base truncate">{displayName(user.data || { email: "" })}</h4>
                    <Badge variant={user.data?.status === "active" ? "default" : "secondary"} className="text-xs">
                      {user.data?.status === "active" ? "Ativo" : user.data?.status === "blocked" ? "Bloqueado" : "Inativo"}
                    </Badge>
                    {user.data?.isTenantDirector && (
                      <Badge className="bg-amber-500/10 text-amber-600 border-amber-500/20 text-xs font-semibold">
                        Diretor
                      </Badge>
                    )}
                  </div>
                  <p className="text-xs text-muted-foreground mt-0.5 truncate">{user.data?.email}</p>
                </div>
              </div>

              {/* SEÇÃO 1: Identificação & Acesso Principal */}
              <div className="rounded-2xl border border-black/[0.06] bg-white p-6 shadow-sm space-y-4">
                <div className="border-b border-black/[0.06] pb-3">
                  <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                    <User className="h-4 w-4 text-orange-500" />
                    Identificação do Usuário
                  </h3>
                  <p className="text-xs text-muted-foreground mt-0.5">
                    Dados pessoais e identificadores no sistema.
                  </p>
                </div>

                <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      ID do Sistema
                    </label>
                    <Input
                      value={displaySequentialCode}
                      readOnly
                      className="bg-zinc-50 font-mono text-xs font-bold text-foreground cursor-not-allowed"
                    />
                    <span className="text-[11px] text-muted-foreground">Código gerado sequencialmente</span>
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Primeiro Nome
                    </label>
                    <Input
                      {...register("firstName")}
                      placeholder="Ex: José"
                    />
                    {formState.errors.firstName && (
                      <p className="text-xs text-destructive">{formState.errors.firstName.message}</p>
                    )}
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Sobrenome
                    </label>
                    <Input
                      {...register("lastName")}
                      placeholder="Ex: Silva"
                    />
                    {formState.errors.lastName && (
                      <p className="text-xs text-destructive">{formState.errors.lastName.message}</p>
                    )}
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Nome de Exibição
                    </label>
                    <Input
                      {...register("displayName")}
                      placeholder="Ex: José Silva"
                    />
                    <span className="text-[11px] text-muted-foreground">Como aparece no PDV e relatórios</span>
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Usuário / Login (PDV)
                    </label>
                    <Input
                      {...register("username")}
                      placeholder="Ex: jose.silva"
                    />
                    <span className="text-[11px] text-muted-foreground">Login de acesso rápido</span>
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      CPF
                    </label>
                    <Input
                      value={cpfValue}
                      onChange={(e) => {
                        const formatted = formatCpf(e.target.value);
                        setValue("cpf", formatted, { shouldDirty: true, shouldValidate: true });
                      }}
                      placeholder="000.000.000-00"
                      maxLength={14}
                    />
                    <span className="text-[11px] text-muted-foreground">Formatação automática com pontos e traço</span>
                  </div>
                </div>
              </div>

              {/* SEÇÃO 2: Contato & Atribuição Profissional */}
              <div className="rounded-2xl border border-black/[0.06] bg-white p-6 shadow-sm space-y-4">
                <div className="border-b border-black/[0.06] pb-3">
                  <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                    <Briefcase className="h-4 w-4 text-orange-500" />
                    Contato e Atribuição Corporativa
                  </h3>
                  <p className="text-xs text-muted-foreground mt-0.5">
                    Canais de comunicação, função na empresa e status operacional.
                  </p>
                </div>

                <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                  <div className="space-y-1.5 sm:col-span-2">
                    <label className="block text-xs font-semibold text-zinc-700">
                      E-mail de Acesso <span className="text-orange-600">*</span>
                    </label>
                    <Input
                      {...register("email")}
                      placeholder="usuario@otica.com.br"
                    />
                    {formState.errors.email && (
                      <p className="text-xs text-destructive">{formState.errors.email.message}</p>
                    )}
                  </div>

                  <div className="space-y-1.5 sm:col-span-2">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Telefone / WhatsApp
                    </label>
                    <Input
                      {...register("phone")}
                      placeholder="(00) 00000-0000"
                    />
                  </div>

                  <div className="space-y-1.5 sm:col-span-2">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Cargo / Função
                    </label>
                    <Input
                      {...register("jobTitle")}
                      placeholder="Ex: Diretor(a), Consultor(a) Óptico"
                    />
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Departamento
                    </label>
                    <Input
                      {...register("department")}
                      placeholder="Ex: Vendas, Financeiro"
                    />
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Status da Conta
                    </label>
                    <select
                      {...register("status")}
                      className="flex h-10 w-full items-center justify-between gap-2 rounded-xl border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-xs font-medium text-zinc-900 shadow-sm outline-none focus:border-orange-500 focus:ring-1 focus:ring-orange-500"
                    >
                      <option value="active">Ativo (Permitido)</option>
                      <option value="inactive">Inativo</option>
                      <option value="blocked">Bloqueado</option>
                    </select>
                  </div>
                </div>
              </div>

              {/* SEÇÃO 3: Escopo de Acesso aos Módulos */}
              <div className="rounded-2xl border border-black/[0.06] bg-white p-6 shadow-sm space-y-4">
                <div className="border-b border-black/[0.06] pb-3">
                  <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                    <Store className="h-4 w-4 text-orange-500" />
                    Escopo de Acesso aos Ambientes
                  </h3>
                  <p className="text-xs text-muted-foreground mt-0.5">
                    Determine quais interfaces o usuário pode autenticar e utilizar.
                  </p>
                </div>

                <div className="grid gap-4 md:grid-cols-2">
                  <label className="flex items-center justify-between rounded-2xl border border-black/[0.06] bg-zinc-50/40 p-4 hover:border-orange-500/30 hover:bg-orange-50/10 transition-all cursor-pointer shadow-sm">
                    <div className="space-y-0.5">
                      <div className="font-semibold text-sm text-foreground flex items-center gap-2">
                        <Store className="h-4 w-4 text-orange-600" />
                        Acesso ao PDV
                      </div>
                      <div className="text-xs text-muted-foreground">Permite operar terminais de caixa, criar pedidos e vendas</div>
                    </div>
                    <input type="checkbox" className="h-4 w-4 rounded text-orange-500 focus:ring-orange-500" {...register("isPdvUser")} />
                  </label>

                  <label className="flex items-center justify-between rounded-2xl border border-black/[0.06] bg-zinc-50/40 p-4 hover:border-orange-500/30 hover:bg-orange-50/10 transition-all cursor-pointer shadow-sm">
                    <div className="space-y-0.5">
                      <div className="font-semibold text-sm text-foreground flex items-center gap-2">
                        <Briefcase className="h-4 w-4 text-blue-600" />
                        Acesso ao Backoffice
                      </div>
                      <div className="text-xs text-muted-foreground">Permite acessar o painel administrativo e cadastros gerenciais</div>
                    </div>
                    <input type="checkbox" className="h-4 w-4 rounded text-orange-500 focus:ring-orange-500" {...register("isBackofficeUser")} />
                  </label>
                </div>
              </div>

              <StickyFooterActions>
                <Button variant="outline" type="button" onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`)}>
                  Cancelar
                </Button>
                <Button className="h-10 rounded-xl bg-orange-600 hover:bg-orange-700 text-white shadow-md shadow-orange-600/20" disabled={saving || user.loading} type="submit">
                  {saving ? "Salvando..." : "Salvar Alterações"}
                </Button>
              </StickyFooterActions>
            </form>
          ),

          // ABA 2: REGRAS COMERCIAIS
          "regras-comerciais": (
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
              <div className="grid gap-4 md:grid-cols-3">
                <div className="p-5 rounded-2xl bg-gradient-to-br from-emerald-50 to-emerald-100/40 border border-emerald-500/10 shadow-sm">
                  <div className="text-xs font-semibold text-emerald-800 uppercase tracking-wider flex items-center gap-1.5">
                    <DollarSign className="h-4 w-4" /> Comissão Padrão
                  </div>
                  <div className="text-2xl font-bold text-emerald-950 mt-2">
                    {watch("commissionPercent") || 0}%
                  </div>
                  <div className="text-[11px] text-emerald-700/80 mt-1">Calculada sobre vendas fechadas</div>
                </div>

                <div className="p-5 rounded-2xl bg-gradient-to-br from-blue-50 to-blue-100/40 border border-blue-500/10 shadow-sm">
                  <div className="text-xs font-semibold text-blue-800 uppercase tracking-wider flex items-center gap-1.5">
                    <Sparkles className="h-4 w-4" /> Meta Mensal
                  </div>
                  <div className="text-2xl font-bold text-blue-950 mt-2">
                    R$ {Number(watch("monthlyGoalAmount") || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </div>
                  <div className="text-[11px] text-blue-700/80 mt-1">Meta de faturamento individual</div>
                </div>

                <div className="p-5 rounded-2xl bg-gradient-to-br from-purple-50 to-purple-100/40 border border-purple-500/10 shadow-sm">
                  <div className="text-xs font-semibold text-purple-800 uppercase tracking-wider flex items-center gap-1.5">
                    <UserCheck className="h-4 w-4" /> Status Comercial
                  </div>
                  <div className="text-sm font-bold text-purple-950 mt-2">
                    {watch("isPdvUser") ? "Habilitado para Vendas" : "Vendas Desabilitadas"}
                  </div>
                  <div className="text-[11px] text-purple-700/80 mt-1">Aparece na listagem do PDV</div>
                </div>
              </div>

              <div className="rounded-2xl border border-black/[0.06] bg-white p-6 shadow-sm space-y-4">
                <div className="border-b border-black/[0.06] pb-3">
                  <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                    <DollarSign className="h-4 w-4 text-emerald-600" />
                    Parâmetros Comerciais & Metas
                  </h3>
                  <p className="text-xs text-muted-foreground mt-0.5">
                    Configure as condições de remuneração e metas de venda do colaborador.
                  </p>
                </div>

                <div className="grid gap-4 sm:grid-cols-2">
                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Comissão (%)
                    </label>
                    <Input
                      type="number"
                      step="0.01"
                      {...register("commissionPercent")}
                      placeholder="0.00"
                    />
                    <span className="text-[11px] text-muted-foreground">Percentual de 0 a 100</span>
                  </div>

                  <div className="space-y-1.5">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Meta Mensal (R$)
                    </label>
                    <Input
                      type="number"
                      step="0.01"
                      {...register("monthlyGoalAmount")}
                      placeholder="0.00"
                    />
                    <span className="text-[11px] text-muted-foreground">Objetivo mensal individual de vendas</span>
                  </div>

                  <div className="space-y-1.5 sm:col-span-2">
                    <label className="block text-xs font-semibold text-zinc-700">
                      Observações Comerciais
                    </label>
                    <Input
                      {...register("sellerNotes")}
                      placeholder="Ex: Vendedor comissionado loja matriz"
                    />
                  </div>
                </div>
              </div>

              <StickyFooterActions>
                <Button variant="outline" type="button" onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`)}>
                  Cancelar
                </Button>
                <Button className="h-10 rounded-xl bg-orange-600 hover:bg-orange-700 text-white shadow-md shadow-orange-600/20" disabled={saving || user.loading} type="submit">
                  {saving ? "Salvando..." : "Salvar Regras Comerciais"}
                </Button>
              </StickyFooterActions>
            </form>
          ),

          // ABA 3: GRUPOS & PERFIS
          "grupos-perfis": (
            <form onSubmit={handleSaveGroupsOnly} className="space-y-6">
              <div className="flex items-center justify-between p-4 rounded-2xl bg-blue-50/50 border border-blue-500/10 shadow-sm">
                <div className="flex items-center gap-3">
                  <Shield className="h-5 w-5 text-blue-600" />
                  <div>
                    <div className="text-xs font-semibold text-blue-900">Múltiplos Grupos Ativos</div>
                    <div className="text-[11px] text-blue-700">Selecione os grupos para herança cumulativa de permissões operacionais.</div>
                  </div>
                </div>
                <Badge variant="outline" className="bg-white font-medium text-blue-900 border-blue-200">
                  {selectedProfileIds.length} selecionado(s)
                </Badge>
              </div>

              <div className="rounded-2xl border border-black/[0.06] bg-white p-6 shadow-sm space-y-4">
                <div className="border-b border-black/[0.06] pb-3">
                  <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                    <Layers className="h-4 w-4 text-orange-500" />
                    Grupos de Acesso Disponíveis
                  </h3>
                  <p className="text-xs text-muted-foreground mt-0.5">
                    Clique no card para vincular ou desvincular o grupo deste usuário.
                  </p>
                </div>

                {availableGroups.length === 0 ? (
                  <div className="text-center py-8 text-sm text-muted-foreground">Nenhum grupo ativo disponível.</div>
                ) : (
                  <div className="grid gap-3 sm:grid-cols-2">
                    {availableGroups.map((p) => {
                      const isChecked = selectedProfileIds.includes(p.id);
                      return (
                        <div
                          key={p.id}
                          onClick={() => {
                            const next = isChecked
                              ? selectedProfileIds.filter((x) => x !== p.id)
                              : [...selectedProfileIds, p.id];
                            setValue("profileIds", next, { shouldDirty: true });
                          }}
                          className={`flex items-start justify-between p-4 rounded-2xl border transition-all cursor-pointer ${
                            isChecked
                              ? "border-orange-500/40 bg-orange-50/30 shadow-sm ring-1 ring-orange-500/20"
                              : "border-black/[0.06] bg-white hover:border-black/[0.12] hover:bg-zinc-50/50"
                          }`}
                        >
                          <div className="space-y-1 pr-3">
                            <div className="flex items-center gap-2">
                              <span className="font-semibold text-sm text-foreground">{p.name}</span>
                              {p.isSystem && (
                                <Badge variant="secondary" className="text-[10px] px-1.5 py-0 h-4">
                                  Sistema
                                </Badge>
                              )}
                            </div>
                            <p className="text-xs text-muted-foreground line-clamp-2">
                              {p.description || "Sem descrição informada."}
                            </p>
                            <div className="text-[10.5px] font-mono text-zinc-400 mt-1">Nível: {p.hierarchyLevel ?? 10}</div>
                          </div>
                          <div
                            className={`h-7 px-3 rounded-full text-xs font-semibold flex items-center gap-1.5 shrink-0 transition-colors ${
                              isChecked
                                ? "bg-orange-500 text-white shadow-sm"
                                : "bg-zinc-100 text-zinc-500 hover:bg-zinc-200"
                            }`}
                          >
                            {isChecked ? (
                              <>
                                <Check className="h-3.5 w-3.5" /> Vinculado
                              </>
                            ) : (
                              "Vincular"
                            )}
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>

              <StickyFooterActions>
                <Button variant="outline" type="button" onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`)}>
                  Cancelar
                </Button>
                <Button className="h-10 rounded-xl bg-orange-600 hover:bg-orange-700 text-white shadow-md shadow-orange-600/20" disabled={savingGroups || user.loading} type="submit">
                  {savingGroups ? "Salvando..." : "Salvar Grupos Vinculados"}
                </Button>
              </StickyFooterActions>
            </form>
          ),

          // ABA 4: PERMISSÕES EFETIVAS & OVERRIDES
          "permissoes": (
            <div className="space-y-6">
              {/* Header com Descrição & Barra de Ações Rápidas */}
              <div className="rounded-2xl border border-black/[0.06] bg-white p-5 shadow-sm space-y-4">
                <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 border-b border-black/[0.06] pb-4">
                  <div>
                    <h3 className="text-base font-bold text-foreground flex items-center gap-2">
                      <Shield className="h-5 w-5 text-orange-500" />
                      Permissões e Acessos do Usuário
                    </h3>
                    <p className="text-xs text-muted-foreground mt-0.5">
                      Marque as caixas de seleção para conceder ou revogar permissões nos módulos operacionais.
                    </p>
                  </div>

                  <div className="flex items-center gap-2 flex-wrap">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => {
                        // Marcar todas como Permitidas
                        const next = new Map(draftOverrides);
                        allResolvedPermissions.forEach((p) => {
                          next.set(p.permissionKey, { mode: "allow", limit: null, reason: "Habilitado em massa" });
                        });
                        setDraftOverrides(next);
                      }}
                      className="h-9 rounded-xl text-xs font-medium"
                    >
                      Marcar Todas
                    </Button>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => {
                        // Desmarcar todas
                        const next = new Map(draftOverrides);
                        allResolvedPermissions.forEach((p) => {
                          next.set(p.permissionKey, { mode: "deny", limit: null, reason: "Desabilitado em massa" });
                        });
                        setDraftOverrides(next);
                      }}
                      className="h-9 rounded-xl text-xs font-medium"
                    >
                      Desmarcar Todas
                    </Button>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => {
                        const next = new Map(draftOverrides);
                        persistedOverrides.forEach((_, key) => {
                          next.set(key, { mode: "inherited", limit: null, reason: "Restaurado para padrão do perfil/grupo" });
                        });
                        setDraftOverrides(next);
                      }}
                      disabled={draftOverrides.size === 0 && persistedOverrides.size === 0}
                      className="h-9 rounded-xl text-xs font-medium"
                    >
                      Restaurar Padrão
                    </Button>
                    <Button
                      size="sm"
                      onClick={handleSaveSecurityOverrides}
                      disabled={savingSecurity || draftOverrides.size === 0}
                      className="h-9 rounded-xl text-xs font-medium bg-orange-600 hover:bg-orange-700 text-white shadow-sm shadow-orange-600/20"
                    >
                      <Check className="h-4 w-4 mr-1.5" />
                      {savingSecurity ? "Salvando..." : "Salvar Permissões"}
                    </Button>
                  </div>
                </div>

                {/* Filtro de Busca */}
                <div className="flex flex-col sm:flex-row items-center justify-between gap-3 pt-1">
                  <div className="relative w-full sm:w-80">
                    <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                    <Input
                      placeholder="Filtrar rotinas por nome..."
                      value={permSearch}
                      onChange={(e) => setPermSearch(e.target.value)}
                      className="pl-9 h-9 text-xs bg-zinc-50 border-black/[0.08] rounded-xl"
                    />
                  </div>

                  <div className="flex items-center gap-3 text-xs text-muted-foreground">
                    <span>
                      Total: <strong className="text-foreground">{filteredPermissions.length}</strong> rotinas
                    </span>
                    <span>·</span>
                    <span className="text-emerald-700 font-medium">
                      {filteredPermissions.filter((p) => {
                        const d = draftOverrides.get(p.permissionKey);
                        return d ? d.mode === "allow" : p.result === "ALLOW";
                      }).length} ativas
                    </span>
                    {draftOverrides.size > 0 && (
                      <Badge className="bg-amber-500/10 text-amber-700 border-amber-500/30 text-xs px-2">
                        {draftOverrides.size} alteração(ões) pendente(s)
                      </Badge>
                    )}
                  </div>
                </div>
              </div>

              {/* Grid de Cards por Módulo no Formato Compacto com Checkboxes (Estilo 3 Colunas) */}
              {loadingSecurity ? (
                <div className="py-16 text-center text-sm text-muted-foreground flex items-center justify-center gap-2">
                  <RefreshCw className="h-4 w-4 animate-spin text-orange-500" />
                  Carregando módulos e permissões...
                </div>
              ) : Object.keys(groupedPermissionsByModule).length === 0 ? (
                <div className="py-16 text-center text-sm text-muted-foreground bg-white rounded-2xl border border-black/[0.06] p-8">
                  Nenhuma permissão encontrada para a busca &quot;{permSearch}&quot;.
                </div>
              ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5 items-start">
                  {Object.entries(groupedPermissionsByModule).map(([modName, perms]) => {
                    const allCheckedInModule = perms.every((p) => {
                      const d = draftOverrides.get(p.permissionKey);
                      return d ? d.mode === "allow" : p.result === "ALLOW";
                    });

                    const someCheckedInModule = perms.some((p) => {
                      const d = draftOverrides.get(p.permissionKey);
                      return d ? d.mode === "allow" : p.result === "ALLOW";
                    });

                    const countAllowed = perms.filter((p) => {
                      const d = draftOverrides.get(p.permissionKey);
                      return d ? d.mode === "allow" : p.result === "ALLOW";
                    }).length;

                    return (
                      <div
                        key={modName}
                        className="rounded-2xl border border-black/[0.08] bg-white overflow-hidden shadow-sm flex flex-col"
                      >
                        {/* Header do Módulo com Checkbox Global */}
                        <div
                          onClick={() => {
                            const next = new Map(draftOverrides);
                            const targetState = !allCheckedInModule;
                            perms.forEach((p) => {
                              next.set(p.permissionKey, {
                                mode: targetState ? "allow" : "deny",
                                limit: null,
                                reason: `Ajuste em lote no módulo ${modName}`
                              });
                            });
                            setDraftOverrides(next);
                          }}
                          className="flex items-center justify-between p-3.5 bg-zinc-100/90 border-b border-black/[0.06] cursor-pointer select-none hover:bg-zinc-200/70 transition-colors"
                        >
                          <div className="flex items-center gap-2">
                            <span className="font-bold text-xs uppercase tracking-wide text-zinc-900">
                              {modName}
                            </span>
                            <span className="text-[11px] text-zinc-500 font-medium">
                              ({countAllowed}/{perms.length})
                            </span>
                          </div>

                          <div
                            className={`h-5 w-5 rounded flex items-center justify-center border transition-all ${
                              allCheckedInModule
                                ? "bg-blue-600 border-blue-600 text-white shadow-sm"
                                : someCheckedInModule
                                ? "bg-blue-100 border-blue-400 text-blue-700"
                                : "bg-white border-zinc-300 hover:border-zinc-400"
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
                        <div className="divide-y divide-black/[0.04]">
                          {perms.map((p, idx) => {
                            const draft = draftOverrides.get(p.permissionKey);
                            const isAllowed = draft ? draft.mode === "allow" : p.result === "ALLOW";
                            const hasDraft = Boolean(draft);

                            return (
                              <div
                                key={p.permissionKey}
                                onClick={() => handleToggleOverride(p.permissionKey, p.result, p.hasUserOverride)}
                                className={`flex items-center justify-between px-3.5 py-2.5 transition-colors cursor-pointer select-none ${
                                  hasDraft
                                    ? isAllowed
                                      ? "bg-emerald-50/60 hover:bg-emerald-100/40"
                                      : "bg-red-50/60 hover:bg-red-100/40"
                                    : p.hasUserOverride && p.overrideAccessMode === "deny"
                                    ? "bg-red-50/30 hover:bg-red-100/30"
                                    : idx % 2 === 0
                                    ? "bg-white hover:bg-zinc-50"
                                    : "bg-zinc-50/60 hover:bg-zinc-100/70"
                                }`}
                              >
                                <div className="min-w-0 pr-2 flex items-center gap-2">
                                  <span className="text-xs font-normal text-zinc-800 line-clamp-1">
                                    {p.displayName}
                                  </span>
                                  {hasDraft ? (
                                    <Badge variant="outline" className={`text-[9.5px] px-1.5 py-0 h-4 ${draft?.mode === "allow" ? "border-emerald-500/40 text-emerald-700 bg-emerald-50" : "border-red-500/40 text-red-700 bg-red-50"}`}>
                                      {draft?.mode === "allow" ? "Pendente: Permitir" : "Pendente: Bloquear"}
                                    </Badge>
                                  ) : p.hasUserOverride ? (
                                    <Badge variant="outline" className={`text-[9.5px] px-1.5 py-0 h-4 ${p.overrideAccessMode === "allow" ? "border-emerald-500/40 text-emerald-700 bg-emerald-50" : "border-red-500/40 text-red-700 bg-red-50"}`}>
                                      {p.overrideAccessMode === "allow" ? "Override: Permitido" : "Override: Bloqueado"}
                                    </Badge>
                                  ) : null}
                                </div>

                                <div
                                  className={`h-4.5 w-4.5 rounded flex items-center justify-center border transition-all shrink-0 ${
                                    isAllowed
                                      ? "bg-blue-600 border-blue-600 text-white shadow-xs"
                                      : "bg-white border-zinc-300 hover:border-zinc-400"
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

              {/* Barra Fixa Inferior com Ações de Salvar e Cancelar */}
              <StickyFooterActions>
                <Button
                  variant="outline"
                  type="button"
                  onClick={() => {
                    setDraftOverrides(new Map());
                    router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`);
                  }}
                >
                  Cancelar / Voltar
                </Button>
                {draftOverrides.size > 0 && (
                  <Button
                    variant="outline"
                    type="button"
                    onClick={() => setDraftOverrides(new Map())}
                  >
                    Descartar Modificações ({draftOverrides.size})
                  </Button>
                )}
                <Button
                  className="h-10 rounded-xl bg-orange-600 hover:bg-orange-700 text-white shadow-md shadow-orange-600/20 font-medium px-6"
                  disabled={savingSecurity || draftOverrides.size === 0}
                  onClick={handleSaveSecurityOverrides}
                  type="button"
                >
                  <Check className="h-4 w-4 mr-1.5" />
                  {savingSecurity ? "Salvando..." : "Salvar Permissões"}
                </Button>
              </StickyFooterActions>
            </div>
          ),
        }}
      />
    </SecondScreenLayout>
  );
}
