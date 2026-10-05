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
  displayName?: string | null;
  username?: string | null;
  phone?: string | null;
  cpf?: string | null;
  internalCode?: string | null;
  avatarUrl?: string | null;
  jobTitle?: string | null;
  department?: string | null;
  primaryBranchId?: string | null;
  isPdvUser?: boolean | null;
  isBackofficeUser?: boolean | null;
  status?: string | null;
  isTenantDirector?: boolean | null;
  authRevision?: number | null;
  isLocked?: boolean | null;
  lockedReason?: string | null;
  lastLoginAt?: string | null;
  invalidLoginAttempts?: number | null;
  mfaEnabled?: boolean | null;
  passwordExpiresAt?: string | null;
  profileIds?: string[];
};

export type AdminUserDetail = AdminUser & {
  createdAt?: string | null;
  updatedAt?: string | null;
};

export type AdminSellerProfile = {
  id: string;
  userId: string;
  commissionPercent: number;
  monthlyGoalAmount: number;
  notes?: string | null;
  createdAt?: string | null;
  updatedAt?: string | null;
};

export type AdminGroup = {
  id: string;
  name: string;
  status: string;
  isSystem?: boolean;
  type?: string;
  hierarchyLevel?: number;
};

export type AdminGroupDetail = {
  id: string;
  name: string;
  status: string;
  isSystem?: boolean;
  permissionCodes?: string[];
};

export type AdminPermission = {
  id: string;
  code: string;
  displayName?: string | null;
  description?: string | null;
  module?: string | null;
  resource?: string | null;
  action?: string | null;
  sortOrder?: number;
};

export async function fetchUsers(params?: AdminListParams) {
  return apiFetchList<AdminUser>("/api/admin/users", { query: params });
}

export async function createUser(input: {
  name?: string | null;
  email: string;
  firstName?: string | null;
  lastName?: string | null;
  password?: string;
  passwordHash?: string;
  profileIds: string[];
  displayName?: string | null;
  phone?: string | null;
  cpf?: string | null;
  internalCode?: string | null;
  avatarUrl?: string | null;
  jobTitle?: string | null;
  department?: string | null;
  primaryBranchId?: string | null;
  isPdvUser?: boolean | null;
  isBackofficeUser?: boolean | null;
  status?: string | null;
}) {
  return apiFetchAction<AdminUser>("/api/admin/users", { method: "POST", body: input });
}

export async function setUserBranches(userId: string, branchIds: string[]) {
  return apiFetchAction<{ success: boolean }>(`/api/admin/users/${encodeURIComponent(userId)}/branches`, {
    method: "PUT",
    body: { branchIds }
  });
}

export async function fetchUser(userId: string) {
  return apiFetch<AdminUserDetail>(`/api/admin/users/${encodeURIComponent(userId)}`);
}

export async function updateUser(
  userId: string,
  input: Partial<
    Pick<
      AdminUserDetail,
      | "email"
      | "name"
      | "firstName"
      | "lastName"
      | "displayName"
      | "username"
      | "phone"
      | "cpf"
      | "internalCode"
      | "jobTitle"
      | "department"
      | "primaryBranchId"
      | "isPdvUser"
      | "isBackofficeUser"
      | "status"
      | "profileIds"
    >
  >
) {
  return apiFetchAction<AdminUserDetail>(`/api/admin/users/${encodeURIComponent(userId)}`, {
    method: "PATCH",
    body: input
  });
}

export async function fetchGroups(params?: Omit<AdminListParams, "q"> & { q?: string }) {
  return apiFetchList<AdminGroup>("/api/admin/groups", { query: params });
}

export async function fetchSellerProfileByUser(userId: string) {
  return apiFetch<AdminSellerProfile | null>(`/api/admin/seller-profiles/by-user/${encodeURIComponent(userId)}`);
}

export async function upsertSellerProfileByUser(
  userId: string,
  input: Partial<Pick<AdminSellerProfile, "commissionPercent" | "monthlyGoalAmount" | "notes">>
) {
  return apiFetchAction<AdminSellerProfile>(`/api/admin/seller-profiles/by-user/${encodeURIComponent(userId)}`, {
    method: "PUT",
    body: input
  });
}

export async function fetchGroup(id: string) {
  return apiFetch<AdminGroupDetail>(`/api/admin/groups/${encodeURIComponent(id)}`);
}

export async function updateGroupPermissions(input: { groupId: string; permissionCodes: string[] }) {
  return apiFetchAction<AdminGroupDetail>(`/api/admin/groups/${encodeURIComponent(input.groupId)}`,
    {
      method: "PUT",
      body: { permissionCodes: input.permissionCodes }
    }
  );
}

export async function fetchPermissions(params?: AdminListParams & { module?: string; resource?: string; action?: string }) {
  return apiFetchList<AdminPermission>("/api/admin/permissions", { query: params });
}

export async function setUserOverride(input: {
  userId: string;
  permissionCode: string;
  accessMode: "allow" | "deny" | "read_only" | "approval_required" | "limited";
}) {
  return apiFetchAction<any>(`/api/admin/users/${encodeURIComponent(input.userId)}/overrides`, {
    method: "POST",
    body: { permissionCode: input.permissionCode, accessMode: input.accessMode }
  });
}
