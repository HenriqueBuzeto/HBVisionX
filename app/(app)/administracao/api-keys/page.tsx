"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminApiKeysPage() {
  return (
    <RouteGuard permission="admin.integrations.manage">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · API Keys"
            subtitle="Crie e revogue chaves com escopos e auditoria obrigatória."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "API Keys" }]}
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
