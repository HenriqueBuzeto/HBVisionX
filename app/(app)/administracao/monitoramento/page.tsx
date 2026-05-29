"use client";

import { useMemo } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";

export default function AdminMonitoramentoPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.monitoring.view");
  }, [auth]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Monitoramento"
          subtitle="Saúde do sistema e visão administrativa de disponibilidade."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Monitoramento" }]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Acesso restrito: {access.reason ?? "sem permissão"}.
        </div>
      ) : (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Em implementação.
        </div>
      )}
    </RegistryPageLayout>
  );
}
