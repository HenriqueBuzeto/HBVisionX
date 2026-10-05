"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

// Icons
import { RefreshCcw, Landmark, Sparkles, AlertTriangle } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

export default function ForecastPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const [salesMultiplier, setSalesMultiplier] = useState("10"); // % increase
  const [simulatedRevenue, setSimulatedRevenue] = useState(141350.00); // 128500 * 1.10

  const handleSimulate = () => {
    const mult = parseFloat(salesMultiplier);
    if (isNaN(mult)) {
      toast.error("Multiplicador inválido.");
      return;
    }
    setSimulatedRevenue(128500.00 * (1 + mult / 100));
    toast.success("Simulação recalculada!");
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Simulador de Forecast Executivo"
        description="Ambiente de testes (Sandbox) para simulação de impacto operacional e financeiro de alteração de metas."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Simulador Executivo" }
        ]}
        pageKey="executivo-forecast"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={handleSimulate}
            className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
          >
            <Sparkles className="h-4 w-4 text-amber-500" />
          </Button>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <div className="grid gap-4 sm:grid-cols-2 text-xs">
        {/* Simulation Parameter Card */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm">
          <span className="font-bold text-sm block">Cenário de Crescimento de Vendas</span>
          <div className="flex gap-2 items-end">
            <div className="grow">
              <label className="text-muted-foreground block mb-1">Aumento Estimado nas Vendas (%)</label>
              <Input className="h-9 rounded-xl text-xs" value={salesMultiplier} onChange={(e) => setSalesMultiplier(e.target.value)} />
            </div>
            <Button onClick={handleSimulate} className="h-9 rounded-xl px-4 font-semibold shrink-0">Simular</Button>
          </div>
        </div>

        {/* Projection Outputs */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Receita Bruta Projetada</span>
            <p className="text-muted-foreground mt-1">Previsão baseada no percentual simulado sob os últimos 30 dias de faturamento.</p>
          </div>
          <strong className="text-2xl font-black text-amber-500">{formatBRL(simulatedRevenue * 100)}</strong>
        </div>
      </div>
    </FinancialPageLayout>
  );
}
