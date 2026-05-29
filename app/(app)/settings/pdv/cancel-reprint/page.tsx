"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { pdvTabs } from "@/components/settings/modules";

export default function SettingsPdvCancelReprintPage() {
  return (
    <SettingsModuleHub
      title="Configurações · PDV"
      description="Central de regras operacionais do PDV. Nesta fase: estrutura visual read-only (sem alterar o fluxo de venda)."
      baseHref="/settings/pdv"
      defaultTabId="pdv-cancelamento"
      tabs={pdvTabs()}
    />
  );
}
