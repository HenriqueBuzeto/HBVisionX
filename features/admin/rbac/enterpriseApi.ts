import { apiFetch, apiFetchAction, apiFetchList } from "@/lib/apiFetch";

export type AdminListParams = {
  page?: number;
  pageSize?: number;
  q?: string;
};

export type AdminUser = {
  id: string;
  email: string;
  name?: string | null;
  firstName?: string | null;
  lastName?: string | null;
  status?: string | null;
  isTenantDirector?: boolean;
  authRevision?: number;
  primaryBranchId?: string | null;
  createdAt?: string | null;
  updatedAt?: string | null;
};

export type AdminGroup = {
  id: string;
  name: string;
  description?: string | null;
  status: string;
  isSystem?: boolean;
  hierarchyLevel?: number;
  version?: number;
  groupRevision?: number;
  userCount?: number;
  permissionCount?: number;
  createdAt?: string | null;
  updatedAt?: string | null;
};

export type AdminGroupPermission = {
  permissionId: string;
  code: string;
  displayName: string;
  module?: string | null;
  riskLevel?: string | null;
  accessMode: string;
  limitValue?: number | null;
  limitPayload?: string | null;
};

export type AdminGroupMember = {
  id: string;
  name: string;
  email: string;
  status: string;
  createdAt: string;
};

export type AdminGroupDetail = {
  id: string;
  name: string;
  description?: string | null;
  status: string;
  isSystem: boolean;
  hierarchyLevel: number;
  version: number;
  groupRevision: number;
  permissions: AdminGroupPermission[];
  members: AdminGroupMember[];
  createdAt: string;
  updatedAt: string;
};

export type AdminEffectivePermission = {
  permissionKey: string;
  displayName: string;
  module?: string | null;
  resource?: string | null;
  riskLevel?: string | null;
  result: "ALLOW" | "DENY";
  source: string;
  sourceDetails: string;
  grantedProfiles: string[];
  hasUserOverride: boolean;
  overrideAccessMode?: string | null;
  policyKey?: string | null;
  resolvedPolicyLimit?: number | null;
  scopeType: string;
};

export type AdminEffectivePolicy = {
  policyKey: string;
  displayName: string;
  resolutionStrategy: string;
  resolvedLimit: number | null;
  unit: string;
  source: string;
};

export type AdminEffectiveAccessReport = {
  userId: string;
  userName: string;
  email: string;
  isTenantDirector: boolean;
  status: string;
  assignedProfiles: { id: string; name: string; hierarchyLevel: number; isSystem: boolean }[];
  branches: { id: string; name: string; code?: string | null }[];
  permissions: AdminEffectivePermission[];
  policies: AdminEffectivePolicy[];
};

export async function fetchAdminGroups() {
  return apiFetch<{ data: AdminGroup[] }>("/api/v1/admin/enterprise-groups");
}

export async function fetchAdminGroup(id: string) {
  return apiFetch<{ data: AdminGroupDetail }>(`/api/v1/admin/enterprise-groups/${encodeURIComponent(id)}`);
}

export async function createAdminGroup(input: { name: string; description?: string; status?: string; hierarchyLevel?: number }) {
  return apiFetchAction<{ data: AdminGroup }>("/api/v1/admin/enterprise-groups", { method: "POST", body: input });
}

export async function updateAdminGroup(
  id: string,
  input: {
    name?: string;
    description?: string | null;
    status?: string | null;
    hierarchyLevel?: number;
    expectedVersion?: number;
    permissions?: { permissionCode: string; accessMode?: string; limitValue?: number | null }[];
  }
) {
  return apiFetchAction<{ data: AdminGroup; message: string }>(`/api/v1/admin/enterprise-groups/${encodeURIComponent(id)}`, {
    method: "PUT",
    body: input
  });
}

export async function duplicateAdminGroup(id: string, newName?: string) {
  return apiFetchAction<{ data: AdminGroup }>(`/api/v1/admin/enterprise-groups/${encodeURIComponent(id)}/duplicate`, {
    method: "POST",
    body: { newName }
  });
}

export async function resetAdminGroupDefaults(id: string) {
  return apiFetchAction<{ message: string }>(`/api/v1/admin/enterprise-groups/${encodeURIComponent(id)}/reset-defaults`, {
    method: "POST"
  });
}

export async function syncAllAdminGroupsDefaults() {
  return apiFetchAction<{ message: string }>("/api/v1/admin/enterprise-groups/sync-defaults", {
    method: "POST"
  });
}

export type UserSecurityOverride = {
  permissionCode: string;
  accessMode: "allow" | "deny";
  limitValue?: number | null;
  reason?: string;
  updatedAt?: string;
};

