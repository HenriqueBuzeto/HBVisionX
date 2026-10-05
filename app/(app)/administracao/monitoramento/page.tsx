"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminMonitoramentoPage() {
  return (
    <RouteGuard permission="admin.access">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Monitoramento"
            subtitle="Saúde do sistema e visão administrativa de disponibilidade."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Monitoramento" }]}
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
