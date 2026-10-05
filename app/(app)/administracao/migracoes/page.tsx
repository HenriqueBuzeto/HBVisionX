"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import {
  Layers,
  Database,
  CheckCircle,
  AlertTriangle,
  History,
  FileText,
  Activity,
  Plus,
  ArrowRight,
  TrendingUp,
  Clock,
  RefreshCw,
  FolderOpen,
  Trash2
} from "lucide-react";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { useMigrationActions, useMigrationJobs, useMigrationTemplates, useTenantBranches, useTenants } from "@/features/admin/dataMigrations/hooks";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminMigracoesPage() {
  return (
    <RouteGuard permission="admin.access">
      <AdminMigracoesContent />
    </RouteGuard>
  );
}

function AdminMigracoesContent() {
  const router = useRouter();

  const jobs = useMigrationJobs({ pageSize: 50 });
  const templates = useMigrationTemplates({});
  const actions = useMigrationActions();

  const [tenantQuery, setTenantQuery] = useState("");
  const tenants = useTenants({ q: tenantQuery.trim() ? tenantQuery.trim() : undefined, pageSize: 50 });

  const [targetTenantId, setTargetTenantId] = useState<string>("");
  const branches = useTenantBranches(targetTenantId || null, { enabled: Boolean(targetTenantId) });

  const [targetBranchId, setTargetBranchId] = useState<string>("");
  const [title, setTitle] = useState<string>("");
  const [jobToDelete, setJobToDelete] = useState<string | null>(null);

  // Pre-select real tenant and branch when data loads
  useEffect(() => {
    const rawData = tenants.data;
    const items = (Array.isArray(rawData) ? rawData : (rawData as any)?.items ?? []) as any[];
    if (items.length > 0 && !targetTenantId) {
      setTargetTenantId(items[0].id);
    }
  }, [tenants.data, targetTenantId]);

  useEffect(() => {
    const items = ((branches.data as any)?.items ?? []) as any[];
    if (items.length > 0 && !targetBranchId) {
      setTargetBranchId(items[0].id);
    }
  }, [branches.data, targetBranchId]);

  const loading = jobs.loading || tenants.loading || branches.loading;
  const fetching = jobs.fetching || tenants.fetching || branches.fetching;

  async function create() {
    try {
      if (!targetTenantId) {
        toast.error("Selecione o tenant de destino");
        return;
      }
      if (!targetBranchId) {
        toast.error("Selecione a filial de destino");
        return;
      }

      const res = await actions.createJob.mutateAsync({
        targetTenantId,
        targetBranchId,
        title: title.trim() ? title.trim() : undefined
      });

      const id = (res as any)?.data?.id ?? (res as any)?.data?.Id ?? (res as any)?.id;
      toast.success("Job de migração criado com sucesso!");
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
          title="Enterprise Migration Center"
          subtitle="Consola executiva de governança e carga de dados legados."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Migrações" }]}
        />
      }
    >
      <div className="space-y-6 text-slate-800">
          


          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
               {/* JOB CREATION PANEL */}
            <div className="bg-white border border-slate-200 p-5 rounded-2xl space-y-4 lg:col-span-1 shadow-sm">
              <div className="text-sm font-bold text-slate-800 flex items-center gap-2">
                <Plus className="w-4 h-4 text-orange-500" /> Nova Carga de Migração
              </div>
              <div className="space-y-3">
                <div className="space-y-1">
                  <label className="text-[10px] font-bold uppercase tracking-wider text-slate-500">Tenant Destino</label>
                  <select
                    className="mt-1 h-9 w-full rounded-lg border border-slate-200 bg-slate-50 px-3 text-sm outline-none text-slate-800 focus:bg-white font-bold"
                    value={targetTenantId}
                    onChange={(e) => {
                      setTargetTenantId(e.target.value);
                      setTargetBranchId("");
                    }}
                    disabled={loading || fetching}
                  >
                    <option value="">Selecione...</option>
                    {(Array.isArray(tenants.data) ? tenants.data : (tenants.data as any)?.items ?? []).map((t: any) => (
                      <option key={t.id} value={t.id}>
                        {t.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-[10px] font-bold uppercase tracking-wider text-slate-500">Filial Destino</label>
                  <select
                    className="h-9 w-full rounded-lg border border-slate-200 bg-slate-50 px-3 text-sm outline-none text-slate-800 focus:bg-white font-bold"
                    value={targetBranchId}
                    onChange={(e) => setTargetBranchId(e.target.value)}
                    disabled={!targetTenantId || loading || fetching}
                  >
                    <option value="">Selecione...</option>
                    {((branches.data as any)?.items ?? []).map((b: any) => (
                      <option key={b.id} value={b.id}>
                        {b.name} (ID: {b.id.substring(0, 8)}...)
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-[10px] font-bold uppercase tracking-wider text-slate-500">Título da Carga</label>
                  <Input value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Ex.: Migração de Clientes" className="h-9 rounded-lg bg-slate-50 border-slate-200 text-slate-800 focus:bg-white font-semibold" />
                </div>

                <Button className="w-full bg-orange-500 hover:bg-orange-600 text-white rounded-lg font-bold" onClick={create} disabled={actions.createJob.isPending || fetching}>
                  {actions.createJob.isPending ? "Criando..." : "Criar Novo Job"}
                </Button>
              </div>
            </div>

            {/* RECENT JOBS */}
            <div className="bg-white border border-slate-200 p-5 rounded-2xl lg:col-span-2 space-y-4 shadow-sm">
              <div className="flex items-center justify-between">
                <div className="text-sm font-bold text-slate-800 flex items-center gap-2">
                  <FolderOpen className="w-4 h-4 text-orange-500" /> Jobs Recentes
                </div>
                <div className="flex items-center gap-2">
                  <Button variant="ghost" onClick={() => jobs.reload()} className="p-1 h-7 text-slate-500 hover:text-slate-800 hover:bg-slate-100">
                    <RefreshCw className="w-3.5 h-3.5" />
                  </Button>
                </div>
              </div>

              {jobs.loading ? (
                <div className="space-y-2">
                  <Skeleton className="h-10 w-full rounded-lg" />
                  <Skeleton className="h-10 w-full rounded-lg" />
                  <Skeleton className="h-10 w-full rounded-lg" />
                </div>
              ) : (jobs.data?.items ?? []).length === 0 ? (
                <div className="text-xs text-slate-500 text-center py-6">Nenhum job de migração em andamento.</div>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-xs">
                    <thead className="text-[10px] font-bold uppercase tracking-wider text-slate-500 border-b border-slate-100">
                      <tr>
                        <th className="py-2.5 text-left">Título / ID</th>
                        <th className="py-2.5 text-left">Status</th>
                        <th className="py-2.5 text-left">Tenant</th>
                        <th className="py-2.5 text-left">Filial</th>
                        <th className="py-2.5 text-right w-44">Ações</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {(jobs.data?.items ?? []).map((j: any) => {
                        const tenantItems = (Array.isArray(tenants.data) ? tenants.data : (tenants.data as any)?.items ?? []) as any[];
                        const tenantObj = tenantItems.find((t: any) => t.id === j.targetTenantId);
                        const tenantLabelName = tenantObj ? tenantObj.name : "Empresa não encontrada";
                        const tenantLabelCnpj = tenantObj?.cnpjRoot ? tenantObj.cnpjRoot : "N/A";

                        const branchObj = ((branches.data as any)?.items ?? []).find((b: any) => b.id === j.targetBranchId);
                        const branchLabelName = branchObj ? branchObj.name : "Filial não encontrada";

                        return (
                          <tr key={j.id} className="hover:bg-slate-50/70">
                            <td className="py-3">
                              <div className="font-semibold text-slate-900">{j.title ?? "Carga de Dados Legados"}</div>
                              <div className="font-mono text-[10px] text-slate-500">{j.id}</div>
                            </td>
                            <td className="py-3">
                              <span className="inline-flex items-center px-2 py-0.5 rounded text-[10px] font-medium bg-orange-50 text-orange-600 border border-orange-100 font-mono">
                                {j.status}
                              </span>
                            </td>
                            <td className="py-3">
                              <div className="font-semibold text-slate-800">{tenantLabelName}</div>
                              <div className="text-[10px] text-slate-500 font-mono">CNPJ: {tenantLabelCnpj}</div>
                              <div className="text-[9px] text-slate-400 font-mono">ID: {j.targetTenantId.substring(0, 8)}...</div>
                            </td>
                            <td className="py-3">
                              <div className="font-semibold text-slate-700">{branchLabelName}</div>
                              <div className="text-[9px] text-slate-400 font-mono">ID: {j.targetBranchId.substring(0, 8)}...</div>
                            </td>
                            <td className="py-3 text-right">
                              <div className="flex justify-end gap-2">
                                <Button
                                  onClick={() => router.push(`/administracao/migracoes/${encodeURIComponent(String(j.id))}`)}
                                  className="bg-orange-500 hover:bg-orange-600 text-white rounded-lg h-7 px-3 text-[11px] font-bold"
                                >
                                  Abrir
                                </Button>
                                <Button
                                  onClick={() => setJobToDelete(j.id)}
                                  className="bg-red-50 hover:bg-red-100 text-red-600 border border-red-200 rounded-lg h-7 px-2 text-[11px] font-bold"
                                >
                                  <Trash2 className="w-3.5 h-3.5" />
                                </Button>
                              </div>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

          </div>
          
        {jobToDelete && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 backdrop-blur-sm">
            <div className="bg-white border border-slate-200 rounded-2xl max-w-md w-full p-6 shadow-xl space-y-4 animate-in fade-in zoom-in duration-200">
              <div className="flex items-center gap-3 text-red-600">
                <div className="bg-red-50 p-2 rounded-full">
                  <Trash2 className="w-6 h-6" />
                </div>
                <h3 className="text-base font-bold text-slate-800">Excluir Job de Migração</h3>
              </div>
              
              <p className="text-sm text-slate-600">
                Deseja realmente apagar este job de migração e limpar seu banco temporário?
                <span className="block mt-2 font-semibold text-red-600 font-mono text-[11px] bg-red-50/50 border border-red-100 p-3 rounded-xl leading-relaxed">
                  Atenção: Esta ação é irreversível e excluirá definitivamente o banco de dados temporário criado no PostgreSQL.
                </span>
              </p>

              <div className="flex items-center justify-end gap-2.5 pt-2">
                <Button
                  variant="ghost"
                  onClick={() => setJobToDelete(null)}
                  className="bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-xl px-4 h-9 font-bold text-xs"
                >
                  Cancelar
                </Button>
                <Button
                  onClick={async () => {
                    try {
                      await actions.deleteJob.mutateAsync({ jobId: jobToDelete });
                      toast.success("Job excluído com sucesso!");
                      setJobToDelete(null);
                      jobs.reload();
                    } catch (e: any) {
                      toast.error("Falha ao apagar job");
                    }
                  }}
                  disabled={actions.deleteJob.isPending}
                  className="bg-red-600 hover:bg-red-700 text-white rounded-xl px-4 h-9 font-bold text-xs"
                >
                  {actions.deleteJob.isPending ? "Excluindo..." : "Confirmar Exclusão"}
                </Button>
              </div>
            </div>
          </div>
        )}
      </div>
    </RegistryPageLayout>
  );
}
