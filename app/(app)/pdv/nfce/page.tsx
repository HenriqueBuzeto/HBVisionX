"use client";

import { PdvWorkspace, type PdvModeConfig, type PdvCapabilities } from "@/features/pdv/workspace/PdvWorkspace";
import { useFiscalCapability } from "@/hooks/useFiscalCapability";
import { usePermissions } from "@/hooks/usePermissions";
import { Suspense } from "react";

const nfceConfig: PdvModeConfig = {
  mode: "NFCE",
  label: "PDV · NFC-e",
  accent: "bg-emerald-600",
  requiresFiscalEmission: true,
};

function PdvNfcePageInner() {
  const { can } = usePermissions();
  const canView = can("fiscal", "nfce.visualizar");
  const { data: fiscalCap, isLoading } = useFiscalCapability();

  if (!canView) {
    return (
      <div className="flex flex-col items-center justify-center h-[60vh] space-y-4">
        <h2 className="text-2xl font-bold text-foreground">Acesso Negado</h2>
        <p className="text-muted-foreground">Você não possui permissão para acessar o PDV NFC-e.</p>
      </div>
    );
  }

  if (isLoading) return null;

  const capabilities: PdvCapabilities = {
    canAccess: true,
    fiscalConfigured: fiscalCap?.fiscalEnabled ?? false,
    fiscalEmissionAvailable: fiscalCap?.nfceEmissionAvailable ?? false,
    canFinalize: true, // Venda Definitiva & Emissão NFC-e habilitada no Caixa PDV
  };

  return <PdvWorkspace modeConfig={nfceConfig} capabilities={capabilities} />;
}

export default function PdvNfcePage() {
  return (
    <Suspense fallback={null}>
      <PdvNfcePageInner />
    </Suspense>
  );
}

