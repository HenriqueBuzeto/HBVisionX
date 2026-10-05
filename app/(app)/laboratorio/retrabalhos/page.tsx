"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Icons & Primitives
import { Button } from "@/components/ui/button";
import { RefreshCcw, AlertTriangle } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { formatBRL } from "@/lib/finance/money";

type ReworkRecord = {
  id: string;
  osCode: string;
  customerName: string;
  category: "prescription_error" | "measurement_error" | "mounting_error" | "lens_defect" | "customer_change";
  additionalCost: number;
  openedAt: string;
  status: "opened" | "in_progress" | "completed";
};

export default function RetrabalhosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [reworks, setReworks] = useState<ReworkRecord[]>([
    { id: "1", osCode: "OS-2842", customerName: "Mariana Souza", category: "mounting_error", additionalCost: 120.00, openedAt: "2026-07-09T10:00:00Z", status: "in_progress" },
    { id: "2", osCode: "OS-2839", customerName: "Roberto Alencar", category: "lens_defect", additionalCost: 350.00, openedAt: "2026-07-08T15:00:00Z", status: "completed" }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const getCategoryLabel = (cat: ReworkRecord["category"]) => {
    switch (cat) {
      case "mounting_error": return "Erro de Montagem";
      case "lens_defect": return "Defeito Lente/Insumo";
      case "prescription_error": return "Erro na Receita";
      case "measurement_error": return "Erro Medição Ótica";
      case "customer_change": return "Alteração Cliente";
    }
  };

  const columns: ColumnDef<ReworkRecord>[] = [
    {
      id: "os",
      header: "OS",
      cell: (row) => <span className="font-mono font-bold">{row.osCode}</span>
    },
    {
      id: "cliente",
      header: "Cliente",
      cell: (row) => <span className="font-bold">{row.customerName}</span>
    },
    {
      id: "categoria",
      header: "Causa Raiz",
      cell: (row) => <span>{getCategoryLabel(row.category)}</span>
    },
    {
      id: "custo",
      header: "Custo Extra",
      cell: (row) => <span className="font-bold text-rose-500">{formatBRL(row.additionalCost * 100)}</span>
    },
    {
      id: "data",
      header: "Data Abertura",
      cell: (row) => <span>{new Date(row.openedAt).toLocaleDateString("pt-BR")}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Controle de Retrabalhos e Perdas"
        description="Monitoramento de perdas operacionais, causas raízes de reprovação e custos adicionais."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Retrabalhos" }
        ]}
        pageKey="laboratorio-retrabalhos"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={loadData}
            className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
          >
            <RefreshCcw className="h-4 w-4" />
          </Button>
        }
      />

      <div className="rounded-2xl border border-rose-500/20 bg-rose-500/5 p-4 flex items-center gap-3 text-xs text-rose-500 font-medium">
        <AlertTriangle className="h-5 w-5 shrink-0" />
        <span>Todos os retrabalhos gerados são de responsabilidade operacional e não geram duplicidade de faturamento ao consumidor final.</span>
      </div>

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={reworks}
      />
    </FinancialPageLayout>
  );
}
