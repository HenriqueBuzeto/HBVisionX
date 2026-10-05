"use client";

import { PdvWorkspace, type PdvModeConfig, type PdvCapabilities } from "@/features/pdv/workspace/PdvWorkspace";
import { PdvSaleProvider } from "@/features/pdv/sale/PdvSaleContext";

const pdvCheckoutConfig: PdvModeConfig = {
  mode: "PDV",
  label: "PDV · Caixa & Venda Definitiva",
  accent: "bg-emerald-600",
  requiresFiscalEmission: false, // Operação comercial sem SEFAZ desabilitada
};

const pdvCapabilities: PdvCapabilities = {
  canAccess: true,
  fiscalConfigured: false,
  fiscalEmissionAvailable: false,
  canFinalize: true, // Venda Definitiva comercial totalmente liberada
};

export default function PdvCommercialPage() {
  return (
    <PdvSaleProvider>
      <PdvWorkspace modeConfig={pdvCheckoutConfig} capabilities={pdvCapabilities} />
    </PdvSaleProvider>
  );
}
