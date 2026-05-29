"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { can } from "@/features/registry/security/policyEngine";
import { useMigrationActions, useMigrationJobs, useMigrationTemplates, useTenantBranches, useTenants } from "@/features/admin/dataMigrations/hooks";

export default function AdminMigracoesPage() {
  const auth = useMockAuthContext();
  const router = useRouter();

  const access = useMemo(() => can(auth, "admin.data_migration.manage"), [auth]);

  useEffect(() => {
    if (access.allowed) return;
    const t = window.setTimeout(() => router.replace("/dashboard"), 2000);
    return () => window.clearTimeout(t);
  }, [access.allowed, router]);

  const jobs = useMigrationJobs({ pageSize: 50 }, { enabled: access.allowed });
  const templates = useMigrationTemplates({}, { enabled: access.allowed });
  const actions = useMigrationActions();

  const [tenantQuery, setTenantQuery] = useState("");
  const tenants = useTenants({ q: tenantQuery.trim() ? tenantQuery.trim() : undefined, pageSize: 50 }, { enabled: access.allowed });

  const [targetTenantId, setTargetTenantId] = useState<string>("");
  const branches = useTenantBranches(targetTenantId || null, { enabled: access.allowed && Boolean(targetTenantId) });

  const [targetBranchId, setTargetBranchId] = useState<string>("");
  const [title, setTitle] = useState<string>("");

  const loading = jobs.loading || tenants.loading || branches.loading;
  const fetching = jobs.fetching || tenants.fetching || branches.fetching;

  async function create() {
    try {
      if (!targetTenantId) {
        toast.error("Selecione o tenant destino");
        return;
      }
      if (!targetBranchId) {
        toast.error("Selecione a filial destino");
        return;
      }

      const res = await actions.createJob.mutateAsync({
        targetTenantId,
        targetBranchId,
        title: title.trim() ? title.trim() : undefined
      });

      const id = (res as any)?.data?.id ?? (res as any)?.data?.Id ?? (res as any)?.id;
      toast.success("Job criado");
      if (id) router.push(`/administracao/migracoes/${encodeURIComponent(String(id))}`);
      else await jobs.reload();
    } catch (e: any) {
      toast.error("Falha ao criar job", { description: e?.message ?? "Erro" });
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Migrações"
          subtitle="Módulo técnico de migração de dados (CSV)."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Migrações" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">Acesso restrito: {access.reason ?? "sem permissão"}.</div>
      ) : (
        <div className="space-y-4">
          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">Templates</div>
            </div>

            {templates.loading ? (
              <div className="p-6 space-y-3">
                {Array.from({ length: 3 }).map((_, i) => (
                  <Skeleton key={i} className="h-10 w-full rounded-xl" />
                ))}
              </div>
            ) : templates.error ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Não foi possível carregar</div>
                <div className="mt-1 text-sm text-muted-foreground">{templates.error?.message ?? "Erro"}.</div>
              </div>
            ) : (templates.data?.items ?? []).length === 0 ? (
              <div className="p-6 text-sm text-muted-foreground">Nenhum template cadastrado.</div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Sistema antigo</th>
                      <th className="px-6 py-3 text-left font-medium">Nome</th>
                      <th className="px-6 py-3 text-left font-medium">Id</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(templates.data?.items ?? []).map((t: any) => (
                      <tr key={t.id} className="border-b border-border/40 hover:bg-muted/30">
                        <td className="px-6 py-3 whitespace-nowrap text-muted-foreground">{t.sourceSystemName}</td>
                        <td className="px-6 py-3">
                          <div className="font-medium text-foreground">{t.name}</div>
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap text-muted-foreground">{t.id}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="card-premium rounded-[18px] p-5">
            <div className="flex flex-wrap items-end gap-3">
              <div className="w-full lg:w-[340px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Tenant destino</div>
                <div className="mt-2 space-y-2">
                  <Input value={tenantQuery} onChange={(e) => setTenantQuery(e.target.value)} placeholder="Buscar tenant..." className="h-9 rounded-xl" />
                  <select
                    className="h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                    value={targetTenantId}
                    onChange={(e) => {
                      setTargetTenantId(e.target.value);
                      setTargetBranchId("");
                    }}
                    disabled={loading || fetching}
                  >
                    <option value="">Selecione...</option>
                    {(tenants.data?.items ?? []).map((t: any) => (
                      <option key={t.id} value={t.id}>
                        {t.name}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="w-full lg:w-[340px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Filial destino</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={targetBranchId}
                  onChange={(e) => setTargetBranchId(e.target.value)}
                  disabled={!targetTenantId || loading || fetching}
                >
                  <option value="">Selecione...</option>
                  {((branches.data as any)?.items ?? []).map((b: any) => (
                    <option key={b.id} value={b.id}>
                      {b.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="w-full lg:w-[340px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Título (opcional)</div>
                <Input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Ex.: Migração Loja X" className="mt-2 h-9 rounded-xl" />
              </div>

              <div className="ml-auto flex items-center gap-2">
                <Button variant="outline" className="rounded-full" onClick={() => jobs.reload()} disabled={fetching}>
                  Atualizar
                </Button>
                <Button variant="outline" className="rounded-full" onClick={() => templates.reload()} disabled={templates.fetching}>
                  Atualizar templates
                </Button>
                <Button className="rounded-full" onClick={create} disabled={actions.createJob.isPending || fetching}>
                  {actions.createJob.isPending ? "Criando..." : "Criar job"}
                </Button>
              </div>
            </div>
          </div>

          <div className="card-premium rounded-[18px] overflow-hidden">
            <div className="border-b border-border/60 px-6 py-4">
              <div className="text-[13px] text-muted-foreground">Jobs recentes</div>
            </div>

            {jobs.loading ? (
              <div className="p-6 space-y-3">
                {Array.from({ length: 6 }).map((_, i) => (
                  <Skeleton key={i} className="h-10 w-full rounded-xl" />
                ))}
              </div>
            ) : jobs.error ? (
              <div className="p-6">
                <div className="text-sm font-medium text-foreground">Não foi possível carregar</div>
                <div className="mt-1 text-sm text-muted-foreground">{jobs.error?.message ?? "Erro"}.</div>
              </div>
            ) : (jobs.data?.items ?? []).length === 0 ? (
              <div className="p-6 text-sm text-muted-foreground">Nenhum job encontrado.</div>
            ) : (
              <div className="overflow-auto">
                <table className="w-full text-sm">
                  <thead className="text-[12px] text-muted-foreground">
                    <tr className="border-b border-border/60">
                      <th className="px-6 py-3 text-left font-medium">Título</th>
                      <th className="px-6 py-3 text-left font-medium">Status</th>
                      <th className="px-6 py-3 text-left font-medium">Tenant</th>
                      <th className="px-6 py-3 text-left font-medium">Filial</th>
                      <th className="px-6 py-3 text-left font-medium">Criado em</th>
                      <th className="px-6 py-3 text-left font-medium"></th>
                    </tr>
                  </thead>
                  <tbody>
                    {(jobs.data?.items ?? []).map((j: any) => (
                      <tr key={j.id} className="border-b border-border/40 hover:bg-muted/30">
                        <td className="px-6 py-3">
                          <div className="font-medium text-foreground">{j.title ?? "—"}</div>
                          <div className="text-[12px] text-muted-foreground">{j.id}</div>
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap">
                          <span className="inline-flex h-7 items-center rounded-full bg-muted px-3 text-xs font-medium text-muted-foreground">{j.status}</span>
                        </td>
                        <td className="px-6 py-3 whitespace-nowrap text-muted-foreground">{j.targetTenantId}</td>
                        <td className="px-6 py-3 whitespace-nowrap text-muted-foreground">{j.targetBranchId}</td>
                        <td className="px-6 py-3 whitespace-nowrap text-muted-foreground">{String(j.createdAt ?? "").slice(0, 19).replace("T", " ")}</td>
                        <td className="px-6 py-3 whitespace-nowrap text-right">
                          <Button
                            variant="outline"
                            className="rounded-full"
                            onClick={() => router.push(`/administracao/migracoes/${encodeURIComponent(String(j.id))}`)}
                          >
                            Abrir
                          </Button>
                        </td>
                      </tr>
                    ))}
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
