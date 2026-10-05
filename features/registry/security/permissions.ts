// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Tipos mantidos para compatibilidade mas não são usados no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

export type UserRole =
  | "administrador"
  | "gerente"
  | "financeiro"
  | "fiscal"
  | "vendedor"
  | "caixa"
  | "recepcao"
  | "atendimento"
  | "supervisor"
  | "auditor"
  | "leitura"
  | "portal_cliente";

export type BranchScopeMode = "local" | "group" | "global";

export type AdminPermission =
  | "admin.access"
  | "admin.users.view"
  | "admin.users.manage"
  | "admin.groups.view"
  | "admin.groups.manage"
  | "admin.profiles.manage"
  | "admin.permissions.view"
  | "admin.permissions.manage"
  | "admin.audit.view"
  | "admin.logs.view"
  | "admin.security.policies.manage"
  | "admin.sessions.manage"
  | "admin.user_overrides.manage"
  | "admin.permission_changes.view"
  | "admin.data_migration.manage"
  | "admin.company.update"
  | "admin.branches.update"
  | "admin.tax_regime.update"
  | "admin.integrations.manage"
  | "admin.webhooks.manage"
  | "admin.api_keys.manage"
  | "admin.backup.manage"
  | "admin.monitoring.view";

export type StockPermission =
  | "stock.adjustments.create"
  | "stock.adjustments.approve"
  | "stock.adjustments.reject";

export const ALL_ADMIN_PERMISSIONS: AdminPermission[] = [
  "admin.access",
  "admin.users.view",
  "admin.users.manage",
  "admin.groups.view",
  "admin.groups.manage",
  "admin.profiles.manage",
  "admin.permissions.view",
  "admin.permissions.manage",
  "admin.audit.view",
  "admin.logs.view",
  "admin.security.policies.manage",
  "admin.sessions.manage",
  "admin.user_overrides.manage",
  "admin.permission_changes.view",
  "admin.data_migration.manage",
  "admin.company.update",
  "admin.branches.update",
  "admin.tax_regime.update",
  "admin.integrations.manage",
  "admin.webhooks.manage",
  "admin.api_keys.manage",
  "admin.backup.manage",
  "admin.monitoring.view"
];

export const ALL_STOCK_PERMISSIONS: StockPermission[] = [
  "stock.adjustments.create",
  "stock.adjustments.approve",
  "stock.adjustments.reject"
];

export type PermissionKey = CustomerPermission | AdminPermission | StockPermission;

export type CustomerPermission =
  | "customer.view"
  | "customer.create"
  | "customer.edit"
  | "customer.delete"
  | "customer.inactivate"
  | "customer.export"
  | "customer.import"
  | "customer.view.general"
  | "customer.edit.general"
  | "customer.view.contact"
  | "customer.edit.contact"
  | "customer.view.address"
  | "customer.edit.address"
  | "customer.view.fiscal"
  | "customer.edit.fiscal"
  | "customer.view.commercial"
  | "customer.edit.commercial"
  | "customer.view.financial"
  | "customer.edit.financial"
  | "customer.view.optical"
  | "customer.edit.optical"
  | "customer.view.attachments"
  | "customer.edit.attachments"
  | "customer.view.internal_notes"
  | "customer.edit.internal_notes"
  | "customer.view.audit"
  | "customer.view.history"
  | "customer.edit.document"
  | "customer.edit.credit_limit"
  | "customer.edit.price_table"
  | "customer.edit.payment_terms"
  | "customer.edit.status"
  | "customer.block"
  | "customer.unblock"
  | "customer.merge"
  | "customer.approve_sensitive_changes";

export const ALL_CUSTOMER_PERMISSIONS: CustomerPermission[] = [
  "customer.view",
  "customer.create",
  "customer.edit",
  "customer.delete",
  "customer.inactivate",
  "customer.export",
  "customer.import",
  "customer.view.general",
  "customer.edit.general",
  "customer.view.contact",
  "customer.edit.contact",
  "customer.view.address",
  "customer.edit.address",
  "customer.view.fiscal",
  "customer.edit.fiscal",
  "customer.view.commercial",
  "customer.edit.commercial",
  "customer.view.financial",
  "customer.edit.financial",
  "customer.view.optical",
  "customer.edit.optical",
  "customer.view.attachments",
  "customer.edit.attachments",
  "customer.view.internal_notes",
  "customer.edit.internal_notes",
  "customer.view.audit",
  "customer.view.history",
  "customer.edit.document",
  "customer.edit.credit_limit",
  "customer.edit.price_table",
  "customer.edit.payment_terms",
  "customer.edit.status",
  "customer.block",
  "customer.unblock",
  "customer.merge",
  "customer.approve_sensitive_changes"
];

export const ROLE_PERMISSIONS: Record<UserRole, PermissionKey[]> = {
  administrador: [
    ...ALL_ADMIN_PERMISSIONS,
    ...ALL_CUSTOMER_PERMISSIONS,
    ...ALL_STOCK_PERMISSIONS
  ],
  gerente: [
    ...ALL_CUSTOMER_PERMISSIONS,
    ...ALL_STOCK_PERMISSIONS
  ],
  financeiro: [
    "customer.view",
    "customer.view.financial",
    "customer.edit.financial"
  ],
  fiscal: [],
  vendedor: [],
  caixa: [],
  recepcao: [],
  atendimento: [],
  supervisor: [],
  auditor: [],
  leitura: [],
  portal_cliente: []
} as Record<UserRole, PermissionKey[]>;

export type AuthUserContext = {
  userId: string;
  name: string;
  role: UserRole;
  groupName?: string;
  jobTitle?: string;
  isTenantDirector?: boolean;
  branchId: string;
  branchScopeMode: BranchScopeMode;
  allowedBranchIds?: string[];
  isPortalOwner?: boolean;
  /** Permissões adicionais vindas de perfis vinculados ou exceções por usuário. */
  extraPermissions?: PermissionKey[];
  /** Permissões negadas explicitamente (override deny) para o usuário. */
  deniedPermissions?: PermissionKey[];
};

export type CustomerAuthContext = {
  customerId?: string;
  customerBranchId?: string;
  customerCreatedBranchId?: string;
  customerStatus?: "active" | "inactive" | "blocked";
  hasOpenFiscalOperation?: boolean;
  hasProtectedSaleFlow?: boolean;
};

export const SENSITIVE_CUSTOMER_FIELDS = [
  "document",
  "name",
  "status",
  "creditLimit",
  "priceTable",
  "paymentTerms",
  "branchName",
  "notes",
  "fiscal.ie",
  "fiscal.im"
] as const;

export type SensitiveCustomerField = (typeof SENSITIVE_CUSTOMER_FIELDS)[number];

export function getEffectivePermissions(auth: AuthUserContext): PermissionKey[] {
  if (auth.isPortalOwner || auth.role === "administrador") {
    return Array.from(new Set([...ALL_ADMIN_PERMISSIONS, ...ALL_CUSTOMER_PERMISSIONS, ...ALL_STOCK_PERMISSIONS]));
  }
  const base = ROLE_PERMISSIONS[auth.role] || [];
  const extras = auth.extraPermissions || [];
  const denied = new Set(auth.deniedPermissions || []);
  const merged = new Set([...base, ...extras]);
  return Array.from(merged).filter((p) => !denied.has(p));
}
