"use client";

import * as React from "react";
import { useCallback, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  fetchMyPermissions,
  fetchRolePermissions,
  fetchAllPermissions,
  setUserPermissionOverride,
  getUserPermissionOverrides,
  fetchRoles,
} from "@/services/permissionsService";
import type { UserPermissionState, Permission, Profile, UserPermissionOverride } from "@/types/permissions";

const PERMISSIONS_QUERY_KEY = ["permissions"];
const ROLES_QUERY_KEY = ["roles"];

export function useUserPermissions(userId: string | null | undefined) {
  const queryClient = useQueryClient();
  const [state, setState] = useState<UserPermissionState>({
    selectedRoleId: "",
    rolePermissions: {},
    overrides: {},
    isDirty: false
  });

  // Buscar todos os perfis disponíveis
  const rolesQuery = useQuery({
    queryKey: ROLES_QUERY_KEY,
    queryFn: () => fetchRoles({ pageSize: 200 }),
    staleTime: 10_000,
  });

  // Buscar todas as permissões disponíveis
  const permissionsQuery = useQuery({
    queryKey: PERMISSIONS_QUERY_KEY,
    queryFn: () => fetchAllPermissions(),
    staleTime: 10_000,
  });

  // Buscar permissões do perfil selecionado
  const rolePermissionsQuery = useQuery({
    queryKey: ["role-permissions", state.selectedRoleId],
    queryFn: () => fetchRolePermissions(state.selectedRoleId),
    enabled: !!state.selectedRoleId,
    staleTime: 10_000,
  });

  // Buscar overrides do usuário
  const userOverridesQuery = useQuery({
    queryKey: ["user-overrides", userId],
    queryFn: () => getUserPermissionOverrides(userId as string),
    enabled: !!userId,
    staleTime: 10_000,
  });

  // Mutation para salvar overrides
  const saveOverridesMutation = useMutation({
    mutationFn: async (overrides: Record<string, boolean>) => {
      if (!userId) throw new Error("User ID is required");

      const permissionIdMap = new Map<string, string>();
      permissionsQuery.data?.items?.forEach((p: Permission) => {
        permissionIdMap.set(p.code, p.id);
      });

      const promises = Object.entries(overrides).map(([code, granted]) => {
        const permissionId = permissionIdMap.get(code);
        if (!permissionId) return Promise.resolve();
        return setUserPermissionOverride({
          userId,
          permissionId,
          granted,
          reason: "Alteração manual de permissão"
        });
      });

      await Promise.all(promises);
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["user-overrides", userId] });
      setState((prev) => ({ ...prev, isDirty: false }));
    },
  });

  // Carregar permissões do perfil selecionado
  const loadRolePermissions = useCallback((roleId: string) => {
    setState((prev) => ({
      ...prev,
      selectedRoleId: roleId,
      rolePermissions: {},
      overrides: {},
      isDirty: false
    }));
  }, []);

  // Atualizar quando as permissões do perfil são carregadas
  React.useEffect(() => {
    if (rolePermissionsQuery.data?.permissions) {
      const rolePerms: Record<string, boolean> = {};
      rolePermissionsQuery.data.permissions.forEach((code: string) => {
        rolePerms[code] = true;
      });
      setState((prev) => ({
        ...prev,
        rolePermissions: rolePerms
      }));
    }
  }, [rolePermissionsQuery.data]);

  // Atualizar quando os overrides do usuário são carregados
  React.useEffect(() => {
    if (userOverridesQuery.data) {
      const overrides: Record<string, boolean> = {};
      const permissionCodeMap = new Map<string, string>();
      permissionsQuery.data?.items?.forEach((p: Permission) => {
        permissionCodeMap.set(p.id, p.code);
      });
      userOverridesQuery.data.items?.forEach((override: UserPermissionOverride) => {
        const code = permissionCodeMap.get(override.permissionId);
        if (code) {
          overrides[code] = override.granted;
        }
      });
      setState((prev) => ({
        ...prev,
        overrides
      }));
    }
  }, [userOverridesQuery.data, permissionsQuery.data]);

  // Alternar permissão
  const togglePermission = useCallback((permissionCode: string) => {
    setState((prev) => {
      const currentValue = prev.overrides[permissionCode] ?? prev.rolePermissions[permissionCode] ?? false;
      const newOverrides = { ...prev.overrides, [permissionCode]: !currentValue };
      return {
        ...prev,
        overrides: newOverrides,
        isDirty: true
      };
    });
  }, []);

  // Marcar todas as permissões de um módulo
  const markAllModulePermissions = useCallback((module: string, granted: boolean) => {
    setState((prev) => {
      const newOverrides = { ...prev.overrides };
      permissionsQuery.data?.items?.forEach((p: Permission) => {
        if (p.module === module) {
          newOverrides[p.code] = granted;
        }
      });
      return {
        ...prev,
        overrides: newOverrides,
        isDirty: true
      };
    });
  }, [permissionsQuery.data]);

  // Marcar todas as permissões de um submódulo
  const markAllSubmodulePermissions = useCallback((module: string, resource: string, granted: boolean) => {
    setState((prev) => {
      const newOverrides = { ...prev.overrides };
      permissionsQuery.data?.items?.forEach((p: Permission) => {
        if (p.module === module && p.resource === resource) {
          newOverrides[p.code] = granted;
        }
      });
      return {
        ...prev,
        overrides: newOverrides,
        isDirty: true
      };
    });
  }, [permissionsQuery.data]);

  // Redefinir para o perfil base
  const resetToRolePermissions = useCallback(() => {
    setState((prev) => ({
      ...prev,
      overrides: {},
      isDirty: false
    }));
  }, []);

  // Salvar overrides
  const saveOverrides = useCallback(async () => {
    await saveOverridesMutation.mutateAsync(state.overrides);
  }, [state.overrides, saveOverridesMutation]);

  // Calcular permissões efetivas (considerando overrides)
  const effectivePermissions = useMemo(() => {
    const effective: Record<string, boolean> = {};
    Object.keys(state.rolePermissions).forEach((code) => {
      effective[code] = state.overrides[code] ?? state.rolePermissions[code];
    });
    return effective;
  }, [state.rolePermissions, state.overrides]);

  // Contar permissões customizadas
  const customizedCount = useMemo(() => {
    return Object.keys(state.overrides).filter(
      (code) => state.overrides[code] !== state.rolePermissions[code]
    ).length;
  }, [state.overrides, state.rolePermissions]);

  // Obter perfil selecionado
  const selectedRole = useMemo(() => {
    return rolesQuery.data?.items?.find((r) => r.id === state.selectedRoleId) ?? null;
  }, [rolesQuery.data?.items, state.selectedRoleId]);

  return {
    // Estado
    state,
    effectivePermissions,
    selectedRole,
    customizedCount,

    // Queries
    roles: rolesQuery.data?.items ?? [],
    permissions: permissionsQuery.data?.items ?? [],
    isLoading: rolesQuery.isLoading || permissionsQuery.isLoading,
    error: rolesQuery.error ?? permissionsQuery.error,

    // Ações
    loadRolePermissions,
    togglePermission,
    markAllModulePermissions,
    markAllSubmodulePermissions,
    resetToRolePermissions,
    saveOverrides,
    isSaving: saveOverridesMutation.isPending,
    saveError: saveOverridesMutation.error,
  };
}
