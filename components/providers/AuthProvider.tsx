"use client";

import { createContext, useContext, useEffect, useState, ReactNode } from "react";
import { usePathname } from "next/navigation";
import type { AuthUserContext, UserRole, BranchScopeMode, PermissionKey } from "@/features/registry/security/permissions";
import { debugRedirect } from "@/lib/debugRedirect";

type AuthContextValue = {
  user: AuthUserContext | null;
  loading: boolean;
  authenticated: boolean;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUserContext | null>(null);
  const [loading, setLoading] = useState(true);
  const pathname = usePathname();

  const isAuthRoute = pathname?.startsWith("/access") || pathname?.startsWith("/login") || pathname?.startsWith("/signup");

  useEffect(() => {
    if (isAuthRoute) {
      setUser(null);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setUser(null);

    async function loadUser() {
      try {
        const res = await fetch("/api/auth/me", { method: "GET" });
        if (cancelled) return;

        if (res.ok) {
          const body = await res.json();
          const userData = body?.data ?? body;

          if (!userData?.id) throw new Error("Sessão inválida.");
          const accessRes = await fetch("/api/auth/me/effective-access", { cache: "no-store" });
          const accessBody = accessRes.ok ? await accessRes.json() : null;
          const access = accessBody?.data;
          if (cancelled) return;
          const snapshot = access?.user?.id === userData.id ? access : null;
          const permissions = Object.entries(snapshot?.permissions ?? {}) as [PermissionKey, boolean][];
          setUser({
            userId: userData?.id ?? "",
            name: userData?.name ?? "",
            role: (userData?.role ?? "atendimento") as UserRole,
            groupName: userData?.groupName ?? userData?.jobTitle ?? "Atendimento",
            jobTitle: userData?.jobTitle ?? "",
            isTenantDirector: userData?.isTenantDirector ?? false,
            branchId: snapshot?.user?.primaryBranchId ?? userData?.branchId ?? "",
            branchScopeMode: (snapshot?.user?.isTenantDirector ? "global" : (snapshot?.branches?.length > 1 ? "group" : "local")) as BranchScopeMode,
            allowedBranchIds: snapshot?.branches?.map((branch: { id: string }) => branch.id) ?? [],
            isPortalOwner: userData?.isPortalOwner ?? false,
            extraPermissions: permissions.filter(([, allowed]) => allowed === true).map(([key]) => key),
            deniedPermissions: permissions.filter(([, allowed]) => allowed !== true).map(([key]) => key)
          });
        } else {
          setUser(null);
          debugRedirect("AUTH_401", "/access?mode=login", {
            pathname: pathname ?? "/",
            authStatus: loading ? "loading" : (user ? "authenticated" : "unauthenticated"),
            hasUser: !!user,
            permissionsLoaded: true,
            permissionsCount: 0 // LEGACY_RBAC - Sempre 0
          });
          // router.replace("/access?mode=login");
        }
      } catch (err) {
        if (cancelled) return;
        setUser(null);
        debugRedirect("AUTH_ERROR", "/access?mode=login", {
          pathname: pathname ?? "/",
          authStatus: loading ? "loading" : (user ? "authenticated" : "unauthenticated"),
          hasUser: !!user,
          permissionsLoaded: true,
          permissionsCount: 0 // LEGACY_RBAC - Sempre 0
        });
        // router.replace("/access?mode=login");
      } finally {
        if (cancelled) return;
        setLoading(false);
      }
    }

    loadUser();

    return () => {
      cancelled = true;
    };
  }, [isAuthRoute]);

  const value: AuthContextValue = {
    user,
    loading,
    authenticated: !!user
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
