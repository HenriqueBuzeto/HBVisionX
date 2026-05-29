import fs from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";

export type RegistryEntityStatus = "active" | "inactive" | "blocked";

export type RegistryAuditEntry = {
  id: string;
  date: string;
  userName: string;
  action: string;
  note?: string;
};

export type RegistryAttachment = {
  id: string;
  name: string;
  mimeType?: string;
  sizeBytes?: number;
  createdAt?: string;
  /**
   * URL pública servida pelo endpoint `/api/files/[...slug]`.
   */
  url?: string;
};

export type RegistryRecord<TData = any> = {
  id: string;
  version: number;
  status: RegistryEntityStatus;
  createdAt: string;
  updatedAt: string;
  createdBy?: string;
  updatedBy?: string;
  branchName?: string;
  notes?: string;
  audit: RegistryAuditEntry[];
  attachments: RegistryAttachment[];
  related?: unknown;
  /**
   * Dados específicos do cadastro.
   */
  data: TData;
};

type EntityFile = {
  items: Record<string, RegistryRecord>;
};

export type CustomerChangeRequestStatus = "pending" | "approved" | "rejected";

export type CustomerChangeRequest = {
  id: string;
  entity: "clientes";
  customerId: string;
  customerVersion: number;
  requestedBy: string;
  requestedByRole?: string;
  requestedAt: string;
  reason: string;
  before: Record<string, unknown>;
  after: Record<string, unknown>;
  changedFields: string[];
  status: CustomerChangeRequestStatus;
  reviewedBy?: string;
  reviewedAt?: string;
  reviewReason?: string;
};

type ChangeRequestsFile = {
  items: Record<string, CustomerChangeRequest>;
};

const REGISTRY_DIR = path.join(process.cwd(), ".storage", "registry");
const UPLOADS_DIR = path.join(process.cwd(), ".storage", "uploads");
const CHANGE_REQUESTS_FILE = path.join(REGISTRY_DIR, "clientes-change-requests.json");

function nowIso() {
  return new Date().toISOString();
}

export function sanitizeEntity(entity: string) {
  const clean = entity.trim().toLowerCase();
  if (!clean.match(/^[a-z0-9_-]+$/)) {
    throw new Error("Slug de entidade inválido");
  }
  return clean;
}

function sanitizeFileName(name: string) {
  return name.replace(/[^\w.\-]+/g, "_");
}

export function buildFileSlug(parts: string[]) {
  const safeParts = parts.map((p) => p.replace(/[^a-zA-Z0-9._-]/g, "_"));
  return safeParts.join("/");
}

export function getEntityFilePath(entity: string) {
  return path.join(REGISTRY_DIR, `${entity}.json`);
}

export function getUploadFilePath(slug: string) {
  const safeSlug = slug.replace(/^\.\.(\/|\\)/g, "").replace(/\.\./g, "");
  return path.join(UPLOADS_DIR, safeSlug);
}

async function ensureDir(dir: string) {
  await fs.mkdir(dir, { recursive: true });
}

export async function readEntityFile(entity: string): Promise<EntityFile> {
  await ensureDir(REGISTRY_DIR);

  const filePath = getEntityFilePath(entity);
  try {
    const raw = await fs.readFile(filePath, "utf-8");
    const parsed = JSON.parse(raw) as EntityFile;
    if (!parsed || !parsed.items) return { items: {} };
    return parsed;
  } catch (err: any) {
    if (err?.code === "ENOENT") return { items: {} };
    throw err;
  }
}

export async function writeEntityFile(entity: string, next: EntityFile) {
  await ensureDir(REGISTRY_DIR);
  const filePath = getEntityFilePath(entity);
  await fs.writeFile(filePath, JSON.stringify(next, null, 2), "utf-8");
}

export async function listEntityRecords<TData = any>(
  entity: string,
  opts?: { q?: string; status?: RegistryEntityStatus }
): Promise<{ items: RegistryRecord<TData>[] }> {
  const store = await readEntityFile(entity);
  const q = (opts?.q ?? "").trim().toLowerCase();
  const status = opts?.status;

  const all = Object.values(store.items) as RegistryRecord<TData>[];
  return {
    items: all
      .filter((r) => {
        if (status && r.status !== status) return false;
        if (!q) return true;
        const haystack = JSON.stringify(r.data ?? r).toLowerCase();
        return haystack.includes(q);
      })
      .sort((a, b) => (a.updatedAt < b.updatedAt ? 1 : -1))
  };
}

export async function getEntityRecord<TData = any>(
  entity: string,
  id: string
): Promise<RegistryRecord<TData> | null> {
  const store = await readEntityFile(entity);
  return (store.items[id] as RegistryRecord<TData>) ?? null;
}

export function createAuditEntry({
  action,
  userName,
  note
}: {
  action: string;
  userName: string;
  note?: string;
}): RegistryAuditEntry {
  return {
    id: randomUUID(),
    date: nowIso(),
    userName,
    action,
    note
  };
}

export async function createEntityRecord<TData = any>({
  entity,
  data,
  status = "active",
  createdBy = "Sistema",
  branchName
}: {
  entity: string;
  data: TData;
  status?: RegistryEntityStatus;
  createdBy?: string;
  branchName?: string;
}): Promise<RegistryRecord<TData>> {
  const store = await readEntityFile(entity);
  const id = randomUUID();

  const record: RegistryRecord<TData> = {
    id,
    version: 1,
    status,
    createdAt: nowIso(),
    updatedAt: nowIso(),
    createdBy,
    updatedBy: createdBy,
    branchName,
    notes: "",
    audit: [createAuditEntry({ action: "CREATE", userName: createdBy })],
    attachments: [],
    related: undefined,
    data
  };

  store.items[id] = record as RegistryRecord;
  await writeEntityFile(entity, store);
  return record;
}

