"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { pdvTabs } from "@/components/settings/modules";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsPdvPage() {
  return (
    <RouteGuard permission="admin.access">
      <SettingsPdvContent />
    </RouteGuard>
  );
}

function SettingsPdvContent() {
  return (
    <SettingsModuleHub
      title="Configurações · PDV"
      description="Central de regras operacionais do PDV. Nesta fase: estrutura visual read-only (sem alterar o fluxo de venda)."
      baseHref="/settings/pdv"
      defaultTabId="pdv-geral"
      tabs={pdvTabs()}
    />
  );
}
