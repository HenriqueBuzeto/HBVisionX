"use client";

import { useMemo } from "react";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { can } from "@/features/registry/security/policyEngine";

export default function AdminConfiguracoesPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.company.update");
  }, [auth]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Configurações"
          subtitle="Parâmetros gerais do ERP, por filial e regras operacionais."
          breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Configurações" }]}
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
