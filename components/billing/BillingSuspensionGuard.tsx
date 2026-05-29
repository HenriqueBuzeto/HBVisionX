"use client";

import { useEffect, useMemo, useState } from "react";
import { usePathname, useRouter } from "next/navigation";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { apiFetch, isApiError } from "@/lib/apiFetch";

const BILLING_PATH = "/financeiro/mensalidades";

function readSuspendedFlag() {
  if (typeof window === "undefined") return false;
  try {
    return window.sessionStorage.getItem("subscription_suspended") === "1";
  } catch {
    return false;
  }
}

export function BillingSuspensionGuard() {
  const router = useRouter();
  const pathname = usePathname() ?? "";

  const allowed = useMemo(() => {
    if (pathname.startsWith("/access")) return true;
    if (pathname.startsWith(BILLING_PATH)) return true;
    if (pathname === "/financeiro" || pathname.startsWith("/financeiro/")) return true;
    if (pathname === "/suporte" || pathname.startsWith("/suporte/")) return true;
    if (pathname.startsWith("/api/auth/logout")) return true;
    if (pathname.startsWith("/upgrade-plano")) return true;
    return false;
  }, [pathname]);

  const [suspended, setSuspended] = useState<boolean>(() => readSuspendedFlag());

  useEffect(() => {
    if (suspended) return;
    if (allowed) return;

    let cancelled = false;

    (async () => {
      try {
        const sub = await apiFetch<any>("/api/finance/subscription", { cache: "no-store" });
        const status = String(sub?.status ?? "");
        if (cancelled) return;
        if (status === "suspended") {
          setSuspended(true);
          // Não redirecionar para evitar erro de RedirectErrorBoundary
          // router.replace(BILLING_PATH);
        }
      } catch (err: unknown) {
        if (cancelled) return;
        if (isApiError(err) && err.status === 402 && err.code === "subscription_suspended") {
          setSuspended(true);
          // Não redirecionar para evitar erro de RedirectErrorBoundary
          // router.replace(BILLING_PATH);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [allowed, pathname, router, suspended]);

  useEffect(() => {
    function onSuspended(ev: Event) {
      const detail = (ev as CustomEvent)?.detail as any;
      setSuspended(true);

      toast.error("Acesso bloqueado", {
        description:
          detail?.message ??
          "Sua assinatura está suspensa por pendência financeira. Regularize o pagamento para liberar o acesso ao sistema."
      });

      if (!pathname.startsWith(BILLING_PATH)) {
        // Não redirecionar para evitar erro de RedirectErrorBoundary
        // router.replace(BILLING_PATH);
      }
    }

    window.addEventListener("subscription_suspended", onSuspended as any);
    return () => window.removeEventListener("subscription_suspended", onSuspended as any);
  }, [pathname, router]);

  useEffect(() => {
    if (!suspended) return;
    if (allowed) return;
    // Não redirecionar para evitar erro de RedirectErrorBoundary
    // router.replace(BILLING_PATH);
  }, [allowed, router, suspended]);

  if (!suspended || allowed) return null;

  return (
    <div className="fixed inset-0 z-[9999] grid place-items-center bg-background/80 backdrop-blur-sm">
      <div className="w-full max-w-lg rounded-xl border bg-background p-6 shadow-lg">
        <h2 className="text-lg font-semibold">Assinatura suspensa</h2>
        <p className="mt-2 text-sm text-muted-foreground">
          Sua assinatura está suspensa por pendência financeira. Regularize o pagamento para liberar o acesso ao sistema.
        </p>
        <div className="mt-4 flex gap-2">
          <Button onClick={() => router.replace(BILLING_PATH)} className="w-full">
            Ir para mensalidades
          </Button>
        </div>
      </div>
    </div>
  );
}
