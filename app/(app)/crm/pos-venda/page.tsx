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
import { RefreshCcw, Star, AlertTriangle, ShieldCheck, CornerDownRight } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type NPSResponse = {
  id: string;
  customerName: string;
  score: number;
  type: "promoter" | "neutral" | "detractor";
  comment: string;
  status: "pending" | "resolved";
  date: string;
};

export default function PosVendaPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [responses, setResponses] = useState<NPSResponse[]>([
    { id: "1", customerName: "Guilherme Santos", score: 4, type: "detractor", comment: "Plaquetas da armação apertando muito o nariz.", status: "pending", date: "2026-07-09" },
    { id: "2", customerName: "Juliana Mendes", score: 10, type: "promoter", comment: "Lentes multifocais excelentes, melhor compra do ano.", status: "resolved", date: "2026-07-08" }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreateManagerTask = (id: string) => {
    setResponses(prev =>
      prev.map(r => (r.id === id ? { ...r, status: "resolved" } : r))
    );
    toast.success("Tarefa de contenção gerada para o Gerente Comercial!", {
      description: "Agendamento de follow-up prioritário criado no CRM."
    });
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "cliente",
      header: "Cliente",
      cell: (row) => <span className="font-bold">{row.customerName}</span>,
      enableSorting: true,
      sortingKey: "customerName"
    },
    {
      id: "score",
      header: "Nota NPS",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.type === "promoter" && "bg-emerald-500/10 text-emerald-500",
          row.type === "neutral" && "bg-muted text-muted-foreground",
          row.type === "detractor" && "bg-rose-500/10 text-rose-500"
        )}>
          Nota {row.score} • {row.type}
        </span>
      ),
      enableSorting: true,
      sortingKey: "score"
    },
    {
      id: "comentario",
      header: "Comentário",
      cell: (row) => <span className="text-muted-foreground italic truncate max-w-[200px] block">{row.comment}</span>
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          {row.type === "detractor" && row.status === "pending" && (
            <Button
              size="xs"
              onClick={() => handleCreateManagerTask(row.id)}
              className="rounded-full bg-rose-500 hover:bg-rose-600 text-white text-[9px] h-7 px-3.5 gap-1"
            >
              <AlertTriangle className="h-3.5 w-3.5 animate-pulse" />
              Contenção de Detractor
            </Button>
          )}
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Pós-Venda e Monitoramento NPS"
        description="Acompanhe avaliações pós-entrega e trate detratores de forma prioritária."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Pós-Venda" }
        ]}
        pageKey="crm-pos-venda"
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
        data={responses}
      />
    </FinancialPageLayout>
  );
}
