import { can, hasPermission, requiresApprovalForChangedFields } from "@/features/registry/security/policyEngine";
import type { AuthUserContext, CustomerAuthContext, CustomerPermission, PermissionKey, UserRole, BranchScopeMode } from "@/features/registry/security/permissions";

function parseRole(input: string | null): UserRole {
  const role = (input ?? "").toLowerCase() as UserRole;
  const fallback: UserRole = "leitura";
  const accepted: UserRole[] = [
    "administrador",
    "gerente",
    "financeiro",
    "fiscal",
    "vendedor",
    "caixa",
    "recepcao",
    "atendimento",
    "supervisor",
    "auditor",
    "leitura",
    "portal_cliente"
  ];
  return accepted.includes(role) ? role : fallback;
}

function parseScope(input: string | null): BranchScopeMode {
  if (input === "global" || input === "group" || input === "local") return input;
  return "local";
}

export function parseAuthFromHeaders(headers: Headers): AuthUserContext {
  return {
    userId: headers.get("x-auth-user-id") ?? "anonymous",
    name: headers.get("x-auth-user-name") ?? "Anônimo",
    role: parseRole(headers.get("x-auth-user-role")),
    branchId: headers.get("x-auth-branch-id") ?? "Matriz",
    branchScopeMode: parseScope(headers.get("x-auth-branch-scope")),
    allowedBranchIds: (headers.get("x-auth-allowed-branches") ?? "")
      .split(",")
      .map((s) => s.trim())
      .filter(Boolean)
  };
}

export function requirePermission(
  auth: AuthUserContext,
  permission: PermissionKey,
  ctx?: CustomerAuthContext
) {
  const decision = can(auth, permission, ctx);
  return decision;
}

export function hasRolePermission(auth: AuthUserContext, permission: PermissionKey) {
  return hasPermission(auth, permission);
}

export function requiresApprovalByFields(changedFields: string[]) {
  return requiresApprovalForChangedFields(changedFields);
}

