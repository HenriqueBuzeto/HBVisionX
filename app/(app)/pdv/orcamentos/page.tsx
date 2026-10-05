"use client";

import { PdvWorkspace, type PdvModeConfig, type PdvCapabilities } from "@/features/pdv/workspace/PdvWorkspace";

const quoteConfig: PdvModeConfig = {
  mode: "QUOTE",
  label: "PDV · Orçamentos",
  accent: "bg-sky-500",
  requiresFiscalEmission: false,
  requiresCashSession: false,
};

const quoteCapabilities: PdvCapabilities = {
  canAccess: true,
  fiscalConfigured: false,
  fiscalEmissionAvailable: false,
  canFinalize: false,
};

export default function PdvOrcamentosPage() {
  return <PdvWorkspace modeConfig={quoteConfig} capabilities={quoteCapabilities} />;
}
