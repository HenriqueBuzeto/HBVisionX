"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives
import { Button } from "@/components/ui/button";

// Icons
import { RefreshCcw, Star, Eye } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type MsgTemplate = {
  id: string;
  name: string;
  channel: "whatsapp" | "email";
  purpose: "marketing" | "transactional";
  variables: string[];
  status: "approved" | "pending" | "rejected";
  version: number;
};

export default function TemplatesPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [templates, setTemplates] = useState<MsgTemplate[]>([
    { id: "1", name: "Recuperação de Orçamento", channel: "whatsapp", purpose: "marketing", variables: ["customer.firstName", "opportunity.value"], status: "approved", version: 1 },
    { id: "2", name: "OS Pronta para Retirada", channel: "whatsapp", purpose: "transactional", variables: ["customer.firstName", "serviceOrder.number"], status: "approved", version: 2 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "nome",
      header: "Template",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground">Variáveis: {row.variables.map((v: string) => `{{${v}}}`).join(", ")}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "canal",
      header: "Canal",
      cell: (row) => <span className="font-bold text-[10px] uppercase">{row.channel}</span>
    },
    {
      id: "finalidade",
      header: "Finalidade",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.purpose === "transactional" && "bg-blue-500/10 text-blue-500",
          row.purpose === "marketing" && "bg-amber-500/10 text-amber-500"
        )}>
          {row.purpose}
        </span>
      )
    },
    {
      id: "status",
      header: "Status SEFAZ/Meta",
      cell: (row) => (
        <span className="px-2 py-0.5 rounded-full bg-emerald-500/10 text-emerald-500 text-[9px] font-bold uppercase">
          {row.status}
        </span>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Templates de Comunicação"
        description="Gestão de modelos homologados e variáveis dinâmicas de e-mail e WhatsApp."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Templates" }
        ]}
        pageKey="crm-templates"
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

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={templates}
      />
    </FinancialPageLayout>
  );
}
