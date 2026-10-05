"use client";

import { useMemo } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  applyTemplateToJob,
  createJob,
  createMigrationTemplate,
  discoverSchema,
  getBatchFilters,
  getBatchRows,
  getJob,
  importBatch,
  getReconciliation,
  ingestStaging,
  listJobBatches,
  listJobColumnMappings,
  listJobSources,
  listJobTableMappings,
  listJobs,
  listMigrationTemplates,
  listSourceTables,
  listTenantBranches,
  listTenants,
  rollbackJob,
  deleteJob,
  saveJobMappingsAsTemplate,
  suggestColumnMappings,
  suggestTableMappings,
  updateMigrationTemplate,
  uploadSource,
  validateBatch
} from "./api";

export const dataMigrationsQueryKeys = {
  jobs: (params?: any) => ["admin", "dataMigrations", "jobs", params ?? {}] as const,
  job: (jobId: string) => ["admin", "dataMigrations", "job", jobId] as const,
  templates: (params?: any) => ["admin", "dataMigrations", "templates", params ?? {}] as const,
  tenants: (params?: any) => ["admin", "dataMigrations", "tenants", params ?? {}] as const,
  branches: (tenantId: string) => ["admin", "dataMigrations", "branches", tenantId] as const,
  sources: (jobId: string) => ["admin", "dataMigrations", "sources", jobId] as const,
  tableMappings: (jobId: string) => ["admin", "dataMigrations", "tableMappings", jobId] as const,
  columnMappings: (jobId: string, tableMappingId: string) => ["admin", "dataMigrations", "columnMappings", jobId, tableMappingId] as const,
  batches: (jobId: string) => ["admin", "dataMigrations", "batches", jobId] as const,
  sourceTables: (sourceId: string) => ["admin", "dataMigrations", "sourceTables", sourceId] as const,
  batchRows: (jobId: string, batchId: string, params?: any) => ["admin", "dataMigrations", "batchRows", jobId, batchId, params ?? {}] as const,
  batchFilters: (jobId: string, batchId: string) => ["admin", "dataMigrations", "batchFilters", jobId, batchId] as const
};

const QUERY_DEFAULTS = {
  staleTime: 5_000,
  gcTime: 5 * 60_000
} as const;

