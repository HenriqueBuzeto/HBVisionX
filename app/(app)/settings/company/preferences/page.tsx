"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { companyTabs } from "@/components/settings/modules";

export default function SettingsCompanyPreferencesPage() {
  return (
    <SettingsModuleHub
      title="Configurações · Empresa"
      description="Configurações globais do tenant. Nesta fase: read-only premium."
      baseHref="/settings/company"
      defaultTabId="company-preferences"
      tabs={companyTabs()}
    />
  );
}
