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
  | "admin.users.manage"
  | "admin.profiles.manage"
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
  "admin.users.manage",
  "admin.profiles.manage",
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

// LEGACY_RBAC - ROLE_PERMISSIONS vazio, não usado no fluxo ativo
// REMOVIDO: ROLE_PERMISSIONS era uma lista hardcoded de mapeamento role → permissions
// O backend deve ser a única fonte de verdade para permissões
// Permissões devem ser obtidas via GET /permissions/my, calculadas pelo PermissionService (profile + overrides)
export const ROLE_PERMISSIONS: Record<UserRole, PermissionKey[]> = {} as Record<UserRole, PermissionKey[]>;

export type AuthUserContext = {
  userId: string;
  name: string;
  role: UserRole;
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