export function useMigrationJobs(params?: { page?: number; pageSize?: number; status?: string }, options?: { enabled?: boolean }) {
  const mergedParams = useMemo(() => ({ pageSize: 50, ...(params ?? {}) }), [params]);

  const q = useQuery({
    queryKey: dataMigrationsQueryKeys.jobs(mergedParams),
    queryFn: () => listJobs(mergedParams),
    enabled: options?.enabled ?? true,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useMigrationTemplates(params?: { sourceSystemName?: string }, options?: { enabled?: boolean }) {
  const mergedParams = useMemo(() => ({ ...(params ?? {}) }), [params]);

  const q = useQuery({
    queryKey: dataMigrationsQueryKeys.templates(mergedParams),
    queryFn: () => listMigrationTemplates(mergedParams),
    enabled: options?.enabled ?? true,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useSourceTables(sourceId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(sourceId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: sourceId ? dataMigrationsQueryKeys.sourceTables(sourceId) : (dataMigrationsQueryKeys.sourceTables("__none__") as any),
    queryFn: () => listSourceTables(sourceId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useMigrationJob(jobId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: jobId ? dataMigrationsQueryKeys.job(jobId) : (dataMigrationsQueryKeys.job("__none__") as any),
    queryFn: () => getJob(jobId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useTenants(params?: { q?: string; page?: number; pageSize?: number }, options?: { enabled?: boolean }) {
  const mergedParams = useMemo(() => ({ pageSize: 50, ...(params ?? {}) }), [params]);

  const q = useQuery({
    queryKey: dataMigrationsQueryKeys.tenants(mergedParams),
    queryFn: () => listTenants(mergedParams),
    enabled: options?.enabled ?? true,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useTenantBranches(tenantId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(tenantId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: tenantId ? dataMigrationsQueryKeys.branches(tenantId) : (dataMigrationsQueryKeys.branches("__none__") as any),
    queryFn: () => listTenantBranches(tenantId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useJobSources(jobId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: jobId ? dataMigrationsQueryKeys.sources(jobId) : (dataMigrationsQueryKeys.sources("__none__") as any),
    queryFn: () => listJobSources(jobId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useJobReconciliation(jobId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: ["admin", "dataMigrations", "reconciliation", jobId ?? "__none__"],
    queryFn: () => getReconciliation(jobId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useJobTableMappings(jobId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: jobId ? dataMigrationsQueryKeys.tableMappings(jobId) : (dataMigrationsQueryKeys.tableMappings("__none__") as any),
    queryFn: () => listJobTableMappings(jobId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useJobColumnMappings(jobId: string | null | undefined, tableMappingId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && Boolean(tableMappingId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey:
      jobId && tableMappingId
        ? dataMigrationsQueryKeys.columnMappings(jobId, tableMappingId)
        : (dataMigrationsQueryKeys.columnMappings("__none__", "__none__") as any),
    queryFn: () => listJobColumnMappings(jobId as string, tableMappingId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useJobBatches(jobId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey: jobId ? dataMigrationsQueryKeys.batches(jobId) : (dataMigrationsQueryKeys.batches("__none__") as any),
    queryFn: () => listJobBatches(jobId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useBatchFilters(jobId: string | null | undefined, batchId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(jobId) && Boolean(batchId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey:
      jobId && batchId
        ? dataMigrationsQueryKeys.batchFilters(jobId, batchId)
        : (dataMigrationsQueryKeys.batchFilters("__none__", "__none__") as any),
    queryFn: () => getBatchFilters(jobId as string, batchId as string),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useBatchRows(
  jobId: string | null | undefined,
  batchId: string | null | undefined,
  params?: { status?: string; severity?: string; code?: string; search?: string; page?: number; pageSize?: number },
  options?: { enabled?: boolean }
) {
  const enabled = Boolean(jobId) && Boolean(batchId) && (options?.enabled ?? true);

  const q = useQuery({
    queryKey:
      jobId && batchId
        ? dataMigrationsQueryKeys.batchRows(jobId, batchId, params)
        : (dataMigrationsQueryKeys.batchRows("__none__", "__none__", params) as any),
    queryFn: () => getBatchRows(jobId as string, batchId as string, params),
    enabled,
    ...QUERY_DEFAULTS
  });

  return {
    data: q.data ?? null,
    loading: q.isLoading,
    fetching: q.isFetching,
    error: (q.error as any) ?? null,
    reload: async () => {
      await q.refetch();
    }
  };
}

export function useMigrationActions() {
  const qc = useQueryClient();

  const createJobMutation = useMutation({
    mutationFn: createJob,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["admin", "dataMigrations", "jobs"] });
    }
  });

  const uploadSourceMutation = useMutation({
    mutationFn: ({ jobId, file }: { jobId: string; file: File }) => uploadSource(jobId, file),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.sources(vars.jobId) });
    }
  });

  const discoverMutation = useMutation({
    mutationFn: ({ sourceId }: { sourceId: string }) => discoverSchema(sourceId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: ["admin", "dataMigrations", "sources"] });
      qc.invalidateQueries({ queryKey: ["admin", "dataMigrations", "tableMappings"] });
      qc.invalidateQueries({ queryKey: ["admin", "dataMigrations", "sourceTables", vars.sourceId] });
    }
  });

  const suggestTablesMutation = useMutation({
    mutationFn: ({ jobId, sourceId }: { jobId: string; sourceId: string }) => suggestTableMappings(jobId, sourceId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.tableMappings(vars.jobId) });
    }
  });

  const suggestColumnsMutation = useMutation({
    mutationFn: ({ jobId, sourceId }: { jobId: string; sourceId: string }) => suggestColumnMappings(jobId, sourceId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.tableMappings(vars.jobId) });
    }
  });

  const applyTemplateToJobMutation = useMutation({
    mutationFn: (input: { jobId: string; templateId: string; sourceId: string; overwriteExistingMappings?: boolean }) =>
      applyTemplateToJob(input.jobId, {
        templateId: input.templateId,
        sourceId: input.sourceId,
        overwriteExistingMappings: input.overwriteExistingMappings
      }),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.tableMappings(vars.jobId) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batches(vars.jobId) });
    }
  });

  const saveJobMappingsAsTemplateMutation = useMutation({
    mutationFn: (input: { jobId: string; templateId?: string | null; sourceId: string; name: string; sourceSystemName: string }) =>
      saveJobMappingsAsTemplate(input.jobId, {
        templateId: input.templateId ?? null,
        sourceId: input.sourceId,
        name: input.name,
        sourceSystemName: input.sourceSystemName
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.templates({}) });
    }
  });

  const createMigrationTemplateMutation = useMutation({
    mutationFn: (input: { name: string; sourceSystemName: string }) => createMigrationTemplate(input),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.templates({}) });
    }
  });

  const updateMigrationTemplateMutation = useMutation({
    mutationFn: (input: { templateId: string; name: string; sourceSystemName: string }) =>
      updateMigrationTemplate(input.templateId, { name: input.name, sourceSystemName: input.sourceSystemName }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.templates({}) });
    }
  });

  const ingestMutation = useMutation({
    mutationFn: ({ jobId, tableMappingId }: { jobId: string; tableMappingId: string }) => ingestStaging(jobId, tableMappingId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batches(vars.jobId) });
    }
  });

  const validateMutation = useMutation({
    mutationFn: ({ jobId, batchId }: { jobId: string; batchId: string }) => validateBatch(jobId, batchId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batchRows(vars.jobId, vars.batchId, {}) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batchFilters(vars.jobId, vars.batchId) });
    }
  });

  const importMutation = useMutation({
    mutationFn: ({ jobId, batchId, selectedTables, replaceExisting }: { jobId: string; batchId: string; selectedTables?: string[]; replaceExisting?: boolean }) => importBatch(jobId, batchId, selectedTables, replaceExisting),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batches(vars.jobId) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batchRows(vars.jobId, vars.batchId, {}) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batchFilters(vars.jobId, vars.batchId) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.job(vars.jobId) });
    }
  });

  const rollbackMutation = useMutation({
    mutationFn: ({ jobId }: { jobId: string }) => rollbackJob(jobId),
    onSuccess: (_data, vars) => {
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.job(vars.jobId) });
      qc.invalidateQueries({ queryKey: dataMigrationsQueryKeys.batches(vars.jobId) });
    }
  });

  const deleteJobMutation = useMutation({
    mutationFn: ({ jobId }: { jobId: string }) => deleteJob(jobId),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["admin", "dataMigrations", "jobs"] });
    }
  });

  return {
    createJob: createJobMutation,
    uploadSource: uploadSourceMutation,
    discover: discoverMutation,
    suggestTables: suggestTablesMutation,
    suggestColumns: suggestColumnsMutation,
    applyTemplateToJob: applyTemplateToJobMutation,
    saveJobMappingsAsTemplate: saveJobMappingsAsTemplateMutation,
    createMigrationTemplate: createMigrationTemplateMutation,
    updateMigrationTemplate: updateMigrationTemplateMutation,
    ingest: ingestMutation,
    validate: validateMutation,
    importBatch: importMutation,
    rollback: rollbackMutation,
    deleteJob: deleteJobMutation
  };
}
