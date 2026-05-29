"use client";

import { SettingsModuleHub } from "@/components/settings/settings-module";
import { branchesTabs } from "@/components/settings/modules";

export default function SettingsBranchesRulesPage() {
  return (
    <SettingsModuleHub
      title="Configurações · Filiais"
      description="Cadastro e regras por filial. Nesta fase: read-only premium."
      baseHref="/settings/branches"
      defaultTabId="branches-rules"
      tabs={branchesTabs()}
    />
  );
}