export async function patchEntityRecord<TData = any>({
  entity,
  id,
  expectedVersion,
  patch,
  updatedBy = "Sistema",
  auditAction = "UPDATE",
  auditNote
}: {
  entity: string;
  id: string;
  expectedVersion: number;
  patch: Partial<Pick<RegistryRecord<TData>, "status" | "notes" | "data" | "branchName">>;
  updatedBy?: string;
  auditAction?: string;
  auditNote?: string;
}): Promise<{ record: RegistryRecord<TData>; conflict: boolean }> {
  const store = await readEntityFile(entity);
  const current = store.items[id] as RegistryRecord<TData> | undefined;
  if (!current) {
    throw new Error("NotFound");
  }
  if (current.version !== expectedVersion) {
    return { record: current, conflict: true };
  }

  const next: RegistryRecord<TData> = {
    ...current,
    ...patch,
    version: current.version + 1,
    updatedAt: nowIso(),
    updatedBy,
    audit: [
      ...current.audit,
      createAuditEntry({
        action: auditAction,
        userName: updatedBy,
        note: auditNote
      })
    ]
  };

  store.items[id] = next as RegistryRecord;
  await writeEntityFile(entity, store);
  return { record: next, conflict: false };
}

export async function deleteEntityRecord(entity: string, id: string) {
  const store = await readEntityFile(entity);
  const existed = Boolean(store.items[id]);
  delete store.items[id];
  await writeEntityFile(entity, store);
  return existed;
}

export async function addAttachmentToRecord<TData = any>({
  entity,
  id,
  attachment,
  updatedBy = "Sistema",
  auditNote
}: {
  entity: string;
  id: string;
  attachment: RegistryAttachment;
  updatedBy?: string;
  auditNote?: string;
}): Promise<RegistryRecord<TData>> {
  const store = await readEntityFile(entity);
  const current = store.items[id] as RegistryRecord<TData> | undefined;
  if (!current) throw new Error("NotFound");

  const next: RegistryRecord<TData> = {
    ...current,
    version: current.version + 1,
    updatedAt: nowIso(),
    updatedBy,
    attachments: [...current.attachments, attachment],
    audit: [
      ...current.audit,
      createAuditEntry({
        action: "ATTACHMENT_ADD",
        userName: updatedBy,
        note: auditNote
      })
    ]
  };

  store.items[id] = next as RegistryRecord;
  await writeEntityFile(entity, store);
  return next;
}

export function resolveEntityRecordUrl(slug: string) {
  return `/api/files/${slug}`;
}

export async function readCustomerChangeRequestsFile(): Promise<ChangeRequestsFile> {
  await ensureDir(REGISTRY_DIR);
  try {
    const raw = await fs.readFile(CHANGE_REQUESTS_FILE, "utf-8");
    const parsed = JSON.parse(raw) as ChangeRequestsFile;
    if (!parsed || !parsed.items) return { items: {} };
    return parsed;
  } catch (err: any) {
    if (err?.code === "ENOENT") return { items: {} };
    throw err;
  }
}

export async function writeCustomerChangeRequestsFile(next: ChangeRequestsFile) {
  await ensureDir(REGISTRY_DIR);
  await fs.writeFile(CHANGE_REQUESTS_FILE, JSON.stringify(next, null, 2), "utf-8");
}

export async function listCustomerChangeRequests(customerId: string) {
  const store = await readCustomerChangeRequestsFile();
  return Object.values(store.items)
    .filter((r) => r.customerId === customerId)
    .sort((a, b) => (a.requestedAt < b.requestedAt ? 1 : -1));
}

export async function createCustomerChangeRequest(input: {
  customerId: string;
  customerVersion: number;
  requestedBy: string;
  requestedByRole?: string;
  reason: string;
  before: Record<string, unknown>;
  after: Record<string, unknown>;
  changedFields: string[];
}): Promise<CustomerChangeRequest> {
  const store = await readCustomerChangeRequestsFile();
  const request: CustomerChangeRequest = {
    id: randomUUID(),
    entity: "clientes",
    customerId: input.customerId,
    customerVersion: input.customerVersion,
    requestedBy: input.requestedBy,
    requestedByRole: input.requestedByRole,
    requestedAt: nowIso(),
    reason: input.reason,
    before: input.before,
    after: input.after,
    changedFields: input.changedFields,
    status: "pending"
  };
  store.items[request.id] = request;
  await writeCustomerChangeRequestsFile(store);
  return request;
}

export async function getCustomerChangeRequestById(requestId: string) {
  const store = await readCustomerChangeRequestsFile();
  return store.items[requestId] ?? null;
}

export async function reviewCustomerChangeRequest(input: {
  requestId: string;
  reviewer: string;
  reviewerReason?: string;
  approve: boolean;
}) {
  const store = await readCustomerChangeRequestsFile();
  const req = store.items[input.requestId];
  if (!req) throw new Error("NotFound");
  if (req.status !== "pending") throw new Error("AlreadyReviewed");

  req.status = input.approve ? "approved" : "rejected";
  req.reviewedBy = input.reviewer;
  req.reviewedAt = nowIso();
  req.reviewReason = input.reviewerReason;

  store.items[input.requestId] = req;
  await writeCustomerChangeRequestsFile(store);
  return req;
}

