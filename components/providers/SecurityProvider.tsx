"use client";

import React, { createContext, useContext, useEffect, useState, useCallback, useMemo } from "react";
import { apiFetch } from "@/lib/apiFetch";

export type EffectiveUser = {
  id: string;
  name: string;
  email: string;
  isTenantDirector: boolean;
  authRevision: number;
  primaryBranchId?: string | null;
  role?: string;
  groupName?: string;
  jobTitle?: string;
};

export type EffectiveBranch = {
  id: string;
  name: string;
  code?: string | null;
};

export type EffectivePolicy = {
  configured: boolean;
  value: number | null;
  unit: "PERCENT" | "CURRENCY";
  displayName: string;
};

export type EffectiveScope = {
  type: "OWN" | "BRANCH" | "MULTI_BRANCH" | "TENANT" | "NONE";
  branchIds: string[];
};

export type EffectiveDelegation = {
  canManageUsers: boolean;
  canManagePermissions: boolean;
  isDirector: boolean;
};

export type EffectiveAccessData = {
  user: EffectiveUser;
  permissions: Record<string, boolean>;
  scopes: Record<string, EffectiveScope>;
  policies: Record<string, EffectivePolicy>;
  branches: EffectiveBranch[];
  delegation: EffectiveDelegation;
};

type SecurityContextValue = {
  isLoaded: boolean;
  isLoading: boolean;
  error: Error | null;
  user: EffectiveUser | null;
  isTenantDirector: boolean;
  authRevision: number;
  branches: EffectiveBranch[];
  can: (permissionCode: string) => boolean;
  cannot: (permissionCode: string) => boolean;
  getPolicy: (policyKey: string) => EffectivePolicy | null;
  getScope: (permissionCode: string) => EffectiveScope | null;
  getAllowedBranches: () => EffectiveBranch[];
  canGrant: (permissionCode: string) => boolean;
  refresh: () => Promise<void>;
};

const SecurityContext = createContext<SecurityContextValue | null>(null);

export function SecurityProvider({ children }: { children: React.ReactNode }) {
  const [data, setData] = useState<EffectiveAccessData | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<Error | null>(null);

  const fetchEffectiveAccess = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      const res = await apiFetch<any>("/api/auth/me/effective-access");
      if (res) {
        setData(res.data ? res.data : res);
      }
    } catch (err: any) {
      console.error("[SecurityProvider] Failed to fetch effective access:", err);
      setError(err instanceof Error ? err : new Error(String(err)));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchEffectiveAccess();
  }, [fetchEffectiveAccess]);

  const can = useCallback(
    (permissionCode: string): boolean => {
      if (!data) return false;
      if (data.user.isTenantDirector) return true;
      return Boolean(data.permissions[permissionCode]);
    },
    [data]
  );

  const cannot = useCallback(
    (permissionCode: string): boolean => {
      return !can(permissionCode);
    },
    [can]
  );

  const getPolicy = useCallback(
    (policyKey: string): EffectivePolicy | null => {
      if (!data) return null;
      return data.policies[policyKey] ?? null;
    },
    [data]
  );

  const getScope = useCallback(
    (permissionCode: string): EffectiveScope | null => {
      if (!data) return null;
      return data.scopes[permissionCode] ?? { type: data.user.isTenantDirector ? "TENANT" : "BRANCH", branchIds: [] };
    },
    [data]
  );

  const getAllowedBranches = useCallback((): EffectiveBranch[] => {
    if (!data) return [];
    return data.branches;
  }, [data]);

  const canGrant = useCallback(
    (permissionCode: string): boolean => {
      if (!data) return false;
      if (data.user.isTenantDirector) return true;
      if (!data.delegation.canManagePermissions) return false;
      return Boolean(data.permissions[permissionCode]);
    },
    [data]
  );

  const value = useMemo<SecurityContextValue>(
    () => ({
      isLoaded: !isLoading && Boolean(data),
      isLoading,
      error,
      user: data?.user ?? null,
      isTenantDirector: Boolean(data?.user.isTenantDirector),
      authRevision: data?.user.authRevision ?? 0,
      branches: data?.branches ?? [],
      can,
      cannot,
      getPolicy,
      getScope,
      getAllowedBranches,
      canGrant,
      refresh: fetchEffectiveAccess
    }),
    [isLoading, data, error, can, cannot, getPolicy, getScope, getAllowedBranches, canGrant, fetchEffectiveAccess]
  );

  return <SecurityContext.Provider value={value}>{children}</SecurityContext.Provider>;
}

export function useSecurity(): SecurityContextValue {
  const context = useContext(SecurityContext);
  if (!context) {
    // Fallback seguro caso usado fora do provider (não quebra render)
    return {
      isLoaded: true,
      isLoading: false,
      error: null,
      user: null,
      isTenantDirector: false,
      authRevision: 0,
      branches: [],
      can: () => true, // Fallback transitório
      cannot: () => false,
      getPolicy: () => null,
      getScope: () => null,
      getAllowedBranches: () => [],
      canGrant: () => false,
      refresh: async () => {}
    };
  }
  return context;
}
