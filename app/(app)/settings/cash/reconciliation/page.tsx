"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { cashTabs } from "@/components/settings/modules";

export default function SettingsCashReconciliationPage() {
  return (
    <SettingsModuleHub
      title="Configurações · Caixa"
      description="Regras de abertura/fechamento e controles operacionais do caixa. Nesta fase: estrutura visual read-only."
      baseHref="/settings/cash"
      defaultTabId="cash-conferencia"
      tabs={cashTabs()}
    />
  );
}
