"use client";

import { useEffect } from "react";

import { LayoutProvider } from "@/components/providers/LayoutProvider";
import { PdvSaleProvider } from "@/features/pdv/sale/PdvSaleContext";
import { Sidebar } from "@/components/layout/Sidebar";
import { Topbar } from "@/components/layout/Topbar";
import { usePathname, useRouter } from "next/navigation";
import { useAuth } from "@/components/providers/AuthProvider";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { toast } from "sonner";
import { BillingSuspensionGuard } from "@/components/billing/BillingSuspensionGuard";
import { CompanyOnboardingGuard } from "@/components/onboarding/CompanyOnboardingGuard";

export function AppShellProviders({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const auth = useAuth();
  const security = useSecurity();
  const adminRoute = (pathname ?? "").startsWith("/administracao");
  const safePathname = pathname ?? "";
  const isPdv = safePathname.startsWith("/pdv");
  const isUpgradeLanding = safePathname.startsWith("/upgrade-plano");
  const showTopbar = true;
  const wrapperTopPadding = "pt-[64px]";

  useEffect(() => {
    const root = document.documentElement;
    const cls = "upgrade-landing";

    if (isUpgradeLanding) root.classList.add(cls);
    else root.classList.remove(cls);

    return () => {
      root.classList.remove(cls);
    };
  }, [isUpgradeLanding]);

  useEffect(() => {
    if (isPdv) {
      document.title = "HBVisionX - Balcão";
    } else {
      document.title = "HBVisionX - Retaguarda";
    }
  }, [isPdv]);

  useEffect(() => {
    if (!auth.loading && !auth.authenticated) {
      router.replace("/login");
    } else if (adminRoute && security.isLoaded && !security.can("admin.access")) {
      router.replace("/sem-permissao");
    }
  }, [auth.loading, auth.authenticated, adminRoute, security.isLoaded, security.can, router]);

  useEffect(() => {
    const handlePermissionDenied = (event: CustomEvent<{ code: string; message: string }>) => {
      toast.error("Ação não permitida", {
        description: event.detail.message || "Você não tem permissão para executar esta ação."
      });
    };

    window.addEventListener("permission_denied", handlePermissionDenied as EventListener);
    return () => window.removeEventListener("permission_denied", handlePermissionDenied as EventListener);
  }, []);

  if (auth.loading || !auth.authenticated || (adminRoute && (!security.isLoaded || !security.can("admin.access")))) {
    return <div role="status" className="p-6 text-sm text-muted-foreground">{security.error ? "Não foi possível verificar as permissões. Recarregue a página para tentar novamente." : "Verificando acesso…"}</div>;
  }

  const isTvMode = safePathname.includes("/montagem/tv") || safePathname.startsWith("/tv/");

  if (isUpgradeLanding || isTvMode) {
    return (
      <LayoutProvider>
        <div className="min-h-screen bg-slate-950 text-slate-50" style={{ colorScheme: "dark" }}>
          <main className="min-h-screen">{children}</main>
        </div>
      </LayoutProvider>
    );
  }

  const content = (
    <>
      <BillingSuspensionGuard />
      <CompanyOnboardingGuard />
      {showTopbar ? <Topbar /> : null}
      <Sidebar />
      <div
        className={`flex min-h-screen flex-col ${wrapperTopPadding} transition-all duration-300 ${
          isPdv ? "md:pl-[calc(var(--sidebar-width)+0.5rem)] pl-4 pr-4" : "md:pl-[calc(var(--sidebar-width)+1.5rem)] md:pr-8 pl-4 pr-4"
        }`}
      >
        <main
          className={`flex-1 pb-10 ${
            isPdv ? "pl-1 pr-3 pt-4" : "px-2 pt-6 lg:pt-8"
          }`}
        >
          {children}
        </main>
      </div>
    </>
  );

  return (
    <LayoutProvider>
      <div className="min-h-screen">
        {isPdv ? <PdvSaleProvider>{content}</PdvSaleProvider> : content}
      </div>
    </LayoutProvider>
  );
}

