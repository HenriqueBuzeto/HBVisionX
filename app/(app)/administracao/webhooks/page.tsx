"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminWebhooksPage() {
  return (
    <RouteGuard permission="admin.integrations.manage">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Webhooks"
            subtitle="Gerencie eventos, endpoints, segredos e entregas."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Webhooks" }]}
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
