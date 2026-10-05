"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives & Icons
import { Button } from "@/components/ui/button";
import { RefreshCcw, Landmark, Star, Truck } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { formatBRL } from "@/lib/finance/money";

type ExternalLabJob = {
  id: string;
  osCode: string;
  labName: string;
  cost: number;
  slaDays: number;
  status: "sent" | "received_by_lab" | "in_external_production" | "shipped_back" | "received";
  sentDate: string;
  trackingCode?: string;
};

export default function LaboratoriosExternosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [jobs, setJobs] = useState<ExternalLabJob[]>([
    { id: "1", osCode: "OS-2840", labName: "Laboratório Essilor Matriz", cost: 180.00, slaDays: 3, status: "in_external_production", sentDate: "2026-07-08T10:00:00Z", trackingCode: "TRK-ES-0102" },
    { id: "2", osCode: "OS-2841", labName: "ZEISS Lab Brasil", cost: 250.00, slaDays: 5, status: "shipped_back", sentDate: "2026-07-07T14:30:00Z", trackingCode: "TRK-ZS-9988" }
  ]);

  const [selectedJob, setSelectedJob] = useState<ExternalLabJob | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleConfirmReception = (id: string) => {
    setJobs(prev =>
      prev.map(j => (j.id === id ? { ...j, status: "received" } : j))
    );
    toast.success("Produto terceirizado recebido!", {
      description: "Encaminhado para a fila de conferência técnica e controle de qualidade."
    });
    setIsDrawerOpen(false);
  };

  const columns: ColumnDef<ExternalLabJob>[] = [
    {
      id: "os",
      header: "OS",
      cell: (row) => <span className="font-mono font-bold">{row.osCode}</span>
    },
    {
      id: "lab",
      header: "Laboratório Externo",
      cell: (row) => <span className="font-bold">{row.labName}</span>
    },
    {
      id: "custo",
      header: "Custo Previsto",
      cell: (row) => <span className="font-bold">{formatBRL(row.cost * 100)}</span>
    },
    {
      id: "status",
      header: "Status Remessa",
      cell: (row) => (
        <span className="px-2 py-0.5 rounded-full bg-primary/10 text-primary text-[9px] uppercase font-bold">
          {row.status}
        </span>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Laboratórios Externos (Terceirizados)"
        description="Gestão de serviços enviados a laboratórios parceiros, controle de custos e SLA de terceiros."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Parceiros Externos" }
        ]}
        pageKey="laboratorio-externos"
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
        data={jobs}
        onRowClick={(row) => {
          setSelectedJob(row);
          setIsDrawerOpen(true);
        }}
      />

      {/* Drawer */}
      {selectedJob && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Remessa OS ${selectedJob.osCode}`}
          description={`Laboratório: ${selectedJob.labName}`}
          footer={
            selectedJob.status !== "received" ? (
              <Button
                onClick={() => handleConfirmReception(selectedJob.id)}
                className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white font-semibold text-xs px-4 flex items-center gap-1"
              >
                <Truck className="h-3.5 w-3.5" /> Registrar Retorno do Lab
              </Button>
            ) : null
          }
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Prazo Contratado</span>
                      <span className="font-bold">{selectedJob.slaDays} dias úteis</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Código Rastreamento</span>
                      <span className="font-mono font-bold">{selectedJob.trackingCode || "—"}</span>
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}
    </FinancialPageLayout>
  );
}
