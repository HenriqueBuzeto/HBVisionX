"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminConfiguracoesPage() {
  return (
    <RouteGuard permission="admin.company.manage">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Configurações"
            subtitle="Parâmetros gerais do ERP, por filial e regras operacionais."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Configurações" }]}
          />
        }
      >
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Em implementação.
        </div>
      </RegistryPageLayout>
    </RouteGuard>
  );
}
