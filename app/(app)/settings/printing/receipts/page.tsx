"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { printingTabs } from "@/components/settings/modules";

export default function SettingsPrintingReceiptsPage() {
  return (
    <SettingsModuleHub
      title="Configurações · Impressão"
      description="Configurações de impressoras, cupom e DANFE. Nesta fase: estrutura visual read-only."
      baseHref="/settings/printing"
      defaultTabId="printing-comprovantes"
      tabs={printingTabs()}
    />
  );
}
