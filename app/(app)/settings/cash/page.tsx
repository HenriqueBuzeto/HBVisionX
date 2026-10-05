"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { cashTabs } from "@/components/settings/modules";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsCashPage() {
  return (
    <RouteGuard permission="cash.access">
      <SettingsCashContent />
    </RouteGuard>
  );
}

function SettingsCashContent() {
  return (
    <SettingsModuleHub
      title="Configurações · Caixa"
      description="Regras de abertura/fechamento e controles operacionais do caixa. Nesta fase: estrutura visual read-only."
      baseHref="/settings/cash"
      defaultTabId="cash-geral"
      tabs={cashTabs()}
    />
  );
}
