import {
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

// Legacy UI adapters consume the effective server snapshot, never role defaults.
// Only explicitly reviewed aliases are mapped to canonical permissions.
const aliases: Partial<Record<PermissionKey, string>> = {
  "customer.view": "customers.view",
  "customer.create": "customers.create",
  "customer.edit": "customers.edit",
  "customer.delete": "customers.delete",
  "customer.inactivate": "customers.delete",
  "customer.export": "customers.export",
  "customer.view.general": "customers.view",
  "customer.edit.general": "customers.edit",
  "customer.view.contact": "customers.view",
  "customer.edit.contact": "customers.edit",
  "customer.view.address": "customers.view",
  "customer.edit.address": "customers.edit",
  "customer.view.financial": "customers.financial.view",
  "customer.edit.credit_limit": "customers.credit_limit.edit",
  "customer.block": "customers.block",
  "customer.unblock": "customers.block",
  "customer.view.internal_notes": "customers.sensitive_data.view"
};

export function hasPermission(user: AuthUserContext, permission: PermissionKey): boolean {
  const key = aliases[permission] ?? permission;
  const denied: readonly string[] = user.deniedPermissions ?? [];
  const granted: readonly string[] = user.extraPermissions ?? [];
  return !denied.includes(permission) && !denied.includes(key) && granted.includes(key);
}

export function can(user: AuthUserContext, permission: PermissionKey, customerCtx?: CustomerAuthContext): AccessDecision {
  if (!hasPermission(user, permission)) return { allowed: false, reason: "Permissão não concedida." };
  if (customerCtx && !hasBranchAccess(user, customerCtx)) return { allowed: false, reason: "Filial não autorizada." };
  return { allowed: true };
}

export function getFieldAccess(
  user: AuthUserContext,
  fieldPath: string,
  customerCtx?: CustomerAuthContext
): { mode: FieldAccessMode; reason?: string; requiresApproval?: boolean } {
  const policy = CUSTOMER_FIELD_POLICIES[fieldPath];
  if (!policy || !policy.readPermission || !can(user, policy.readPermission, customerCtx).allowed)
    return { mode: "hidden" };
  if (policy.sensitivePermission && !can(user, policy.sensitivePermission, customerCtx).allowed)
    return { mode: policy.maskWhenNoSensitivePermission ? "masked" : "read" };
  if (!policy.editPermission || !can(user, policy.editPermission, customerCtx).allowed)
    return { mode: "read" };
  return policy.approvalRequired ? { mode: "approval_required", requiresApproval: true } : { mode: "edit" };
}

export function requiresApprovalForChangedFields(changedFields: string[]): boolean {
  return changedFields.some(field => CUSTOMER_FIELD_POLICIES[field]?.approvalRequired || (SENSITIVE_CUSTOMER_FIELDS as readonly string[]).includes(field));
}
