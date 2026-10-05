"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminLogsPage() {
  return (
    <RouteGuard permission="admin.audit.view">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Logs do sistema"
            subtitle="Logs técnicos, erros e rastreabilidade de integrações."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Logs" }]}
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
