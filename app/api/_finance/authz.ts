import type { AuthUserContext, UserRole } from "@/features/registry/security/permissions";
import { parseAuthFromHeaders } from "@/app/api/_registry/authz";

export type FinancePermission =
  | "finance.view"
  | "cash.open"
  | "cash.close"
  | "cash.movement.create"
  | "cash.reopen";

const ROLE_FINANCE_PERMISSIONS: Record<UserRole, FinancePermission[]> = {
  administrador: ["finance.view", "cash.open", "cash.close", "cash.movement.create", "cash.reopen"],
  gerente: ["finance.view", "cash.open", "cash.close", "cash.movement.create", "cash.reopen"],
  financeiro: ["finance.view", "cash.open", "cash.close", "cash.movement.create", "cash.reopen"],
  caixa: ["finance.view", "cash.open", "cash.close", "cash.movement.create"],
  supervisor: ["finance.view", "cash.open", "cash.close", "cash.movement.create", "cash.reopen"],
  fiscal: ["finance.view"],
  vendedor: ["finance.view"],
  recepcao: ["finance.view"],
  atendimento: ["finance.view"],
  auditor: ["finance.view"],
  leitura: ["finance.view"],
  portal_cliente: []
};

export type FinanceAccessDecision = { allowed: boolean; reason?: string };

export function getFinanceAuth(request: Request): AuthUserContext {
  return parseAuthFromHeaders(request.headers);
}

export function requireFinancePermission(auth: AuthUserContext, permission: FinancePermission): FinanceAccessDecision {
  const allowed = (ROLE_FINANCE_PERMISSIONS[auth.role] ?? []).includes(permission);
  return allowed ? { allowed: true } : { allowed: false, reason: "Perfil sem permissão para esta ação." };
}
