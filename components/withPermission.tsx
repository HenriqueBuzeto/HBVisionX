// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. HOC mantido para compatibilidade mas sempre renderiza children.
// Futuramente refazer RBAC do zero com nova arquitetura.

"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { usePermissions } from "@/hooks/usePermissions";

interface WithPermissionProps {
  module: string;
  resource: string;
  action: string;
  fallback?: React.ReactNode;
}

/**
 * HOC para proteger componentes baseados em permissões.
 * LEGACY_RBAC - Desativado: sempre renderiza children (sem verificação de permissões)
 */
export function withPermission<P extends object>(
  WrappedComponent: React.ComponentType<P>,
  { module, resource, action, fallback }: WithPermissionProps
) {
  return function WithPermissionComponent(props: P) {
    // LEGACY_RBAC - Sempre renderiza children (sem verificação de permissão)
    return <WrappedComponent {...props} />;
  };
}

/**
 * Hook para verificar permissão e redirecionar se necessário.
 * LEGACY_RBAC - Desativado: sempre retorna true (sem verificação de permissões)
 */
export function useRequirePermission(module: string, resource: string, action: string) {
  return { can: true, isLoaded: true };
}
