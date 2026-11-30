"use client";

import React, { createContext, useContext, useEffect, useState, useCallback, useMemo, useRef } from "react";
import { apiFetch } from "@/lib/apiFetch";
import { useAuth } from "./AuthProvider";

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
  const { user: authUser, loading: authLoading } = useAuth();
  const userId = authUser?.userId;
  const requestVersion = useRef(0);
  const [data, setData] = useState<EffectiveAccessData | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<Error | null>(null);

  const fetchEffectiveAccess = useCallback(async () => {
    const version = ++requestVersion.current;
    setData(null);
    if (!userId || authLoading) { setIsLoading(authLoading); setError(null); return; }
    try {
      setIsLoading(true);
      setError(null);
      const res = await apiFetch<any>("/api/auth/me/effective-access");
      const snapshot = res?.data ?? res;
      if (snapshot?.user?.id !== userId || !snapshot.permissions || !snapshot.policies || !snapshot.scopes || !snapshot.delegation || !Array.isArray(snapshot.branches)) {
        throw new Error("Snapshot de permissões inválido.");
      }
      if (version === requestVersion.current) setData(snapshot);
    } catch (err: any) {
      if (version !== requestVersion.current) return;
      setData(null);
      setError(err instanceof Error ? err : new Error(String(err)));
    } finally {
      if (version === requestVersion.current) setIsLoading(false);
    }
  }, [userId, authLoading]);

  useEffect(() => {
    void fetchEffectiveAccess();
    return () => { ++requestVersion.current; };
  }, [fetchEffectiveAccess]);

  const verifiedData = !authLoading && !isLoading && !error && data?.user.id === userId ? data : null;

  const can = useCallback(
    (permissionCode: string): boolean => {
      if (!verifiedData) return false;
      if (verifiedData.user.isTenantDirector) return true;
      return verifiedData.permissions[permissionCode] === true;
    },
    [verifiedData]
  );

  const cannot = useCallback(
    (permissionCode: string): boolean => {
      return !can(permissionCode);
    },
    [can]
  );

  const getPolicy = useCallback(
    (policyKey: string): EffectivePolicy | null => {
      if (!verifiedData) return null;
      return verifiedData.policies[policyKey] ?? null;
    },
    [verifiedData]
  );

  const getScope = useCallback(
    (permissionCode: string): EffectiveScope | null => {
      if (!verifiedData) return null;
      return verifiedData.scopes[permissionCode] ?? { type: "NONE", branchIds: [] };
    },
    [verifiedData]
  );

  const getAllowedBranches = useCallback((): EffectiveBranch[] => {
    return verifiedData?.branches ?? [];
  }, [verifiedData]);

  const canGrant = useCallback(
    (permissionCode: string): boolean => {
      if (!verifiedData) return false;
      if (verifiedData.user.isTenantDirector) return true;
      if (!verifiedData.delegation.canManagePermissions) return false;
      return verifiedData.permissions[permissionCode] === true;
    },
    [verifiedData]
  );

  const value = useMemo<SecurityContextValue>(
    () => ({
      isLoaded: Boolean(verifiedData),
      isLoading: authLoading || isLoading,
      error,
      user: verifiedData?.user ?? null,
      isTenantDirector: verifiedData?.user.isTenantDirector === true,
      authRevision: verifiedData?.user.authRevision ?? 0,
      branches: verifiedData?.branches ?? [],
      can,
      cannot,
      getPolicy,
      getScope,
      getAllowedBranches,
      canGrant,
      refresh: fetchEffectiveAccess
    }),
    [isLoading, authLoading, verifiedData, error, can, cannot, getPolicy, getScope, getAllowedBranches, canGrant, fetchEffectiveAccess]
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
      can: () => false,
      cannot: () => true,
      getPolicy: () => null,
      getScope: () => null,
      getAllowedBranches: () => [],
      canGrant: () => false,
      refresh: async () => {}
    };
  }
  return context;
}
