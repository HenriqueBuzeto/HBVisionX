"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { toast } from "sonner";
import { useGroups, useUserActions, useUsers } from "@/features/admin/rbac/hooks";

type Profile = {
  id: string;
  status: string;
  isSystem: boolean;
  name: string;
};

type UserItem = {
  id: string;
  email: string;
  firstName?: string | null;
  lastName?: string | null;
  status?: string | null;
  createdAt?: string | null;
};

type OverrideMode = "allow" | "deny" | "read_only" | "approval_required" | "limited";

function isOverrideMode(value: string): value is OverrideMode {
  return (
    value === "allow" ||
    value === "deny" ||
    value === "read_only" ||
    value === "approval_required" ||
    value === "limited"
  );
}

export default function AdminUsuariosPerfisPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => can(auth, "admin.users.manage"), [auth]);

  const [query, setQuery] = useState("");
  const [openCreate, setOpenCreate] = useState(false);
  const [creating, setCreating] = useState(false);
  const [openOverride, setOpenOverride] = useState(false);
  const [overrideSaving, setOverrideSaving] = useState(false);
  const [overrideUserId, setOverrideUserId] = useState("");
  const [overridePerm, setOverridePerm] = useState("");
  const [overrideMode, setOverrideMode] = useState<OverrideMode>("allow");

  const [form, setForm] = useState({
    email: "",
    firstName: "",
    lastName: "",
    password: "",
    profileIds: [] as string[]
  });

  const users = useUsers({ q: query.trim() ? query.trim() : undefined, pageSize: 200 }, { enabled: access.allowed });
  const groups = useGroups({ pageSize: 200 }, { enabled: access.allowed });
  const actions = useUserActions();

  const loading = users.loading || groups.loading;
  const fetching = (users as any).fetching || (groups as any).fetching;
  const items = (users.data?.items ?? []) as unknown as UserItem[];
  const profiles = ((groups.data?.items ?? []) as unknown as Profile[]).filter((p) => p.status === "active");

  const errorMessage = useMemo(() => {
    return users.error?.message ?? groups.error?.message ?? null;
  }, [users.error, groups.error]);

  const lastErrorMessageRef = useRef<string | null>(null);

  useEffect(() => {
    if (!access.allowed) return;
    if (!errorMessage) return;
    if (lastErrorMessageRef.current === errorMessage) return;
    lastErrorMessageRef.current = errorMessage;
    toast.error("Falha ao carregar", { description: errorMessage });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [access.allowed, errorMessage]);

  function toggleProfile(profileId: string) {
    setForm((prev) => {
      const exists = prev.profileIds.includes(profileId);
      const next = exists ? prev.profileIds.filter((id) => id !== profileId) : prev.profileIds.concat([profileId]);
      return { ...prev, profileIds: next };
    });
  }

  async function createUser() {
    setCreating(true);
    try {
      await actions.create({
        email: form.email,
        firstName: form.firstName,
        lastName: form.lastName,
        password: form.password,
        profileIds: form.profileIds
      });
      toast.success("Usuário criado");
      setOpenCreate(false);
      setForm({ email: "", firstName: "", lastName: "", password: "", profileIds: [] });
    } catch (e: any) {
      toast.error("Falha ao criar usuário", { description: e?.message ?? "Erro" });
    } finally {
      setCreating(false);
    }
  }

  async function saveOverride() {
    const userId = overrideUserId.trim();
    const permissionCode = overridePerm.trim();
    if (!userId || !permissionCode) return;

    setOverrideSaving(true);
    try {
      await actions.saveOverride({
        userId,
        permissionCode,
        accessMode: overrideMode
      });
      toast.success("Exceção salva");
      setOpenOverride(false);
      setOverrideUserId("");
      setOverridePerm("");
      setOverrideMode("allow");
    } catch (e: any) {
      toast.error("Falha ao salvar exceção", { description: e?.message ?? "Erro" });
    } finally {
      setOverrideSaving(false);
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Usuários"
          subtitle="Gerencie usuários, grupos e exceções (overrides) diretamente no RBAC do backend."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Usuários" }]}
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
              <div className="w-full sm:w-[420px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Buscar</div>
                <Input
                  value={query}
                  onChange={(e) => setQuery(e.target.value)}
                  placeholder="Email, nome, username..."
                  className="mt-2 h-9 rounded-xl"
                />
              </div>
              <div className="ml-auto flex gap-2 justify-end">
                <div className="hidden md:flex items-center gap-2 text-xs text-muted-foreground mr-2">
                  <span>Total: {items.length}</span>
                  {!loading && fetching ? <span>· Atualizando...</span> : null}
                </div>
                <Button
                  variant="outline"
                  className="rounded-full"
                  onClick={() => Promise.all([users.reload(), groups.reload()])}
                  disabled={loading || fetching}
                >
                  Atualizar
                </Button>
                <Button variant="outline" className="rounded-full" onClick={() => setOpenOverride(true)}>
                  Nova exceção
                </Button>
                <Button className="rounded-full" onClick={() => setOpenCreate(true)}>
                  Novo usuário
                </Button>
              </div>
            </div>
          </div>

          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">
                Usuários do tenant atual. Para overrides, use a ação “Nova exceção”.
              </div>
            </div>

            {loading ? (
              <div className="p-6 space-y-3">
                {Array.from({ length: 10 }).map((_, i) => (
                  <Skeleton key={i} className="h-10 w-full rounded-xl" />
                ))}
              </div>
            ) : errorMessage ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Não foi possível carregar</div>
                <div className="mt-1 text-sm text-muted-foreground">{errorMessage}.</div>
                <div className="mt-4 flex flex-wrap gap-2">
                  <Button
                    variant="outline"
                    className="rounded-full"
                    onClick={() => Promise.all([users.reload(), groups.reload()])}
                    disabled={fetching}
                  >
                    Tentar novamente
                  </Button>
                  <Button variant="outline" className="rounded-full" onClick={() => setQuery("")} disabled={fetching || !query}>
                    Limpar busca
                  </Button>
                </div>
              </div>
            ) : items.length === 0 ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Nenhum usuário encontrado</div>
                <div className="mt-1 text-sm text-muted-foreground">
                  {query.trim() ? "Tente ajustar sua busca ou limpar o filtro." : "Ainda não há usuários cadastrados neste tenant."}
                </div>
                <div className="mt-4 flex flex-wrap gap-2">
                  <Button variant="outline" className="rounded-full" onClick={() => setQuery("")} disabled={!query}>
                    Limpar busca
                  </Button>
                  <Button className="rounded-full" onClick={() => setOpenCreate(true)}>
                    Novo usuário
                  </Button>
                </div>
              </div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Usuário</th>
                      <th className="px-6 py-3 text-left font-medium">Status</th>
                      <th className="px-6 py-3 text-left font-medium">Criado</th>
                      <th className="px-6 py-3 text-left font-medium">Id</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((u) => (
                      <tr key={u.id} className="border-b border-border/40 hover:bg-muted/30">
                        <td className="px-6 py-3">
                          <div className="font-medium text-foreground">
                            {(u.firstName || u.lastName) ? `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim() : u.email}
                          </div>
                          <div className="text-[12px] text-muted-foreground truncate">{u.email}</div>
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap">{u.status ?? "—"}</td>
                        <td className="px-6 py-3 whitespace-nowrap">
                          {u.createdAt ? new Date(u.createdAt).toLocaleString("pt-BR") : "—"}
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap font-mono text-[12px] text-muted-foreground">{u.id}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <Dialog open={openCreate} onOpenChange={setOpenCreate}>
            <DialogContent className="sm:max-w-2xl">
              <DialogHeader>
                <DialogTitle>Novo usuário</DialogTitle>
                <DialogDescription>Crie um usuário e já vincule grupos.</DialogDescription>
              </DialogHeader>

              <div className="grid gap-3 sm:grid-cols-2">
                <div className="sm:col-span-2">
                  <div className="text-xs font-semibold text-muted-foreground">Email</div>
                  <Input className="mt-2" value={form.email} onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))} />
                </div>
                <div>
                  <div className="text-xs font-semibold text-muted-foreground">Nome</div>
                  <Input className="mt-2" value={form.firstName} onChange={(e) => setForm((p) => ({ ...p, firstName: e.target.value }))} />
                </div>
                <div>
                  <div className="text-xs font-semibold text-muted-foreground">Sobrenome</div>
                  <Input className="mt-2" value={form.lastName} onChange={(e) => setForm((p) => ({ ...p, lastName: e.target.value }))} />
                </div>
                <div className="sm:col-span-2">
                  <div className="text-xs font-semibold text-muted-foreground">Senha</div>
                  <Input
                    className="mt-2"
                    type="password"
                    value={form.password}
                    onChange={(e) => setForm((p) => ({ ...p, password: e.target.value }))}
                  />
                </div>
              </div>

              <div className="rounded-2xl border border-border/60 bg-card/40 overflow-hidden">
                <div className="border-b border-border/60 px-4 py-3">
                  <div className="font-semibold text-foreground">Grupos</div>
                  <div className="text-xs text-muted-foreground">Selecione 0..N grupos.</div>
                </div>
                <div className="divide-y divide-border/40">
                  {profiles.length === 0 ? (
                    <div className="px-4 py-4 text-sm text-muted-foreground">
                      Nenhum grupo ativo disponível.
                    </div>
                  ) : null}
                  {profiles.map((p) => {
                    const checked = form.profileIds.includes(p.id);
                    return (
                      <button
                        key={p.id}
                        type="button"
                        onClick={() => toggleProfile(p.id)}
                        className="w-full text-left px-4 py-3 hover:bg-muted/25 transition-colors"
                      >
                        <div className="flex items-center justify-between gap-3">
                          <div className="min-w-0">
                            <div className="font-medium text-foreground truncate">{p.name}</div>
                            <div className="text-xs text-muted-foreground truncate">{p.isSystem ? "Sistema" : "Custom"} · {p.id}</div>
                          </div>
                          <div
                            className={
                              checked
                                ? "h-7 px-3 rounded-full bg-primary/12 text-primary text-xs font-semibold grid place-items-center"
                                : "h-7 px-3 rounded-full bg-muted text-muted-foreground text-xs font-medium grid place-items-center"
                            }
                          >
                            {checked ? "Vinculado" : "—"}
                          </div>
                        </div>
                      </button>
                    );
                  })}
                </div>
              </div>

              <DialogFooter>
                <Button variant="outline" onClick={() => setOpenCreate(false)} disabled={creating}>
                  Cancelar
                </Button>
                <Button onClick={createUser} disabled={creating}>
                  {creating ? "Criando..." : "Criar"}
                </Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>

          <Dialog open={openOverride} onOpenChange={setOpenOverride}>
            <DialogContent className="sm:max-w-lg">
              <DialogHeader>
                <DialogTitle>Exceção de permissão (override)</DialogTitle>
                <DialogDescription>Aplica allow/deny/read_only/approval_required/limited por usuário.</DialogDescription>
              </DialogHeader>

              <div className="grid gap-3">
                <div>
                  <div className="text-xs font-semibold text-muted-foreground">UserId</div>
                  <Input className="mt-2" value={overrideUserId} onChange={(e) => setOverrideUserId(e.target.value)} placeholder="GUID do usuário" />
                </div>
                <div>
                  <div className="text-xs font-semibold text-muted-foreground">Permission Code</div>
                  <Input className="mt-2" value={overridePerm} onChange={(e) => setOverridePerm(e.target.value)} placeholder="admin.users.manage" />
                </div>
                <div>
                  <div className="text-xs font-semibold text-muted-foreground">Modo</div>
                  <Input
                    className="mt-2"
                    value={overrideMode}
                    onChange={(e) => {
                      const next = e.target.value;
                      if (isOverrideMode(next)) setOverrideMode(next);
                    }}
                    placeholder="allow | deny | read_only | approval_required | limited"
                  />
                </div>
              </div>

              <DialogFooter>
                <Button variant="outline" onClick={() => setOpenOverride(false)} disabled={overrideSaving}>
                  Cancelar
                </Button>
                <Button onClick={saveOverride} disabled={overrideSaving}>
                  {overrideSaving ? "Salvando..." : "Salvar"}
                </Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>
        </div>
      )}
    </RegistryPageLayout>
  );
}
