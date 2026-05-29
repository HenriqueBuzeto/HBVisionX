// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Hook mantido para compatibilidade mas retorna sempre true.
// Futuramente refazer RBAC do zero com nova arquitetura.

"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

const PERMISSION_COOKIE_NAME = "user_permissions";

type PermissionMap = Record<string, boolean>;

/**
 * Hook global para verificar permissões do usuário.
 * LEGACY_RBAC - Desativado: sempre retorna true (sem verificação de permissões)
 */
export function usePermissions() {
  const router = useRouter();
  const [permissions, setPermissions] = useState<PermissionMap>({});
  const [isLoaded, setIsLoaded] = useState(true); // LEGACY_RBAC - Já carregado

  // LEGACY_RBAC - Sempre retorna true (sem verificação de permissão)
  const can = useCallback(
    (module: string, action: string): boolean => {
      return true;
    },
    []
  );

  // LEGACY_RBAC - Sempre retorna true (sem verificação de permissão)
  const canModule = useCallback(
    (module: string): boolean => {
      return true;
    },
    []
  );

  return {
    can,
    canModule,
    permissions,
    isLoaded
  };
}
