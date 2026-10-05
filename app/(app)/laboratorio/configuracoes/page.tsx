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
import { RefreshCcw, Save } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";

export default function LabConfigPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const [slaReview, setSlaReview] = useState("4"); // hours
  const [slaProduction, setSlaProduction] = useState("24"); // hours
  const [slaMounting, setSlaMounting] = useState("8"); // hours

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleSave = () => {
    toast.success("Configurações do Laboratório salvas com sucesso!");
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Configurações do Laboratório"
        description="Parametrização de tempos máximos de SLA por estágio e checklists operacionais."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Configurações" }
        ]}
        pageKey="laboratorio-config"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={loadData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={handleSave}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Save className="h-4 w-4" />
              Salvar Alterações
            </Button>
          </div>
        }
      />

      <div className="grid gap-4 sm:grid-cols-2 text-xs">
        {/* SLA Card */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm">
          <span className="font-bold text-sm block">Metas de SLA por Bancada</span>
          <div className="space-y-3">
            <div>
              <label className="text-muted-foreground block mb-1">Revisão Técnica Inicial (Horas)</label>
              <Input className="h-9 rounded-xl text-xs" value={slaReview} onChange={(e) => setSlaReview(e.target.value)} />
            </div>
            <div>
              <label className="text-muted-foreground block mb-1">Produção / Surfaçagem (Horas)</label>
              <Input className="h-9 rounded-xl text-xs" value={slaProduction} onChange={(e) => setSlaProduction(e.target.value)} />
            </div>
            <div>
              <label className="text-muted-foreground block mb-1">Montagem & Biselamento (Horas)</label>
              <Input className="h-9 rounded-xl text-xs" value={slaMounting} onChange={(e) => setSlaMounting(e.target.value)} />
            </div>
          </div>
        </div>

        {/* Quality Checklist Card */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm leading-relaxed">
          <span className="font-bold text-sm block">Checklist Obrigatório de Qualidade</span>
          <p className="text-muted-foreground">Itens avaliados na bancada de controle final antes da liberação do óculos:</p>
          <ul className="space-y-1.5 list-disc pl-4 font-semibold">
            <li>Conferência da dioptria da receita (Esférico/Cilíndrico/Eixo)</li>
            <li>Centralização óptica e DP</li>
            <li>Alinhamento mecânico das plaquetas e hastes</li>
            <li>Inspeção contra riscos e trincas na lente</li>
            <li>Acabamento e polimento de borda</li>
          </ul>
        </div>
      </div>

      <FinancialFilters onChange={setFilterState} />
    </FinancialPageLayout>
  );
}
