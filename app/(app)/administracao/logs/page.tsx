"use client";

import { useMemo } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";

export default function AdminLogsPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.logs.view");
  }, [auth]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Logs do sistema"
          subtitle="Logs técnicos, erros e rastreabilidade de integrações."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Logs" }]}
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
