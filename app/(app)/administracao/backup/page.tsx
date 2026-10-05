"use client";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminBackupPage() {
  return (
    <RouteGuard permission="admin.backup.manage">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Administração · Backup"
            subtitle="Backup, histórico e restauração com proteção reforçada."
            breadcrumbs={[{ label: "Dashboard", href: "/dashboard" }, { label: "Administração" }, { label: "Backup" }]}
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