export type UserSecurityProfile = {
  id: string;
  name: string;
  description?: string | null;
  status: string;
  isSystem: boolean;
  hierarchyLevel: number;
};

export type UserSecurityBranchAccess = {
  branchId: string;
  name: string;
  code?: string | null;
};

export type UserSecuritySummary = {
  userId: string;
  name?: string | null;
  email: string;
  status: string;
  isTenantDirector: boolean;
  authRevision: number;
  primaryBranchId?: string | null;
  profileIds: string[];
  profiles: UserSecurityProfile[];
  branchIds: string[];
  branchAccesses: UserSecurityBranchAccess[];
  overrides: UserSecurityOverride[];
};

export async function fetchUserSecuritySummary(userId: string): Promise<UserSecuritySummary> {
  const res = await apiFetch<any>(`/api/v1/admin/enterprise-users/${encodeURIComponent(userId)}/summary`);
  const raw = (res as any)?.data?.data ?? (res as any)?.data ?? res ?? {};

  const profilesList = raw.profiles || raw.Profiles || raw.assignedProfiles || raw.AssignedProfiles || [];
  const normalizedProfiles: UserSecurityProfile[] = Array.isArray(profilesList)
    ? profilesList.map((p: any) => ({
        id: String(p.id || p.Id || p.profileId || p.ProfileId || p),
        name: String(p.name || p.Name || ""),
        description: p.description ?? p.Description ?? null,
        status: String(p.status || p.Status || "active"),
        isSystem: Boolean(p.isSystem ?? p.IsSystem ?? false),
        hierarchyLevel: Number(p.hierarchyLevel ?? p.HierarchyLevel ?? 0)
      }))
    : [];

  const profileIds = normalizedProfiles.map((p) => p.id);

  const branchesList = raw.branchAccesses || raw.BranchAccesses || raw.branches || raw.Branches || [];
  const normalizedBranches: UserSecurityBranchAccess[] = Array.isArray(branchesList)
    ? branchesList.map((b: any) => ({
        branchId: String(b.branchId || b.BranchId || b.id || b.Id),
        name: String(b.name || b.Name || ""),
        code: b.code ?? b.Code ?? null
      }))
    : [];

  const branchIds = normalizedBranches.map((b) => b.branchId);

  const overridesList = raw.overrides || raw.Overrides || [];
  const normalizedOverrides: UserSecurityOverride[] = [];
  if (Array.isArray(overridesList)) {
    for (const ov of overridesList) {
      const code = String(
        ov?.code || ov?.Code || ov?.permissionCode || ov?.PermissionCode || ov?.Permission?.Code || ov?.permission?.code || ""
      ).trim();
      const mode = String(ov?.accessMode || ov?.AccessMode || "allow").trim().toLowerCase();
      if (code && (mode === "allow" || mode === "deny")) {
        normalizedOverrides.push({
          permissionCode: code,
          accessMode: mode as "allow" | "deny",
          limitValue: ov.limitValue ?? ov.LimitValue ?? null,
          reason: ov.reason || ov.Reason || undefined,
          updatedAt: ov.updatedAt || ov.UpdatedAt || undefined
        });
      }
    }
  }

  return {
    userId: String(raw.id || raw.Id || raw.userId || raw.UserId || userId),
    name: raw.name ?? raw.Name ?? null,
    email: String(raw.email || raw.Email || ""),
    status: String(raw.status || raw.Status || "active"),
    isTenantDirector: Boolean(raw.isTenantDirector ?? raw.IsTenantDirector ?? false),
    authRevision: Number(raw.authRevision ?? raw.AuthRevision ?? 1),
    primaryBranchId: raw.primaryBranchId ?? raw.PrimaryBranchId ?? null,
    profileIds,
    profiles: normalizedProfiles,
    branchIds,
    branchAccesses: normalizedBranches,
    overrides: normalizedOverrides
  };
}

export async function setUserGroups(userId: string, profileIds: string[]) {
  return apiFetchAction<{ message: string }>(`/api/v1/admin/enterprise-users/${encodeURIComponent(userId)}/groups`, {
    method: "PUT",
    body: { profileIds }
  });
}

export async function setUserPermissionOverride(
  userId: string,
  input: { permissionCode: string; accessMode: "allow" | "deny" | "inherited"; limitValue?: number | null; reason?: string }
) {
  return apiFetchAction<{ message: string }>(`/api/v1/admin/enterprise-users/${encodeURIComponent(userId)}/overrides`, {
    method: "POST",
    body: input
  });
}

