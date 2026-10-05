"use client";

import React from "react";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { ShieldAlert, ArrowLeft } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useRouter } from "next/navigation";

export type RouteGuardProps = {
  permission: string;
  children: React.ReactNode;
  fallbackTitle?: string;
  fallbackMessage?: string;
};

export function RouteGuard({
  permission,
  children,
  fallbackTitle = "Acesso Restrito",
  fallbackMessage = "Seu usuário não possui permissão para acessar esta área do sistema."
}: RouteGuardProps) {
  const { can, isLoaded } = useSecurity();
  const router = useRouter();

  if (!isLoaded) {
    return (
      <div className="flex min-h-[400px] items-center justify-center">
        <div className="h-8 w-8 animate-spin rounded-full border-4 border-primary border-t-transparent" />
      </div>
    );
  }

  const hasAccess = can(permission);

  if (hasAccess) {
    return <>{children}</>;
  }

  return (
    <div className="flex min-h-[500px] flex-col items-center justify-center p-8 text-center">
      <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-destructive/10 text-destructive mb-6">
        <ShieldAlert className="h-8 w-8" />
      </div>
      <h2 className="text-2xl font-bold tracking-tight text-foreground">{fallbackTitle}</h2>
      <p className="mt-2 max-w-md text-sm text-muted-foreground">{fallbackMessage}</p>
      <div className="mt-4 inline-flex items-center gap-1.5 rounded-full bg-muted/60 px-3 py-1 font-mono text-xs text-muted-foreground">
        <span>Permissão requerida:</span>
        <span className="font-semibold text-foreground">{permission}</span>
      </div>
      <div className="mt-8 flex gap-3">
        <Button variant="outline" className="rounded-full" onClick={() => router.back()}>
          <ArrowLeft className="mr-2 h-4 w-4" />
          Voltar
        </Button>
        <Button className="rounded-full" onClick={() => router.push("/dashboard")}>
          Ir para o Dashboard
        </Button>
      </div>
    </div>
  );
}
