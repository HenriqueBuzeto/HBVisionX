"use client";

import { useCallback, useMemo } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  createUser,
  fetchUser,
  fetchSellerProfileByUser,
  fetchGroups,
  fetchGroup,
  fetchPermissions,
  fetchUsers,
  setUserOverride,
  updateUser,
  upsertSellerProfileByUser,
  updateGroupPermissions,
  type AdminGroup,
  type AdminGroupDetail,
  type AdminListParams,
  type AdminPermission,
  type AdminUser,
  type AdminUserDetail,
  type AdminSellerProfile
} from "./api";

export const adminRbacQueryKeys = {
  users: (params?: AdminListParams) => ["admin", "rbac", "users", params ?? {}] as const,
  user: (userId: string) => ["admin", "rbac", "users", userId] as const,
  sellerProfile: (userId: string) => ["admin", "rbac", "seller-profiles", userId] as const,
  groups: (params?: Omit<AdminListParams, "q"> & { q?: string }) => ["admin", "rbac", "groups", params ?? {}] as const,
  group: (groupId: string) => ["admin", "rbac", "groups", groupId] as const,
  permissions: (params?: AdminListParams & { module?: string; resource?: string; action?: string }) =>
    ["admin", "rbac", "permissions", params ?? {}] as const
};

const RBAC_QUERY_DEFAULTS = {
  staleTime: 10_000,
  gcTime: 5 * 60_000
} as const;

