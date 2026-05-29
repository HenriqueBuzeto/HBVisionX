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
  const effective = getEffectivePermissions(user);
  return effective.includes(permission);
}

export function can(user: AuthUserContext, permission: PermissionKey, customerCtx?: CustomerAuthContext): AccessDecision {
  if (!hasPermission(user, permission)) {
    return { allowed: false, reason: "Perfil sem permissão para esta ação." };
  }

  if (permission.startsWith("customer.")) {
    const customerPermission = permission as CustomerPermission;

    if (customerCtx && !hasBranchAccess(user, customerCtx)) {
      return { allowed: false, reason: "Acesso bloqueado pelo escopo de filial." };
    }

    if (customerCtx?.customerStatus === "blocked" && customerPermission.startsWith("customer.edit")) {
      return { allowed: false, reason: "Cadastro bloqueado para edição." };
    }

    if (
      (customerCtx?.hasOpenFiscalOperation || customerCtx?.hasProtectedSaleFlow) &&
      customerPermission.startsWith("customer.edit")
    ) {
      return { allowed: false, reason: "Cliente protegido por operação fiscal/comercial em andamento." };
    }

    if (user.role === "portal_cliente") {
      // Portal: sem edição administrativa.
      const portalAllowed: CustomerPermission[] = [
        "customer.view.contact",
        "customer.edit.contact",
        "customer.view.address",
        "customer.edit.address"
      ];
      if (!portalAllowed.includes(customerPermission)) {
        return { allowed: false, reason: "Portal do cliente não pode alterar dados administrativos." };
      }
    }
  }

  return { allowed: true };
}

export function getFieldAccess(
  user: AuthUserContext,
  fieldPath: string,
  customerCtx?: CustomerAuthContext
): { mode: FieldAccessMode; reason?: string; requiresApproval?: boolean } {
  const policy = CUSTOMER_FIELD_POLICIES[fieldPath];
  if (!policy) {
    // deny-by-default para campos não mapeados
    return { mode: "hidden", reason: "Campo sem política explícita." };
  }

  if (policy.readPermission) {
    const readDecision = can(user, policy.readPermission, customerCtx);
    if (!readDecision.allowed) {
      return { mode: "hidden", reason: readDecision.reason };
    }
  }

  if (!policy.editPermission) return { mode: "read" };

  const editDecision = can(user, policy.editPermission, customerCtx);
  if (!editDecision.allowed) {
    if (policy.maskWhenNoSensitivePermission) {
      return { mode: "masked", reason: editDecision.reason };
    }
    return { mode: "read", reason: editDecision.reason };
  }

  if (policy.approvalRequired) {
    if (policy.sensitivePermission) {
      const sensitiveDecision = can(user, policy.sensitivePermission, customerCtx);
      if (!sensitiveDecision.allowed) {
        return {
          mode: "approval_required",
          reason: "Alteração sensível requer aprovação.",
          requiresApproval: true
        };
      }
    }
    return {
      mode: "edit_with_justification",
      reason: "Alteração sensível requer justificativa.",
      requiresApproval: true
    };
  }

  return { mode: "edit" };
}

export function requiresApprovalForChangedFields(changedFields: string[]): boolean {
  return changedFields.some((f) => {
    if ((SENSITIVE_CUSTOMER_FIELDS as readonly string[]).includes(f)) return true;
    const policy = CUSTOMER_FIELD_POLICIES[f];
    return Boolean(policy?.approvalRequired);
  });
}

