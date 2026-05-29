"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { toast } from "sonner";
import { useGroup, useGroupActions, useGroups, usePermissions } from "@/features/admin/rbac/hooks";

type PermissionItem = {
  id: string;
  code: string;
  displayName?: string | null;
  description?: string | null;
  module?: string | null;
  resource?: string | null;
  action?: string | null;
  sortOrder?: number;
};

type GroupItem = {
  id: string;
  name: string;
  status: string;
  isSystem: boolean;
  type: string;
  hierarchyLevel: number;
};

export default function AdminPermissoesPage() {
  const auth = useMockAuthContext();

  const [query, setQuery] = useState("");
  const [saving, setSaving] = useState(false);
  const [activeGroupId, setActiveGroupId] = useState<string>("");
  const [selectedCodes, setSelectedCodes] = useState<Set<string>>(new Set());

  const access = useMemo(() => {
    return can(auth, "admin.permissions.manage");
  }, [auth]);

  const accessAllowed = access.allowed;

  const groups = useGroups({ pageSize: 200 }, { enabled: accessAllowed });
  const permissions = usePermissions({ q: query.trim() ? query.trim() : undefined, pageSize: 200 }, { enabled: accessAllowed });
  const group = useGroup(activeGroupId, { enabled: accessAllowed });
  const actions = useGroupActions();

  const loading = groups.loading || permissions.loading || group.loading;
  const fetching = (groups as any).fetching || (permissions as any).fetching || (group as any).fetching;
  const items = (permissions.data?.items ?? []) as unknown as PermissionItem[];
  const activeGroups = ((groups.data?.items ?? []) as unknown as GroupItem[]).filter((g) => g.status === "active");

  const activeGroup = useMemo(() => {
    return groups.data?.items?.find((g) => g.id === activeGroupId) ?? null;
  }, [groups.data?.items, activeGroupId]);

  useEffect(() => {
    if (!access.allowed) return;
    if (activeGroupId) return;
    const first = activeGroups[0];
    if (first?.id) setActiveGroupId(first.id);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [access.allowed, activeGroups.length]);

  const errorMessage = useMemo(() => {
    return groups.error?.message ?? permissions.error?.message ?? group.error?.message ?? null;
  }, [groups.error, permissions.error, group.error]);

  const lastErrorMessageRef = useRef<string | null>(null);

  useEffect(() => {
    if (!access.allowed) return;
    if (!errorMessage) return;
    if (lastErrorMessageRef.current === errorMessage) return;
    lastErrorMessageRef.current = errorMessage;
    toast.error("Falha ao carregar", { description: errorMessage });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [access.allowed, errorMessage]);

  useEffect(() => {
    if (!activeGroupId) return;
    setSelectedCodes(new Set<string>((group.data?.permissionCodes ?? []) as string[]));
  }, [activeGroupId, group.data?.permissionCodes]);

  function toggle(code: string) {
    setSelectedCodes((prev) => {
      const next = new Set(prev);
      if (next.has(code)) next.delete(code);
      else next.add(code);
      return next;
    });
  }

  async function save() {
    if (!activeGroupId) return;
    setSaving(true);
    try {
      const result = await actions.updatePermissions({
        groupId: activeGroupId,
        permissionCodes: Array.from(selectedCodes)
      });
      toast.success("Permissões atualizadas");
      setSelectedCodes(new Set(result?.data?.permissionCodes ?? []));
    } catch (e: any) {
      toast.error("Falha ao salvar permissões", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Permissões"
          subtitle="Permissões por grupo (RBAC)."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Permissões" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Acesso restrito: {access.reason ?? "sem permissão"}.
        </div>
      ) : (
        <div className="space-y-4">
          <div className="card-premium rounded-[18px] p-5">
            <div className="flex flex-wrap items-end gap-3">
              <div className="w-full sm:w-[320px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">
                  Grupo alvo
                </div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={activeGroupId}
                  onChange={(e) => setActiveGroupId(e.target.value)}
                  disabled={loading || fetching || activeGroups.length === 0}
                >
                  {activeGroups.length === 0 ? (
                    <option value="">Nenhum grupo ativo</option>
                  ) : null}
                  {activeGroups.map((g) => (
                    <option key={g.id} value={g.id}>
                      {g.name}{g.isSystem ? " (Sistema)" : ""}
                    </option>
                  ))}
                </select>
              </div>

              <div className="w-full sm:w-[420px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">
                  Buscar no catálogo
                </div>
                <Input
                  value={query}
                  onChange={(e) => setQuery(e.target.value)}
                  placeholder="Ex.: admin.users.manage, customers.view, finance.cash..."
                  className="mt-2 h-9 rounded-xl"
                />
              </div>

              <div className="ml-auto flex items-center gap-2">
                <div className="hidden md:flex items-center gap-2 text-xs text-muted-foreground">
                  <span>Total: {items.length}</span>
                  <span>· Selecionadas: {selectedCodes.size}</span>
                  {activeGroup ? <span>· Nível: {activeGroup.hierarchyLevel ?? 0}</span> : null}
                  {!loading && fetching ? <span>· Atualizando...</span> : null}
                </div>
                <Button variant="outline" className="rounded-full" onClick={() => group.reload()} disabled={loading || fetching || !activeGroupId}>
                  Atualizar
                </Button>
                <Button className="rounded-full" onClick={save} disabled={saving || fetching || !activeGroupId}>
                  {saving ? "Salvando..." : "Salvar"}
                </Button>
              </div>
            </div>
          </div>

          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">
                Catálogo versionável. O RBAC usa estes códigos para políticas `perm:*`.
              </div>
            </div>

            {loading ? (
              <div className="p-6 space-y-4">
                <div className="flex items-center justify-between">
                  <Skeleton className="h-4 w-52 rounded" />
                  <Skeleton className="h-8 w-28 rounded-full" />
                </div>
                <div className="space-y-3">
                  {Array.from({ length: 10 }).map((_, i) => (
                    <Skeleton key={i} className="h-10 w-full rounded-xl" />
                  ))}
                </div>
              </div>
            ) : errorMessage ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Não foi possível carregar</div>
                <div className="mt-1 text-sm text-muted-foreground">{errorMessage}.</div>
                <div className="mt-4 flex flex-wrap gap-2">
                  <Button
                    variant="outline"
                    className="rounded-full"
                    onClick={() => Promise.all([groups.reload(), permissions.reload(), group.reload()])}
                    disabled={fetching}
                  >
                    Tentar novamente
                  </Button>
                  <Button
                    variant="outline"
                    className="rounded-full"
                    onClick={() => setQuery("")}
                    disabled={fetching || !query}
                  >
                    Limpar busca
                  </Button>
                </div>
              </div>
            ) : items.length === 0 ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Nenhuma permissão encontrada</div>
                <div className="mt-1 text-sm text-muted-foreground">
                  {query.trim() ? "Tente ajustar sua busca ou limpar o filtro." : "O catálogo retornou vazio para este tenant."}
                </div>
                <div className="mt-4 flex flex-wrap gap-2">
                  <Button variant="outline" className="rounded-full" onClick={() => setQuery("")} disabled={!query}>
                    Limpar busca
                  </Button>
                  <Button
                    variant="outline"
                    className="rounded-full"
                    onClick={() => Promise.all([groups.reload(), permissions.reload(), group.reload()])}
                    disabled={fetching}
                  >
                    Atualizar
                  </Button>
                </div>
              </div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Status</th>
                      <th className="px-6 py-3 text-left font-medium">Código</th>
                      <th className="px-6 py-3 text-left font-medium">Nome</th>
                      <th className="px-6 py-3 text-left font-medium">Módulo</th>
                      <th className="px-6 py-3 text-left font-medium">Recurso</th>
                      <th className="px-6 py-3 text-left font-medium">Ação</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((p) => {
                      const checked = selectedCodes.has(p.code);
                      return (
                      <tr
                        key={p.id}
                        className="border-b border-border/40 hover:bg-muted/30 cursor-pointer"
                        onClick={() => toggle(p.code)}
                      >
                        <td className="px-6 py-3 whitespace-nowrap">
                          <div
                            className={
                              checked
                                ? "h-7 px-3 rounded-full bg-primary/12 text-primary text-xs font-semibold inline-grid place-items-center"
                                : "h-7 px-3 rounded-full bg-muted text-muted-foreground text-xs font-medium inline-grid place-items-center"
                            }
                          >
                            {checked ? "Ativa" : "Inativa"}
                          </div>
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap">
                          <div className="font-medium text-foreground">{p.code}</div>
                          {p.description ? (
                            <div className="text-[12px] text-muted-foreground truncate">{p.description}</div>
                          ) : null}
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.displayName ?? "—"}</td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.module ?? "—"}</td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.resource ?? "—"}</td>
                        <td className="px-6 py-3 whitespace-nowrap">{p.action ?? "—"}</td>
                      </tr>
                    );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}
    </RegistryPageLayout>
  );
}