export function useUsers(params?: AdminListParams, options?: { enabled?: boolean }) {
  const mergedParams = useMemo(() => ({ pageSize: 200, ...(params ?? {}) }), [params]);

  const query = useQuery({
    queryKey: adminRbacQueryKeys.users(mergedParams),
    queryFn: () => fetchUsers(mergedParams),
    enabled: options?.enabled ?? true,
    ...RBAC_QUERY_DEFAULTS
  });

  return {
    data: query.data ?? null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function useSellerProfile(userId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(userId) && (options?.enabled ?? true);

  const query = useQuery({
    queryKey: userId ? adminRbacQueryKeys.sellerProfile(userId) : (["admin", "rbac", "seller-profiles", "__none__"] as const),
    queryFn: () => fetchSellerProfileByUser(userId as string),
    enabled,
    ...RBAC_QUERY_DEFAULTS
  });

  if (!userId) {
    return {
      data: null,
      loading: false,
      fetching: false,
      error: null,
      reload: async () => {}
    };
  }

  return {
    data: (query.data ?? null) as AdminSellerProfile | null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function useUser(userId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(userId) && (options?.enabled ?? true);

  const query = useQuery({
    queryKey: userId ? adminRbacQueryKeys.user(userId) : (["admin", "rbac", "users", "__none__"] as const),
    queryFn: () => fetchUser(userId as string),
    enabled,
    ...RBAC_QUERY_DEFAULTS
  });

  if (!userId) {
    return {
      data: null,
      loading: false,
      fetching: false,
      error: null,
      reload: async () => {}
    };
  }

  return {
    data: (query.data ?? null) as AdminUserDetail | null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function useGroups(params?: Omit<AdminListParams, "q"> & { q?: string }, options?: { enabled?: boolean }) {
  const mergedParams = useMemo(() => ({ pageSize: 200, ...(params ?? {}) }), [params]);

  const query = useQuery({
    queryKey: adminRbacQueryKeys.groups(mergedParams),
    queryFn: () => fetchGroups(mergedParams),
    enabled: options?.enabled ?? true,
    ...RBAC_QUERY_DEFAULTS
  });

  return {
    data: query.data ?? null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function useGroup(groupId: string | null | undefined, options?: { enabled?: boolean }) {
  const enabled = Boolean(groupId) && (options?.enabled ?? true);

  const query = useQuery({
    queryKey: groupId ? adminRbacQueryKeys.group(groupId) : (["admin", "rbac", "groups", "__none__"] as const),
    queryFn: () => fetchGroup(groupId as string),
    enabled,
    ...RBAC_QUERY_DEFAULTS
  });

  if (!groupId) {
    return {
      data: null,
      loading: false,
      error: null,
      reload: async () => {}
    };
  }

  return {
    data: query.data ?? null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function usePermissions(
  params?: AdminListParams & { module?: string; resource?: string; action?: string },
  options?: { enabled?: boolean }
) {
  const mergedParams = useMemo(() => ({ pageSize: 200, ...(params ?? {}) }), [params]);

  const query = useQuery({
    queryKey: adminRbacQueryKeys.permissions(mergedParams),
    queryFn: () => fetchPermissions(mergedParams),
    enabled: options?.enabled ?? true,
    ...RBAC_QUERY_DEFAULTS
  });

  return {
    data: query.data ?? null,
    loading: query.isLoading,
    fetching: query.isFetching,
    error: (query.error as any) ?? null,
    reload: async () => {
      await query.refetch();
    }
  };
}

export function useUserActions() {
  const queryClient = useQueryClient();

  const createMutation = useMutation({
    mutationFn: async (input: {
      email: string;
      firstName: string;
      lastName: string;
      password: string;
      profileIds: string[];
    }) => {
      return await createUser(input);
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.users() });
    }
  });

  const sellerProfileMutation = useMutation({
    mutationFn: async (input: {
      userId: string;
      patch: Partial<Pick<AdminSellerProfile, "commissionPercent" | "monthlyGoalAmount" | "notes">>;
    }) => {
      return await upsertSellerProfileByUser(input.userId, input.patch);
    },
    onSuccess: async (_result, vars) => {
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.sellerProfile(vars.userId) });
    }
  });

  const overrideMutation = useMutation({
    mutationFn: async (input: {
      userId: string;
      permissionCode: string;
      accessMode: "allow" | "deny" | "read_only" | "approval_required" | "limited";
    }) => {
      return await setUserOverride(input);
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.users() });
    }
  });

  const updateMutation = useMutation({
    mutationFn: async (input: {
      userId: string;
      patch: Partial<
        Pick<
          AdminUserDetail,
          | "email"
          | "name"
          | "firstName"
          | "lastName"
          | "displayName"
          | "username"
          | "phone"
          | "cpf"
          | "internalCode"
          | "jobTitle"
          | "department"
          | "primaryBranchId"
          | "isPdvUser"
          | "isBackofficeUser"
          | "status"
          | "profileIds"
        >
      >;
    }) => {
      return await updateUser(input.userId, input.patch);
    },
    onSuccess: async (result) => {
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.users() });
      const userId = result?.data?.id;
      if (userId) {
        await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.user(userId) });
      }
    }
  });

  const create = useCallback(async (input: {
    email: string;
    firstName: string;
    lastName: string;
    password: string;
    profileIds: string[];
  }) => {
    return await createMutation.mutateAsync(input);
  }, [createMutation]);

  const saveOverride = useCallback(async (input: {
    userId: string;
    permissionCode: string;
    accessMode: "allow" | "deny" | "read_only" | "approval_required" | "limited";
  }) => {
    return await overrideMutation.mutateAsync(input);
  }, [overrideMutation]);

  const update = useCallback(
    async (input: {
      userId: string;
      patch: Partial<
        Pick<
          AdminUserDetail,
          | "email"
          | "name"
          | "firstName"
          | "lastName"
          | "displayName"
          | "username"
          | "phone"
          | "cpf"
          | "internalCode"
          | "jobTitle"
          | "department"
          | "primaryBranchId"
          | "isPdvUser"
          | "isBackofficeUser"
          | "status"
          | "profileIds"
        >
      >;
    }) => {
      return await updateMutation.mutateAsync(input);
    },
    [updateMutation]
  );

  const saveSellerProfile = useCallback(async (input: {
    userId: string;
    patch: Partial<Pick<AdminSellerProfile, "commissionPercent" | "monthlyGoalAmount" | "notes">>;
  }) => {
    return await sellerProfileMutation.mutateAsync(input);
  }, [sellerProfileMutation]);

  return useMemo(() => ({ create, saveOverride, update, saveSellerProfile }), [create, saveOverride, update, saveSellerProfile]);
}

export function useGroupActions() {
  const queryClient = useQueryClient();

  const updateMutation = useMutation({
    mutationFn: async (input: { groupId: string; permissionCodes: string[] }) => {
      return await updateGroupPermissions(input);
    },
    onSuccess: async (result, vars) => {
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.groups() });
      await queryClient.invalidateQueries({ queryKey: adminRbacQueryKeys.group(vars.groupId) });
    }
  });

  const updatePermissions = useCallback(async (input: { groupId: string; permissionCodes: string[] }) => {
    return await updateMutation.mutateAsync(input);
  }, [updateMutation]);

  return useMemo(() => ({ updatePermissions }), [updatePermissions]);
}

export type { AdminUser, AdminUserDetail, AdminSellerProfile, AdminGroup, AdminGroupDetail, AdminPermission };
