// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Catálogo mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

import type { PermissionKey } from "./permissions";

export type PermissionRisk = "normal" | "danger";

export type PermissionCatalogItem = {
  key: PermissionKey;
  label: string;
  description?: string;
  risk?: PermissionRisk;
};

export type PermissionCatalogGroup = {
  id: string;
  label: string;
  items: PermissionCatalogItem[];
};

// LEGACY_RBAC - Catálogo vazio, não usado no fluxo ativo
// REMOVIDO: PERMISSION_CATALOG era uma lista hardcoded de permissões
// O backend deve ser a única fonte de verdade para permissões
// Permissões devem ser obtidas via GET /permissions/my
export const PERMISSION_CATALOG: PermissionCatalogGroup[] = [];
