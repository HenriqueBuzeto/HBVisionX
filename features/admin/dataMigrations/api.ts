import { apiFetch, apiFetchAction, apiFetchList } from "@/lib/apiFetch";

export type DataMigrationJob = {
  id: string;
  targetTenantId: string;
  targetBranchId: string;
  status: string;
  createdAt: string;
  createdByUserId?: string | null;
  title?: string | null;
  notes?: string | null;
  rollbackAvailable?: boolean;
  planHash?: string | null;
};

export type DataMigrationSource = {
  id: string;
  migrationJobId: string;
  sourceType: string;
  status: string;
  fileName?: string | null;
  sizeBytes?: number | null;
  createdAt?: string;
  createdByUserId?: string | null;
  discoveredAt?: string | null;
};

export type DataMigrationTableMapping = {
  id: string;
  migrationJobId: string;
  migrationSourceTableId: string;
  targetTable: string;
  confidence: number;
  status: string;
  createdAt?: string;
  createdByUserId?: string | null;
};

export type DataMigrationColumnMapping = {
  id: string;
  migrationTableMappingId: string;
  migrationSourceColumnId: string;
  targetColumn: string;
  confidence: number;
  status: string;
};

export type DataMigrationBatch = {
  id: string;
  migrationJobId: string;
  migrationTableMappingId: string;
  status: string;
  createdAt?: string;
  createdByUserId?: string | null;
  completedAt?: string | null;
};

export type DataMigrationSourceTable = {
  id: string;
  name: string;
  displayName?: string | null;
  estimatedRowCount?: number | null;
  detectedDomain?: string | null;
  confidence?: number | null;
  selected?: boolean | null;
};

export type MigrationTemplate = {
  id: string;
  name: string;
  sourceSystemName: string;
  createdAt: string;
  createdByUserId?: string | null;
  updatedAt?: string | null;
  updatedByUserId?: string | null;
};

export type MigrationTemplateTableMapping = {
  id: string;
  migrationTemplateId: string;
  sourceTableName: string;
  targetTableName: string;
  createdAt?: string;
  createdByUserId?: string | null;
};

export type MigrationTemplateColumnMapping = {
  id: string;
  migrationTemplateId: string;
  sourceTableName: string;
  targetTableName: string;
  sourceColumnName: string;
  targetColumnPath: string;
  createdAt?: string;
  createdByUserId?: string | null;
};

export type BatchRowsFilters = {
  statuses: string[];
  severities: string[];
  codes: string[];
  stages: string[];
  counts: {
    byStatus: Array<{ status: string; count: number }>;
    bySeverity: Array<{ severity: string; count: number }>;
    byCode: Array<{ code: string; count: number }>;
  };
};

export type BatchRowItem = {
  rowId: string;
  rowNumber: number;
  status: string;
  rawPayload: any;
  normalizedPayload: any;
  warningsCount: number;
  errorsCount: number;
  warnings: Array<{ id: string; stage: string; code: string; message: string; occurredAt: string }>;
  errors: Array<{ id: string; stage: string; code: string; message: string; occurredAt: string }>;
};

export type BatchRowsResult = {
  summary: {
    totalRows: number;
    stagedRows: number;
    validatedRows: number;
    invalidRows: number;
    importedRows: number;
    skippedRows: number;
    failedRows: number;
    totalWarnings: number;
    totalErrors: number;
  };
  page: number;
  pageSize: number;
  totalRows: number;
  rows: BatchRowItem[];
};

export async function listJobs(params?: { page?: number; pageSize?: number; targetTenantId?: string; targetBranchId?: string; status?: string }) {
  return apiFetchList<DataMigrationJob>("/api/admin/data-migrations/jobs", { query: params as any });
}

export async function getJob(jobId: string) {
  return apiFetch<DataMigrationJob>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}`);
}

export async function createJob(input: { targetTenantId: string; targetBranchId: string; title?: string; notes?: string }) {
  return apiFetchAction<DataMigrationJob>("/api/admin/data-migrations/jobs", { method: "POST", body: input });
}

export async function listTenants(params?: { q?: string; page?: number; pageSize?: number }) {
  return apiFetchList<{ id: string; name: string; status?: string }>("/api/admin/data-migrations/tenants", { query: params as any });
}

export async function listTenantBranches(tenantId: string) {
  return apiFetch<{ items: Array<{ id: string; name: string; code?: string }> }>(`/api/admin/data-migrations/tenants/${encodeURIComponent(tenantId)}/branches`);
}

export async function uploadSource(jobId: string, file: File) {
  const form = new FormData();
  form.set("file", file);

  const res = await fetch(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/sources/upload`, {
    method: "POST",
    body: form
  });

  const payload = await res.json().catch(() => null);
  if (!res.ok) {
    const msg = payload?.error?.message ?? payload?.message ?? "Falha ao fazer upload.";
    throw new Error(msg);
  }

  return payload?.data ?? payload;
}

