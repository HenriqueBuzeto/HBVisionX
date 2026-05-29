"use client";

import { useEffect, useMemo } from "react";
import { usePathname, useRouter } from "next/navigation";
import { apiFetch } from "@/lib/apiFetch";

const ONBOARDING_PATH = "/onboarding/empresa";

function isEnabled() {
  return String(process.env.NEXT_PUBLIC_REQUIRE_COMPANY_ONBOARDING ?? "false").toLowerCase() === "true";
}

export function CompanyOnboardingGuard() {
  const router = useRouter();
  const pathname = usePathname() ?? "";

  const allowed = useMemo(() => {
    if (pathname.startsWith(ONBOARDING_PATH)) return true;
    if (pathname.startsWith("/access")) return true;
    if (pathname === "/logout" || pathname.startsWith("/logout/")) return true;
    if (pathname.startsWith("/api/auth/logout")) return true;
    if (pathname === "/suporte" || pathname.startsWith("/suporte/")) return true;
    if (pathname.startsWith("/financeiro/mensalidades")) return true;
    return false;
  }, [pathname]);

  useEffect(() => {
    if (!isEnabled()) return;
    if (allowed) return;

    let cancelled = false;

    (async () => {
      try {
        const res = await apiFetch<any>("/api/company-profile", { cache: "no-store" });
        if (cancelled) return;

        const status = String(res?.status ?? "");
        if (status === "pending") {
          // Não redirecionar para evitar erro de RedirectErrorBoundary
          // router.replace(ONBOARDING_PATH);
        }
      } catch {
        if (cancelled) return;
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [allowed, router]);

  return null;
}
