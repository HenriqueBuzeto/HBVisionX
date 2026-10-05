"use client";

import { useMemo } from "react";
import type { AuthUserContext, UserRole, BranchScopeMode } from "./permissions";

function getSearchParam(name: string): string | null {
  if (typeof window === "undefined") return null;
  return new URLSearchParams(window.location.search).get(name);
}

export function useMockAuthContext(): AuthUserContext {
  return useMemo(() => {
    const role = (getSearchParam("role") as UserRole | null) ?? "administrador";
    const branch = getSearchParam("branch") ?? "Matriz";
    const scope = (getSearchParam("scope") as BranchScopeMode | null) ?? "local";

    return {
      userId: "user_mock_01",
      name: "Usuário Interno",
      role,
      branchId: branch,
      branchScopeMode: scope,
      allowedBranchIds: [branch, "Unidade Centro"],
      isPortalOwner: role === "portal_cliente"
    };
  }, []);
}

export function buildAuthHeaders(auth: AuthUserContext): Record<string, string> {
  return {
    "x-auth-user-id": auth.userId,
    "x-auth-user-name": auth.name,
    "x-auth-user-role": auth.role,
    "x-auth-branch-id": auth.branchId,
    "x-auth-branch-scope": auth.branchScopeMode,
    "x-auth-allowed-branches": (auth.allowedBranchIds ?? []).join(",")
  };
}

