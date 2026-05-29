"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { can } from "@/features/registry/security/policyEngine";
import {
  useBatchFilters,
  useBatchRows,
  useJobBatches,
  useJobSources,
  useJobTableMappings,
  useMigrationActions,
  useMigrationJob,
  useMigrationTemplates,
  useSourceTables
} from "@/features/admin/dataMigrations/hooks";

function prettifyJson(input: any) {
  try {
    return JSON.stringify(input, null, 2);
  } catch {
    return String(input ?? "");
  }
}

function storageKey(jobId: string) {
  return `admin.dataMigrations.jobWizard.${jobId}`;
}

type WizardState = {
  selectedSourceId?: string;
  selectedTableMappingId?: string;
  selectedBatchId?: string;
  currentStep?: number;
};

export default function AdminMigracoesJobPage() {
  const auth = useMockAuthContext();
  const router = useRouter();
  const access = useMemo(() => can(auth, "admin.data_migration.manage"), [auth]);

  useEffect(() => {
    if (access.allowed) return;
    const t = window.setTimeout(() => router.replace("/dashboard"), 2000);
    return () => window.clearTimeout(t);
  }, [access.allowed, router]);

  const params = useParams<{ jobId: string }>();
  const jobId = String(params?.jobId ?? "");

  const [activeSourceId, setActiveSourceId] = useState<string>("");
  const [activeTableMappingId, setActiveTableMappingId] = useState<string>("");
  const [activeBatchId, setActiveBatchId] = useState<string>("");
  const [currentStep, setCurrentStep] = useState<number>(1);

  const [selectedTemplateId, setSelectedTemplateId] = useState<string>("");
  const [overwriteMappingsOnApply, setOverwriteMappingsOnApply] = useState<boolean>(false);
  const [saveTemplateMode, setSaveTemplateMode] = useState<"create" | "update">("create");
  const [saveTemplateTargetId, setSaveTemplateTargetId] = useState<string>("");
  const [saveTemplateName, setSaveTemplateName] = useState<string>("");
  const [saveTemplateSourceSystemName, setSaveTemplateSourceSystemName] = useState<string>("");

  const job = useMigrationJob(jobId, { enabled: access.allowed });
  const sources = useJobSources(jobId, { enabled: access.allowed });
  const mappings = useJobTableMappings(jobId, { enabled: access.allowed });
  const batches = useJobBatches(jobId, { enabled: access.allowed });
  const sourceTables = useSourceTables(activeSourceId || null, { enabled: access.allowed && Boolean(activeSourceId) });
  const templates = useMigrationTemplates({}, { enabled: access.allowed });

  const actions = useMigrationActions();

  const [file, setFile] = useState<File | null>(null);

  const [rowsStatus, setRowsStatus] = useState<string>("");
  const [rowsSeverity, setRowsSeverity] = useState<string>("");
  const [rowsCode, setRowsCode] = useState<string>("");
  const [rowsSearch, setRowsSearch] = useState<string>("");
  const [rowsPage, setRowsPage] = useState<number>(1);
  const [rowsPageSize, setRowsPageSize] = useState<number>(50);

  const batchFilters = useBatchFilters(jobId, activeBatchId || null, { enabled: access.allowed && Boolean(activeBatchId) });
  const batchRows = useBatchRows(
    jobId,
    activeBatchId || null,
    {
      status: rowsStatus || undefined,
      severity: rowsSeverity || undefined,
      code: rowsCode || undefined,
      search: rowsSearch.trim() ? rowsSearch.trim() : undefined,
      page: rowsPage,
      pageSize: rowsPageSize
    },
    { enabled: access.allowed && Boolean(activeBatchId) }
  );

  useEffect(() => {
    if (!jobId) return;
    if (typeof window === "undefined") return;

    try {
      const raw = window.localStorage.getItem(storageKey(jobId));
      if (!raw) return;
      const parsed = JSON.parse(raw) as WizardState;

      if (typeof parsed.selectedSourceId === "string") setActiveSourceId(parsed.selectedSourceId);
      if (typeof parsed.selectedTableMappingId === "string") setActiveTableMappingId(parsed.selectedTableMappingId);
      if (typeof parsed.selectedBatchId === "string") setActiveBatchId(parsed.selectedBatchId);
      if (typeof parsed.currentStep === "number" && Number.isFinite(parsed.currentStep)) setCurrentStep(Math.max(1, Math.min(9, Math.trunc(parsed.currentStep))));
    } catch {
      window.localStorage.removeItem(storageKey(jobId));
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [jobId]);

  useEffect(() => {
    if (!jobId) return;
    if (typeof window === "undefined") return;

    const next: WizardState = {
      selectedSourceId: activeSourceId || undefined,
      selectedTableMappingId: activeTableMappingId || undefined,
      selectedBatchId: activeBatchId || undefined,
      currentStep
    };

    try {
      window.localStorage.setItem(storageKey(jobId), JSON.stringify(next));
    } catch {
      // ignore
    }
  }, [jobId, activeSourceId, activeTableMappingId, activeBatchId, currentStep]);

  useEffect(() => {
    const items = (sources.data?.items ?? []) as any[];
    if (activeSourceId) {
      const exists = items.some((x) => String(x?.id) === String(activeSourceId));
      if (!exists) setActiveSourceId("");
      return;
    }

    const first = items[0];
    if (first?.id) setActiveSourceId(String(first.id));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sources.data?.items?.length]);

  useEffect(() => {
    const items = (mappings.data?.items ?? []) as any[];
    if (activeTableMappingId) {
      const exists = items.some((x) => String(x?.id) === String(activeTableMappingId));
      if (!exists) setActiveTableMappingId("");
      return;
    }

    const first = items[0];
    if (first?.id) setActiveTableMappingId(String(first.id));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mappings.data?.items?.length]);

  useEffect(() => {
    const items = (batches.data?.items ?? []) as any[];
    if (activeBatchId) {
      const exists = items.some((x) => String(x?.id) === String(activeBatchId));
      if (!exists) setActiveBatchId("");
      return;
    }

    const first = items[0];
    if (first?.id) setActiveBatchId(String(first.id));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [batches.data?.items?.length]);

  useEffect(() => {
    if (!activeSourceId) return;

    const tableIds = new Set<string>(((sourceTables.data as any)?.items ?? []).map((t: any) => String(t?.id)).filter(Boolean));
    if (tableIds.size === 0) return;

    if (activeTableMappingId) {
      const mapping = ((mappings.data as any)?.items ?? []).find((m: any) => String(m?.id) === String(activeTableMappingId));
      const sourceTableId = String(mapping?.migrationSourceTableId ?? "");

      if (!sourceTableId || !tableIds.has(sourceTableId)) {
        setActiveTableMappingId("");
        setActiveBatchId("");
        return;
      }
    }

    if (activeBatchId) {
      const batch = ((batches.data as any)?.items ?? []).find((b: any) => String(b?.id) === String(activeBatchId));
      const batchMappingId = String(batch?.migrationTableMappingId ?? "");
      if (!batchMappingId || (activeTableMappingId && batchMappingId !== String(activeTableMappingId))) {
        setActiveBatchId("");
      }
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    activeSourceId,
    activeTableMappingId,
    activeBatchId,
    sourceTables.data?.items?.length,
    mappings.data?.items?.length,
    batches.data?.items?.length
  ]);

  const loading = job.loading || sources.loading || mappings.loading || batches.loading;
  const fetching = job.fetching || sources.fetching || mappings.fetching || batches.fetching;

  async function doUpload() {
    try {
      if (!file) {
        toast.error("Selecione um arquivo CSV");
        return;
      }
      const data = await actions.uploadSource.mutateAsync({ jobId, file });
      const sourceId = String((data as any)?.id ?? (data as any)?.Id ?? "");
      if (sourceId) setActiveSourceId(sourceId);
      setCurrentStep(2);
      toast.success("Source enviado");
      await sources.reload();
    } catch (e: any) {
      toast.error("Falha no upload", { description: e?.message ?? "Erro" });
    }
  }

  async function doApplyTemplate() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      if (!selectedTemplateId) {
        toast.error("Selecione um template");
        return;
      }

      const res = await actions.applyTemplateToJob.mutateAsync({
        jobId,
        templateId: selectedTemplateId,
        sourceId: activeSourceId,
        overwriteExistingMappings: overwriteMappingsOnApply
      } as any);

      const createdTables = (res as any)?.data?.createdTableMappings ?? (res as any)?.createdTableMappings ?? 0;
      const createdCols = (res as any)?.data?.createdColumnMappings ?? (res as any)?.createdColumnMappings ?? 0;
      toast.success("Template aplicado", { description: `Tabelas: ${createdTables} · Colunas: ${createdCols}` });
      await mappings.reload();
    } catch (e: any) {
      toast.error("Falha ao aplicar template", { description: e?.message ?? "Erro" });
    }
  }

  async function doSaveAsTemplate() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      if (!saveTemplateName.trim()) {
        toast.error("Informe o nome do template");
        return;
      }
      if (!saveTemplateSourceSystemName.trim()) {
        toast.error("Informe o nome do sistema antigo");
        return;
      }
      if (saveTemplateMode === "update" && !saveTemplateTargetId) {
        toast.error("Selecione o template para atualizar");
        return;
      }

      const res = await actions.saveJobMappingsAsTemplate.mutateAsync({
        jobId,
        templateId: saveTemplateMode === "update" ? saveTemplateTargetId : null,
        sourceId: activeSourceId,
        name: saveTemplateName.trim(),
        sourceSystemName: saveTemplateSourceSystemName.trim()
      } as any);

      const templateId = (res as any)?.data?.templateId ?? (res as any)?.templateId;
      const createdNew = (res as any)?.data?.createdNew ?? (res as any)?.createdNew;
      toast.success(createdNew ? "Template criado" : "Template atualizado");
      await templates.reload();
      if (templateId) {
        setSelectedTemplateId(String(templateId));
        setSaveTemplateTargetId(String(templateId));
      }
    } catch (e: any) {
      toast.error("Falha ao salvar template", { description: e?.message ?? "Erro" });
    }
  }

  async function doDiscover() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      await actions.discover.mutateAsync({ sourceId: activeSourceId });
      setCurrentStep(3);
      toast.success("Discovery concluído");
      await sources.reload();
    } catch (e: any) {
      toast.error("Falha no discovery", { description: e?.message ?? "Erro" });
    }
  }

  async function doSuggestTables() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      await actions.suggestTables.mutateAsync({ jobId, sourceId: activeSourceId });
      setCurrentStep(4);
      toast.success("Sugestão de mapeamento de tabelas concluída");
      await mappings.reload();
    } catch (e: any) {
      toast.error("Falha ao sugerir tabelas", { description: e?.message ?? "Erro" });
    }
  }

  async function doSuggestColumns() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      await actions.suggestColumns.mutateAsync({ jobId, sourceId: activeSourceId });
      setCurrentStep(5);
      toast.success("Sugestão de mapeamento de colunas concluída");
      await mappings.reload();
    } catch (e: any) {
      toast.error("Falha ao sugerir colunas", { description: e?.message ?? "Erro" });
    }
  }

  async function doIngest() {
    try {
      if (!activeTableMappingId) {
        toast.error("Selecione um table mapping");
        return;
      }
      const res = await actions.ingest.mutateAsync({ jobId, tableMappingId: activeTableMappingId });
      const batchId = String((res as any)?.data?.batchId ?? (res as any)?.data?.BatchId ?? (res as any)?.batchId ?? "");
      if (batchId) setActiveBatchId(batchId);
      setCurrentStep(6);
      toast.success("Ingestão concluída");
      await batches.reload();
    } catch (e: any) {
      toast.error("Falha ao ingerir staging", { description: e?.message ?? "Erro" });
    }
  }

  async function doValidate() {
    try {
      if (!activeBatchId) {
        toast.error("Selecione um batch");
        return;
      }
      await actions.validate.mutateAsync({ jobId, batchId: activeBatchId });
      setCurrentStep(7);
      toast.success("Validação concluída");
      await Promise.all([batchRows.reload(), batchFilters.reload(), batches.reload()]);
    } catch (e: any) {
      toast.error("Falha ao validar", { description: e?.message ?? "Erro" });
    }
  }

  async function doImport() {
    try {
      if (!activeBatchId) {
        toast.error("Selecione um batch");
        return;
      }
      const res = await actions.importBatch.mutateAsync({ jobId, batchId: activeBatchId });
      const imported = (res as any)?.data?.imported ?? (res as any)?.data?.Imported;
      setCurrentStep(9);
      toast.success("Import concluído", { description: imported != null ? `Importados: ${imported}` : undefined });
      await Promise.all([batches.reload(), batchRows.reload(), batchFilters.reload(), job.reload()]);
    } catch (e: any) {
      toast.error("Falha no import", { description: e?.message ?? "Erro" });
    }
  }

  async function doRollback() {
    try {
      await actions.rollback.mutateAsync({ jobId });
      toast.success("Rollback concluído");
      await Promise.all([job.reload(), batches.reload(), batchRows.reload(), batchFilters.reload()]);
    } catch (e: any) {
      toast.error("Falha no rollback", { description: e?.message ?? "Erro" });
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Migrações"
          subtitle={jobId}
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Migrações", href: "/administracao/migracoes" }, { label: "Job" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">Acesso restrito: {access.reason ?? "sem permissão"}.</div>
      ) : loading ? (
        <div className="space-y-3">
          <Skeleton className="h-12 w-full rounded-xl" />
          <Skeleton className="h-12 w-full rounded-xl" />
          <Skeleton className="h-12 w-full rounded-xl" />
        </div>
      ) : (
        <div className="space-y-4">
          <div className="card-premium rounded-[18px] p-5">
            <div className="flex flex-wrap items-end gap-3">
              <div className="min-w-[220px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Etapa</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={String(currentStep)}
                  onChange={(e) => setCurrentStep(Math.max(1, Math.min(9, Math.trunc(Number(e.target.value) || 1))))}
                  disabled={fetching}
                >
                  <option value="1">1 · Upload</option>
                  <option value="2">2 · Discover</option>
                  <option value="3">3 · Sugestão tabelas</option>
                  <option value="4">4 · Sugestão colunas</option>
                  <option value="5">5 · Ingest staging</option>
                  <option value="6">6 · Validate</option>
                  <option value="7">7 · Prévia</option>
                  <option value="8">8 · Import</option>
                  <option value="9">9 · Rollback</option>
                </select>
              </div>

              <div className="min-w-[260px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Source</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={activeSourceId}
                  onChange={(e) => setActiveSourceId(e.target.value)}
                  disabled={fetching}
                >
                  <option value="">Selecione...</option>
                  {(sources.data?.items ?? []).map((s: any) => (
                    <option key={s.id} value={s.id}>
                      {s.fileName ?? s.id} · {s.status}
                    </option>
                  ))}
                </select>
              </div>

              <div className="min-w-[320px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Table mapping</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={activeTableMappingId}
                  onChange={(e) => setActiveTableMappingId(e.target.value)}
                  disabled={fetching}
                >
                  <option value="">Selecione...</option>
                  {(mappings.data?.items ?? []).map((m: any) => (
                    <option key={m.id} value={m.id}>
                      {m.targetTable} · {m.status} · conf {Number(m.confidence ?? 0).toFixed(2)}
                    </option>
                  ))}
                </select>
              </div>

              <div className="min-w-[320px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Batch</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={activeBatchId}
                  onChange={(e) => setActiveBatchId(e.target.value)}
                  disabled={fetching}
                >
                  <option value="">Selecione...</option>
                  {(batches.data?.items ?? []).map((b: any) => (
                    <option key={b.id} value={b.id}>
                      {b.id} · {b.status}
                    </option>
                  ))}
                </select>
              </div>

              <div className="ml-auto flex items-center gap-2">
                <Button variant="outline" className="rounded-full" onClick={() => Promise.all([job.reload(), sources.reload(), mappings.reload(), batches.reload()])} disabled={fetching}>
                  Atualizar
                </Button>
                <Button variant="outline" className="rounded-full" onClick={doRollback} disabled={actions.rollback.isPending || fetching}>
                  {actions.rollback.isPending ? "Rollback..." : "Rollback"}
                </Button>
              </div>
            </div>

            <div className="mt-4 flex flex-wrap items-end gap-3">
              <div className="min-w-[320px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Template</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={selectedTemplateId}
                  onChange={(e) => setSelectedTemplateId(e.target.value)}
                  disabled={fetching || templates.loading}
                >
                  <option value="">Selecione...</option>
                  {(templates.data?.items ?? []).map((t: any) => (
                    <option key={t.id} value={t.id}>
                      {t.sourceSystemName} · {t.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="flex items-center gap-2">
                <Button className="rounded-full" onClick={doApplyTemplate} disabled={actions.applyTemplateToJob?.isPending || fetching || !selectedTemplateId || !activeSourceId}>
                  {actions.applyTemplateToJob?.isPending ? "Aplicando..." : "Aplicar template"}
                </Button>
              </div>

              <label className="flex items-center gap-2 text-sm text-muted-foreground select-none">
                <input
                  type="checkbox"
                  className="h-4 w-4"
                  checked={overwriteMappingsOnApply}
                  onChange={(e) => setOverwriteMappingsOnApply(e.target.checked)}
                  disabled={fetching}
                />
                Sobrescrever mapeamentos existentes
              </label>

              <div className="min-w-[220px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Salvar como</div>
                <select
                  className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                  value={saveTemplateMode}
                  onChange={(e) => setSaveTemplateMode(e.target.value === "update" ? "update" : "create")}
                  disabled={fetching}
                >
                  <option value="create">Criar novo</option>
                  <option value="update">Atualizar existente</option>
                </select>
              </div>

              {saveTemplateMode === "update" ? (
                <div className="min-w-[320px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Template destino</div>
                  <select
                    className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                    value={saveTemplateTargetId}
                    onChange={(e) => setSaveTemplateTargetId(e.target.value)}
                    disabled={fetching || templates.loading}
                  >
                    <option value="">Selecione...</option>
                    {(templates.data?.items ?? []).map((t: any) => (
                      <option key={t.id} value={t.id}>
                        {t.sourceSystemName} · {t.name}
                      </option>
                    ))}
                  </select>
                </div>
              ) : null}

              <div className="min-w-[280px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Nome do template</div>
                <Input value={saveTemplateName} onChange={(e) => setSaveTemplateName(e.target.value)} className="mt-2 h-9 rounded-xl" disabled={fetching} />
              </div>

              <div className="min-w-[280px]">
                <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Sistema antigo</div>
                <Input
                  value={saveTemplateSourceSystemName}
                  onChange={(e) => setSaveTemplateSourceSystemName(e.target.value)}
                  className="mt-2 h-9 rounded-xl"
                  disabled={fetching}
                />
              </div>

              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  className="rounded-full"
                  onClick={doSaveAsTemplate}
                  disabled={actions.saveJobMappingsAsTemplate?.isPending || fetching || !activeSourceId}
                >
                  {actions.saveJobMappingsAsTemplate?.isPending ? "Salvando..." : "Salvar mapeamento como template"}
                </Button>
              </div>
            </div>
          </div>

          <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">1. Upload source (CSV)</div>
              <Input type="file" accept=".csv,text/csv" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
              <div className="flex items-center gap-2">
                <Button className="rounded-full" onClick={doUpload} disabled={actions.uploadSource.isPending || fetching}>
                  {actions.uploadSource.isPending ? "Enviando..." : "Enviar"}
                </Button>
                <Button variant="outline" className="rounded-full" onClick={doDiscover} disabled={actions.discover.isPending || !activeSourceId || fetching}>
                  {actions.discover.isPending ? "Discovery..." : "2. Discover schema"}
                </Button>
              </div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">3-4. Sugestões de mapeamento</div>
              <div className="flex flex-wrap items-center gap-2">
                <Button variant="outline" className="rounded-full" onClick={doSuggestTables} disabled={actions.suggestTables.isPending || !activeSourceId || fetching}>
                  {actions.suggestTables.isPending ? "Sugerindo..." : "3. Tabelas"}
                </Button>
                <Button variant="outline" className="rounded-full" onClick={doSuggestColumns} disabled={actions.suggestColumns.isPending || !activeSourceId || fetching}>
                  {actions.suggestColumns.isPending ? "Sugerindo..." : "4. Colunas"}
                </Button>
              </div>
              <div className="text-xs text-muted-foreground">Suportado: customers, suppliers, products, financial_receivables, financial_payables.</div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">5. Ingest staging</div>
              <Button className="rounded-full w-fit" onClick={doIngest} disabled={actions.ingest.isPending || !activeTableMappingId || fetching}>
                {actions.ingest.isPending ? "Ingerindo..." : "Ingerir"}
              </Button>
              <div className="text-xs text-muted-foreground">Dica: selecione o table mapping correto antes de ingerir.</div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">6. Validate</div>
              <Button className="rounded-full w-fit" onClick={doValidate} disabled={actions.validate.isPending || !activeBatchId || fetching}>
                {actions.validate.isPending ? "Validando..." : "Validar batch"}
              </Button>
              <div className="text-xs text-muted-foreground">Atualiza status por linha e gera warnings/errors para prévia.</div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3 xl:col-span-2">
              <div className="flex flex-wrap items-end gap-3">
                <div className="mr-auto">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">7. Validação / Prévia</div>
                  <div className="text-xs text-muted-foreground">
                    {batchRows.data?.summary ? `Total: ${batchRows.data.summary.totalRows} · Validated: ${batchRows.data.summary.validatedRows} · Invalid: ${batchRows.data.summary.invalidRows} · W: ${batchRows.data.summary.totalWarnings} · E: ${batchRows.data.summary.totalErrors}` : "Selecione um batch"}
                  </div>
                </div>

                <div className="min-w-[200px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Status</div>
                  <select
                    className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                    value={rowsStatus}
                    onChange={(e) => {
                      setRowsStatus(e.target.value);
                      setRowsPage(1);
                    }}
                    disabled={!activeBatchId}
                  >
                    <option value="">Todos</option>
                    {(batchFilters.data?.statuses ?? []).map((s: any) => (
                      <option key={String(s)} value={String(s)}>
                        {String(s)}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="min-w-[200px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Severity</div>
                  <select
                    className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                    value={rowsSeverity}
                    onChange={(e) => {
                      setRowsSeverity(e.target.value);
                      setRowsPage(1);
                    }}
                    disabled={!activeBatchId}
                  >
                    <option value="">Todas</option>
                    {(batchFilters.data?.severities ?? []).map((s: any) => (
                      <option key={String(s)} value={String(s)}>
                        {String(s)}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="min-w-[240px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Code</div>
                  <select
                    className="mt-2 h-9 w-full rounded-xl border border-border/60 bg-background px-3 text-sm outline-none"
                    value={rowsCode}
                    onChange={(e) => {
                      setRowsCode(e.target.value);
                      setRowsPage(1);
                    }}
                    disabled={!activeBatchId}
                  >
                    <option value="">Todos</option>
                    {(batchFilters.data?.codes ?? []).map((c: any) => (
                      <option key={String(c)} value={String(c)}>
                        {String(c)}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="min-w-[220px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Search</div>
                  <Input
                    value={rowsSearch}
                    onChange={(e) => {
                      setRowsSearch(e.target.value);
                      setRowsPage(1);
                    }}
                    placeholder="rowNumber ou texto..."
                    className="mt-2 h-9 rounded-xl"
                    disabled={!activeBatchId}
                  />
                </div>

                <div className="min-w-[120px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Page</div>
                  <Input
                    value={String(rowsPage)}
                    onChange={(e) => setRowsPage(Math.max(1, Math.trunc(Number(e.target.value) || 1)))}
                    className="mt-2 h-9 rounded-xl"
                    disabled={!activeBatchId}
                  />
                </div>

                <div className="min-w-[140px]">
                  <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Page size</div>
                  <Input
                    value={String(rowsPageSize)}
                    onChange={(e) => {
                      const v = Math.max(1, Math.min(200, Math.trunc(Number(e.target.value) || 50)));
                      setRowsPageSize(v);
                      setRowsPage(1);
                    }}
                    className="mt-2 h-9 rounded-xl"
                    disabled={!activeBatchId}
                  />
                </div>

                <Button variant="outline" className="rounded-full" onClick={() => Promise.all([batchRows.reload(), batchFilters.reload()])} disabled={!activeBatchId}>
                  Recarregar
                </Button>
              </div>

              <div className="mt-4">
                {batchRows.loading ? (
                  <div className="space-y-3">
                    {Array.from({ length: 5 }).map((_, i) => (
                      <Skeleton key={i} className="h-12 w-full rounded-xl" />
                    ))}
                  </div>
                ) : batchRows.error ? (
                  <div className="text-sm text-muted-foreground">{batchRows.error?.message ?? "Erro"}</div>
                ) : (batchRows.data?.rows ?? []).length === 0 ? (
                  <div className="text-sm text-muted-foreground">Nenhuma linha encontrada.</div>
                ) : (
                  <div className="space-y-2">
                    {(batchRows.data?.rows ?? []).map((r: any) => (
                      <details key={r.rowId} className="rounded-xl border border-border/60 bg-background/40">
                        <summary className="cursor-pointer select-none px-4 py-3 text-sm flex items-center gap-3">
                          <span className="text-muted-foreground">#{r.rowNumber}</span>
                          <span className="font-medium text-foreground">{r.status}</span>
                          <span className="ml-auto text-xs text-muted-foreground">W {r.warningsCount} · E {r.errorsCount}</span>
                        </summary>
                        <div className="px-4 pb-4 grid grid-cols-1 lg:grid-cols-2 gap-3">
                          <div>
                            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Warnings</div>
                            <pre className="mt-2 max-h-[220px] overflow-auto rounded-xl bg-muted/30 p-3 text-xs">{prettifyJson(r.warnings)}</pre>
                            <div className="mt-3 text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Errors</div>
                            <pre className="mt-2 max-h-[220px] overflow-auto rounded-xl bg-muted/30 p-3 text-xs">{prettifyJson(r.errors)}</pre>
                          </div>
                          <div>
                            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Raw / Normalized</div>
                            <pre className="mt-2 max-h-[460px] overflow-auto rounded-xl bg-muted/30 p-3 text-xs">{prettifyJson({ raw: r.rawPayload, normalized: r.normalizedPayload })}</pre>
                          </div>
                        </div>
                      </details>
                    ))}
                  </div>
                )}
              </div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">8. Import</div>
              <Button className="rounded-full w-fit" onClick={doImport} disabled={actions.importBatch.isPending || !activeBatchId || fetching}>
                {actions.importBatch.isPending ? "Importando..." : "Importar"}
              </Button>
              <div className="text-xs text-muted-foreground">Importa apenas linhas com status validated.</div>
            </div>

            <div className="card-premium rounded-[18px] p-5 space-y-3">
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">9. Rollback</div>
              <Button variant="outline" className="rounded-full w-fit" onClick={doRollback} disabled={actions.rollback.isPending || fetching}>
                {actions.rollback.isPending ? "Rollback..." : "Executar rollback"}
              </Button>
              <div className="text-xs text-muted-foreground">Remove apenas entidades importadas por este job.</div>
            </div>
          </div>
        </div>
      )}
    </RegistryPageLayout>
  );
}