export async function setUserPermissionOverridesBatch(
  userId: string,
  overrides: Array<{ permissionCode: string; accessMode: "allow" | "deny" | "inherited"; limitValue?: number | null; reason?: string }>
) {
  return apiFetchAction<{ message: string }>(`/api/v1/admin/enterprise-users/${encodeURIComponent(userId)}/overrides/batch`, {
    method: "POST",
    body: { overrides }
  });
}

export async function setUserBranches(userId: string, branchIds: string[]) {
  return apiFetchAction<{ message: string }>(`/api/v1/admin/enterprise-users/${encodeURIComponent(userId)}/branches`, {
    method: "PUT",
    body: { branchIds }
  });
}

export async function fetchAdminUserEffectiveAccess(userId: string): Promise<AdminEffectiveAccessReport> {
  const res = await apiFetch<any>(`/api/v1/admin/users/${encodeURIComponent(userId)}/effective-access`);
  const raw = (res as any)?.data?.data ?? (res as any)?.data ?? res ?? {};

  const permsList = raw.permissions || raw.Permissions || [];
  const normalizedPermissions: AdminEffectivePermission[] = Array.isArray(permsList)
    ? permsList.map((p: any) => ({
        permissionKey: String(p.permissionKey || p.PermissionKey || p.code || p.Code || "").trim(),
        displayName: String(p.displayName || p.DisplayName || p.permissionKey || ""),
        module: p.module ?? p.Module ?? null,
        resource: p.resource ?? p.Resource ?? null,
        riskLevel: p.riskLevel ?? p.RiskLevel ?? null,
        result: String(p.result || p.Result || "DENY").toUpperCase() as "ALLOW" | "DENY",
        source: String(p.source || p.Source || "DEFAULT_DENY"),
        sourceDetails: String(p.sourceDetails || p.SourceDetails || ""),
        grantedProfiles: Array.isArray(p.grantedProfiles || p.GrantedProfiles) ? (p.grantedProfiles || p.GrantedProfiles).map(String) : [],
        hasUserOverride: Boolean(p.hasUserOverride ?? p.HasUserOverride ?? false),
        overrideAccessMode: p.overrideAccessMode ?? p.OverrideAccessMode ?? null,
        policyKey: p.policyKey ?? p.PolicyKey ?? null,
        resolvedPolicyLimit: p.resolvedPolicyLimit ?? p.ResolvedPolicyLimit ?? null,
        scopeType: String(p.scopeType || p.ScopeType || "NONE")
      }))
    : [];

  return {
    userId: String(raw.userId || raw.UserId || raw.id || raw.Id || userId),
    userName: String(raw.userName || raw.UserName || raw.name || raw.Name || ""),
    email: String(raw.email || raw.Email || ""),
    isTenantDirector: Boolean(raw.isTenantDirector ?? raw.IsTenantDirector ?? false),
    status: String(raw.status || raw.Status || "active"),
    assignedProfiles: Array.isArray(raw.assignedProfiles || raw.AssignedProfiles)
      ? (raw.assignedProfiles || raw.AssignedProfiles).map((ap: any) => ({
          id: String(ap.id || ap.Id),
          name: String(ap.name || ap.Name),
          hierarchyLevel: Number(ap.hierarchyLevel ?? ap.HierarchyLevel ?? 0),
          isSystem: Boolean(ap.isSystem ?? ap.IsSystem ?? false)
        }))
      : [],
    branches: Array.isArray(raw.branches || raw.Branches)
      ? (raw.branches || raw.Branches).map((b: any) => ({
          id: String(b.id || b.Id),
          name: String(b.name || b.Name),
          code: b.code ?? b.Code ?? null
        }))
      : [],
    permissions: normalizedPermissions,
    policies: Array.isArray(raw.policies || raw.Policies)
      ? (raw.policies || raw.Policies).map((pol: any) => ({
          policyKey: String(pol.policyKey || pol.PolicyKey),
          displayName: String(pol.displayName || pol.DisplayName || pol.policyKey),
          resolutionStrategy: String(pol.resolutionStrategy || pol.ResolutionStrategy || ""),
          resolvedLimit: pol.resolvedLimit ?? pol.ResolvedLimit ?? null,
          unit: String(pol.unit || pol.Unit || ""),
          source: String(pol.source || pol.Source || "")
        }))
      : []
  };
}

export type AdminAuditEvent = {
  id: string;
  action: string;
  entityType?: string | null;
  entityId?: string | null;
  actorUserId?: string | null;
  actorEmail?: string | null;
  details?: string | null;
  ipAddress?: string | null;
  occurredAt: string;
};

export async function fetchAdminAuditEvents(params?: {
  actorUserId?: string;
  entityId?: string;
  action?: string;
  page?: number;
  pageSize?: number;
}) {
  return apiFetchList<AdminAuditEvent>("/api/admin/audit", { query: params });
}
