import fs from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";

import type { PermissionKey } from "@/features/registry/security/permissions";

export type AccessEntityStatus = "active" | "inactive";

export type AccessAuditEvent = {
  id: string;
  at: string;
  userId: string;
  userName: string;
  role?: string;
  branchId?: string;
  action: string;
  module: string;
  entity?: string;
  recordId?: string;
  result: "allowed" | "denied" | "error";
  message?: string;
  before?: unknown;
  after?: unknown;
};

export type AccessProfile = {
  id: string;
  status: AccessEntityStatus;
  isSystem: boolean;
  name: string;
  description?: string;
  permissionKeys: PermissionKey[];
  createdAt: string;
  updatedAt: string;
  createdBy: string;
  updatedBy: string;
};

export type UserProfiles = {
  userId: string;
  profileIds: string[];
  updatedAt: string;
  updatedBy: string;
};

export type UserPermissionOverrides = {
  userId: string;
  allow: PermissionKey[];
  deny: PermissionKey[];
  updatedAt: string;
  updatedBy: string;
};

type JsonMapFile<T> = { items: Record<string, T> };

const ACCESS_DIR = path.join(process.cwd(), ".storage", "access");
const PROFILES_FILE = path.join(ACCESS_DIR, "profiles.json");
const USER_PROFILES_FILE = path.join(ACCESS_DIR, "user-profiles.json");
const USER_OVERRIDES_FILE = path.join(ACCESS_DIR, "user-permission-overrides.json");
const AUDIT_FILE = path.join(ACCESS_DIR, "audit-events.json");

function nowIso() {
  return new Date().toISOString();
}

async function ensureDir(dir: string) {
  await fs.mkdir(dir, { recursive: true });
}

async function readMapFile<T>(filePath: string): Promise<JsonMapFile<T>> {
  await ensureDir(ACCESS_DIR);
  try {
    const raw = await fs.readFile(filePath, "utf-8");
    const parsed = JSON.parse(raw) as JsonMapFile<T>;
    if (!parsed || typeof parsed !== "object" || !parsed.items) return { items: {} };
    return parsed;
  } catch (err: any) {
    if (err?.code === "ENOENT") return { items: {} };
    throw err;
  }
}

async function writeMapFile<T>(filePath: string, next: JsonMapFile<T>) {
  await ensureDir(ACCESS_DIR);
  await fs.writeFile(filePath, JSON.stringify(next, null, 2), "utf-8");
}

export async function listProfiles(): Promise<AccessProfile[]> {
  const store = await readMapFile<AccessProfile>(PROFILES_FILE);
  return Object.values(store.items).sort((a, b) => (a.updatedAt < b.updatedAt ? 1 : -1));
}

export async function getProfile(id: string): Promise<AccessProfile | null> {
  const store = await readMapFile<AccessProfile>(PROFILES_FILE);
  return store.items[id] ?? null;
}

export async function createProfile(input: {
  name: string;
  description?: string;
  permissionKeys?: PermissionKey[];
  createdBy: string;
}): Promise<AccessProfile> {
  const store = await readMapFile<AccessProfile>(PROFILES_FILE);
  const id = randomUUID();
  const profile: AccessProfile = {
    id,
    status: "active",
    isSystem: false,
    name: input.name,
    description: input.description,
    permissionKeys: input.permissionKeys ?? [],
    createdAt: nowIso(),
    updatedAt: nowIso(),
    createdBy: input.createdBy,
    updatedBy: input.createdBy
  };
  store.items[id] = profile;
  await writeMapFile(PROFILES_FILE, store);
  return profile;
}

export async function patchProfile(input: {
  id: string;
  name?: string;
  description?: string;
  status?: AccessEntityStatus;
  permissionKeys?: PermissionKey[];
  updatedBy: string;
}): Promise<AccessProfile> {
  const store = await readMapFile<AccessProfile>(PROFILES_FILE);
  const current = store.items[input.id];
  if (!current) throw new Error("NotFound");

  const next: AccessProfile = {
    ...current,
    name: input.name ?? current.name,
    description: input.description ?? current.description,
    status: input.status ?? current.status,
    permissionKeys: input.permissionKeys ?? current.permissionKeys,
    updatedAt: nowIso(),
    updatedBy: input.updatedBy
  };

  store.items[input.id] = next;
  await writeMapFile(PROFILES_FILE, store);
  return next;
}

export async function getUserProfiles(userId: string): Promise<UserProfiles> {
  const store = await readMapFile<UserProfiles>(USER_PROFILES_FILE);
  const current = store.items[userId];
  if (current) return current;
  return { userId, profileIds: [], updatedAt: nowIso(), updatedBy: "Sistema" };
}

export async function setUserProfiles(input: {
  userId: string;
  profileIds: string[];
  updatedBy: string;
}): Promise<UserProfiles> {
  const store = await readMapFile<UserProfiles>(USER_PROFILES_FILE);
  const next: UserProfiles = {
    userId: input.userId,
    profileIds: Array.from(new Set(input.profileIds)),
    updatedAt: nowIso(),
    updatedBy: input.updatedBy
  };
  store.items[input.userId] = next;
  await writeMapFile(USER_PROFILES_FILE, store);
  return next;
}

export async function getUserPermissionOverrides(userId: string): Promise<UserPermissionOverrides> {
  const store = await readMapFile<UserPermissionOverrides>(USER_OVERRIDES_FILE);
  const current = store.items[userId];
  if (current) return current;
  return { userId, allow: [], deny: [], updatedAt: nowIso(), updatedBy: "Sistema" };
}

export async function setUserPermissionOverrides(input: {
  userId: string;
  allow: PermissionKey[];
  deny: PermissionKey[];
  updatedBy: string;
}): Promise<UserPermissionOverrides> {
  const store = await readMapFile<UserPermissionOverrides>(USER_OVERRIDES_FILE);
  const next: UserPermissionOverrides = {
    userId: input.userId,
    allow: Array.from(new Set(input.allow)),
    deny: Array.from(new Set(input.deny)),
    updatedAt: nowIso(),
    updatedBy: input.updatedBy
  };
  store.items[input.userId] = next;
  await writeMapFile(USER_OVERRIDES_FILE, store);
  return next;
}

export async function writeAuditEvent(event: Omit<AccessAuditEvent, "id" | "at">): Promise<AccessAuditEvent> {
  const store = await readMapFile<AccessAuditEvent>(AUDIT_FILE);
  const id = randomUUID();
  const full: AccessAuditEvent = { id, at: nowIso(), ...event };
  store.items[id] = full;
  await writeMapFile(AUDIT_FILE, store);
  return full;
}

export async function listAuditEvents(opts?: {
  limit?: number;
  module?: string;
  action?: string;
  userId?: string;
}): Promise<AccessAuditEvent[]> {
  const store = await readMapFile<AccessAuditEvent>(AUDIT_FILE);
  const limit = Math.max(1, Math.min(500, opts?.limit ?? 200));

  return Object.values(store.items)
    .filter((e) => {
      if (opts?.module && e.module !== opts.module) return false;
      if (opts?.action && e.action !== opts.action) return false;
      if (opts?.userId && e.userId !== opts.userId) return false;
      return true;
    })
    .sort((a, b) => (a.at < b.at ? 1 : -1))
    .slice(0, limit);
}
