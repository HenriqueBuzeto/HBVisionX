"use client";

import { createContext, useContext, useEffect, useState, ReactNode } from "react";
import { useRouter, usePathname } from "next/navigation";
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
  const router = useRouter();
  const pathname = usePathname();

  const isAuthRoute = pathname?.startsWith("/access") || pathname?.startsWith("/login") || pathname?.startsWith("/signup");

  useEffect(() => {
    if (isAuthRoute) {
      setLoading(false);
      return;
    }

    let cancelled = false;

    async function loadUser() {
      try {
        const res = await fetch("/api/auth/me", { method: "GET" });
        if (cancelled) return;

        if (res.ok) {
          const body = await res.json();
          const userData = body?.data ?? body;

          // LEGACY_RBAC - Desativado em 26/05/2026: não carrega permissões do backend
          // let permissions: PermissionKey[] = [];
          // try {
          //   const permsRes = await fetch("/api/permissions/my", { method: "GET" });
          //   if (permsRes.ok) {
          //     const permsBody = await permsRes.json();
          //     const permsData = permsBody?.data ?? permsBody;
          //     permissions = (Array.isArray(permsData) ? permsData : []) as PermissionKey[];
          //     const permissionMap: Record<string, boolean> = {};
          //     permissions.forEach((perm) => {
          //       permissionMap[String(perm)] = true;
          //     });
          //     document.cookie = `user_permissions=${encodeURIComponent(JSON.stringify(permissionMap))}; path=/; max-age=86400`;
          //   }
          // } catch (permsErr) {
          //   console.error("Erro ao carregar permissões:", permsErr);
          // }

          setUser({
            userId: userData?.id ?? "",
            name: userData?.name ?? "",
            role: (userData?.role ?? "atendimento") as UserRole,
            groupName: userData?.groupName ?? userData?.jobTitle ?? "Atendimento",
            jobTitle: userData?.jobTitle ?? "",
            isTenantDirector: userData?.isTenantDirector ?? false,
            branchId: userData?.branchId ?? "Matriz",
            branchScopeMode: (userData?.branchScopeMode ?? "local") as BranchScopeMode,
            allowedBranchIds: userData?.allowedBranchIds ?? ["Matriz"],
            isPortalOwner: userData?.isPortalOwner ?? false,
            extraPermissions: [], // LEGACY_RBAC - Vazio, não carrega permissões
            deniedPermissions: []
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
