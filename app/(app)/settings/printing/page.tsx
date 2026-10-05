"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { printingTabs } from "@/components/settings/modules";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsPrintingPage() {
  return (
    <RouteGuard permission="admin.access">
      <SettingsPrintingContent />
    </RouteGuard>
  );
}

function SettingsPrintingContent() {
  return (
    <SettingsModuleHub
      title="Configurações · Impressão"
      description="Configurações de impressoras, cupom e DANFE. Nesta fase: estrutura visual read-only."
      baseHref="/settings/printing"
      defaultTabId="printing-impressoras"
      tabs={printingTabs()}
    />
  );
}