export async function listJobSources(jobId: string) {
  return apiFetch<{ items: DataMigrationSource[] }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/sources`);
}

export async function discoverSchema(sourceId: string) {
  return apiFetchAction<{ id: string; status: string; discoveredAt?: string }>(`/api/admin/data-migrations/sources/${encodeURIComponent(sourceId)}/discover`, {
    method: "POST",
    body: {}
  });
}

export async function listSourceTables(sourceId: string) {
  return apiFetch<{ items: DataMigrationSourceTable[] }>(`/api/admin/data-migrations/sources/${encodeURIComponent(sourceId)}/tables`);
}

export async function suggestTableMappings(jobId: string, sourceId: string) {
  return apiFetchAction<{ created: number }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/suggest-mappings`, {
    method: "POST",
    query: { sourceId } as any,
    body: {}
  });
}

export async function listJobTableMappings(jobId: string) {
  return apiFetch<{ items: DataMigrationTableMapping[] }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/table-mappings`);
}

export async function suggestColumnMappings(jobId: string, sourceId: string) {
  return apiFetchAction<{ created: number }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/suggest-column-mappings`, {
    method: "POST",
    query: { sourceId } as any,
    body: {}
  });
}

export async function listMigrationTemplates(params?: { sourceSystemName?: string }) {
  return apiFetch<{ items: MigrationTemplate[] }>("/api/admin/data-migrations/templates", { query: params as any });
}

export async function createMigrationTemplate(input: { name: string; sourceSystemName: string }) {
  return apiFetchAction<MigrationTemplate>("/api/admin/data-migrations/templates", { method: "POST", body: input });
}

export async function updateMigrationTemplate(templateId: string, input: { name: string; sourceSystemName: string }) {
  return apiFetchAction<MigrationTemplate>(`/api/admin/data-migrations/templates/${encodeURIComponent(templateId)}`, { method: "PUT", body: input });
}

export async function listMigrationTemplateTableMappings(templateId: string) {
  return apiFetch<{ items: MigrationTemplateTableMapping[] }>(`/api/admin/data-migrations/templates/${encodeURIComponent(templateId)}/table-mappings`);
}

export async function listMigrationTemplateColumnMappings(templateId: string) {
  return apiFetch<{ items: MigrationTemplateColumnMapping[] }>(`/api/admin/data-migrations/templates/${encodeURIComponent(templateId)}/column-mappings`);
}

export async function applyTemplateToJob(jobId: string, input: { templateId: string; sourceId: string; overwriteExistingMappings?: boolean }) {
  return apiFetchAction<{ createdTableMappings: number; createdColumnMappings: number }>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/apply-template`,
    { method: "POST", body: input }
  );
}

export async function saveJobMappingsAsTemplate(
  jobId: string,
  input: { templateId?: string | null; sourceId: string; name: string; sourceSystemName: string }
) {
  return apiFetchAction<{ templateId: string; createdNew: boolean; tableMappings: number; columnMappings: number }>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/save-as-template`,
    { method: "POST", body: input }
  );
}

export async function listJobColumnMappings(jobId: string, tableMappingId: string) {
  return apiFetch<{ items: DataMigrationColumnMapping[] }>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/table-mappings/${encodeURIComponent(tableMappingId)}/column-mappings`
  );
}

export async function ingestStaging(jobId: string, tableMappingId: string) {
  return apiFetchAction<{ batchId: string; rows: number }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/ingest-staging`, {
    method: "POST",
    query: { tableMappingId } as any,
    body: {}
  });
}

export async function listJobBatches(jobId: string) {
  return apiFetch<{ items: DataMigrationBatch[] }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/batches`);
}

export async function validateBatch(jobId: string, batchId: string) {
  return apiFetchAction<{ totalRows: number; validatedRows: number; invalidRows: number; warnings: number; errors: number }>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/validate`,
    { method: "POST", query: { batchId } as any, body: {} }
  );
}

export async function importBatch(jobId: string, batchId: string, selectedTables?: string[], replaceExisting?: boolean) {
  return apiFetchAction<{ success: boolean; imported: number; importedCustomers?: number; importedProducts?: number; importedSales?: number; importedSellers?: number; importedSuppliers?: number; importedPayables?: number; importedReceivables?: number; message?: string }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/import`, {
    method: "POST",
    query: { batchId } as any,
    body: { selectedTables, replaceExisting }
  });
}

export async function getReconciliation(jobId: string) {
  return apiFetch<{ tenantId: string; destinationCounts: Record<string, number> }>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/reconciliation`
  );
}

export async function rollbackJob(jobId: string) {
  return apiFetchAction<{ deleted: number }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/rollback`, {
    method: "POST",
    body: {}
  });
}

export async function deleteJob(jobId: string) {
  return apiFetchAction<{ success: boolean }>(`/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}`, {
    method: "DELETE",
    body: {}
  });
}

export async function getBatchRows(jobId: string, batchId: string, params?: { status?: string; severity?: string; code?: string; search?: string; page?: number; pageSize?: number }) {
  return apiFetch<BatchRowsResult>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/batches/${encodeURIComponent(batchId)}/rows`,
    { query: params as any }
  );
}

export async function getBatchFilters(jobId: string, batchId: string) {
  return apiFetch<BatchRowsFilters>(
    `/api/admin/data-migrations/jobs/${encodeURIComponent(jobId)}/batches/${encodeURIComponent(batchId)}/filters`
  );
}
