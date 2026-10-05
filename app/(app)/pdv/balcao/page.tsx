"use client";

import { PdvWorkspace, type PdvModeConfig, type PdvCapabilities } from "@/features/pdv/workspace/PdvWorkspace";

const balcaoConfig: PdvModeConfig = {
  mode: "COUNTER",
  label: "PDV · Balcão",
  accent: "bg-amber-500",
  requiresFiscalEmission: false,
};

// Balcão default capabilities
const balcaoCapabilities: PdvCapabilities = {
  canAccess: true,
  fiscalConfigured: false,
  fiscalEmissionAvailable: false,
  canFinalize: true, // Balcão pode finalizar
};

export default function PdvBalcaoPage() {
  return <PdvWorkspace modeConfig={balcaoConfig} capabilities={balcaoCapabilities} />;
}

