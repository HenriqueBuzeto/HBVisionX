// Hook de permissões enterprise consumindo o SecurityProvider
"use client";

import { useSecurity } from "@/components/providers/SecurityProvider";
import { useCallback } from "react";

export function usePermissions() {
  const security = useSecurity();

  const can = useCallback(
    (moduleOrCode: string, action?: string): boolean => {
      if (!security.isLoaded) return false;
      if (security.isTenantDirector) return true;

      if (action) {
        const fullCode = `${moduleOrCode}.${action}`.toLowerCase();
        return security.can(fullCode);
      }

      return security.can(moduleOrCode);
    },
    [security]
  );

  const canModule = useCallback(
    (moduleName: string): boolean => {
      if (!security.isLoaded) return false;
      if (security.isTenantDirector) return true;
      return security.can(moduleName);
    },
    [security]
  );

  return {
    can,
    canModule,
    isLoaded: security.isLoaded,
    isTenantDirector: security.isTenantDirector,
    security
  };
}
