// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Serviço mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

import { apiFetch, apiFetchAction, apiFetchList } from "@/lib/apiFetch";
import type { Permission, Profile, UserPermissionOverride } from "@/types/permissions";

export async function fetchMyPermissions() {
  return apiFetch<{ permissions: string[] }>("/api/permissions/my");
}

export async function fetchRolePermissions(roleId: string) {
  return apiFetch<{ permissions: string[] }>(`/api/permissions/roles/${encodeURIComponent(roleId)}`);
}

export async function fetchAllPermissions(params?: { module?: string; resource?: string; action?: string }) {
  return apiFetchList<Permission>("/api/permissions/all", { query: params });
}

export async function fetchRoles(params?: { page?: number; pageSize?: number }) {
  return apiFetchList<Profile>("/api/admin/groups", { query: params });
}

export async function setUserPermissionOverride(input: {
  userId: string;
  permissionId: string;
  granted: boolean;
  reason?: string;
}) {
  return apiFetchAction<UserPermissionOverride>(`/api/permissions/users/${encodeURIComponent(input.userId)}`, {
    method: "PUT",
    body: {
      permissionId: input.permissionId,
      granted: input.granted,
      reason: input.reason
    }
  });
}

export async function getUserPermissionOverrides(userId: string) {
  return apiFetchList<UserPermissionOverride>(`/api/permissions/users/${encodeURIComponent(userId)}`);
}
