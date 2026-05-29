"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { fiscalTabs } from "@/components/settings/modules";

export default function SettingsFiscalContingencyPage() {
  return (
    <SettingsModuleHub
      title="Configurações · Fiscal"
      description="Saúde fiscal e prontidão para emissão. Nesta fase: estrutura visual read-only (sem alterar a emissão)."
      baseHref="/settings/fiscal"
      defaultTabId="fiscal-contingencia"
      tabs={fiscalTabs()}
    />
  );
}
