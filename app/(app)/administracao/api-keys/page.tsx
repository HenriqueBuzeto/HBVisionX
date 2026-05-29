"use client";

import { useMemo } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";

export default function AdminApiKeysPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.api_keys.manage");
  }, [auth]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · API Keys"
          subtitle="Crie e revogue chaves com escopos e auditoria obrigatória."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "API Keys" }]}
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
