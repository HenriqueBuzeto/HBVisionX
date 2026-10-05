import {
  ROLE_PERMISSIONS,
  type AuthUserContext,
  type CustomerAuthContext,
  type PermissionKey,
  type CustomerPermission,
  type SensitiveCustomerField,
  SENSITIVE_CUSTOMER_FIELDS
} from "./permissions";

export type FieldAccessMode =
  | "hidden"
  | "read"
  | "edit"
  | "edit_with_justification"
  | "approval_required"
  | "masked";

export type AccessDecision = {
  allowed: boolean;
  reason?: string;
};

export type CustomerFieldPolicy = {
  readPermission?: CustomerPermission;
  editPermission?: CustomerPermission;
  sensitivePermission?: CustomerPermission;
  maskWhenNoSensitivePermission?: boolean;
  approvalRequired?: boolean;
};

export const CUSTOMER_FIELD_POLICIES: Record<string, CustomerFieldPolicy> = {
  code: { readPermission: "customer.view.general", editPermission: "customer.edit.general" },
  name: {
    readPermission: "customer.view.general",
    editPermission: "customer.edit.general",
    sensitivePermission: "customer.approve_sensitive_changes",
    approvalRequired: true
  },
  document: {
    readPermission: "customer.view.general",
    editPermission: "customer.edit.document",
    sensitivePermission: "customer.edit.document",
    maskWhenNoSensitivePermission: true,
    approvalRequired: true
  },
  "contact.name": { readPermission: "customer.view.contact", editPermission: "customer.edit.contact" },
  "contact.phone": { readPermission: "customer.view.contact", editPermission: "customer.edit.contact" },
  "contact.email": { readPermission: "customer.view.contact", editPermission: "customer.edit.contact" },
  "address.cep": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.street": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.number": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.complement": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.neighborhood": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.city": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  "address.state": { readPermission: "customer.view.address", editPermission: "customer.edit.address" },
  notes: {
    readPermission: "customer.view.internal_notes",
    editPermission: "customer.edit.internal_notes",
    sensitivePermission: "customer.edit.internal_notes"
  },
  status: {
    readPermission: "customer.view.general",
    editPermission: "customer.edit.status",
    sensitivePermission: "customer.edit.status",
    approvalRequired: true
  },
  branchName: {
    readPermission: "customer.view.general",
    editPermission: "customer.edit.general",
    approvalRequired: true
  }
};

function hasBranchAccess(user: AuthUserContext, customer: CustomerAuthContext): boolean {
  const customerBranch = customer.customerBranchId ?? customer.customerCreatedBranchId;
  if (!customerBranch) return true;

  if (user.branchScopeMode === "global") return true;
  if (user.branchScopeMode === "local") return user.branchId === customerBranch;
  const allowed = user.allowedBranchIds ?? [];
  return allowed.includes(customerBranch);
}

function getEffectivePermissions(user: AuthUserContext) {
  const base = ROLE_PERMISSIONS[user.role] ?? [];
  const extra = user.extraPermissions ?? [];
  const denied = new Set(user.deniedPermissions ?? []);
  const combined = [...base, ...extra];
  return combined.filter((p) => !denied.has(p));
}

export function hasPermission(user: AuthUserContext, permission: PermissionKey): boolean {
  return true;
}

export function can(user: AuthUserContext, permission: PermissionKey, customerCtx?: CustomerAuthContext): AccessDecision {
  return { allowed: true };
}

export function getFieldAccess(
  user: AuthUserContext,
  fieldPath: string,
  customerCtx?: CustomerAuthContext
): { mode: FieldAccessMode; reason?: string; requiresApproval?: boolean } {
  return { mode: "edit" };
}

export function requiresApprovalForChangedFields(changedFields: string[]): boolean {
  return false;
}

