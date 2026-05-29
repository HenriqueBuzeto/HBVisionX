"use client";

import { useMemo } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";

export default function AdminIntegracoesPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.integrations.manage");
  }, [auth]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Integrações"
          subtitle="Gerencie integrações e conectores do ERP."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Integrações" }]}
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
