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
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";

// Icons
import { Plus, RefreshCcw, Star, Eye, Send } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type Campaign = {
  id: string;
  name: string;
  channel: "whatsapp" | "email";
  segmentName: string;
  status: "draft" | "scheduled" | "running" | "completed" | "canceled";
  budget: number;
  recipientsCount: number;
  date: string;
};

export default function CampanhasPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [campaigns, setCampaigns] = useState<Campaign[]>([
    { id: "1", name: "Campanha Dia dos Pais", channel: "whatsapp", segmentName: "Clientes VIP (Alto LTV)", status: "scheduled", budget: 500.00, recipientsCount: 45, date: "2026-07-12" },
    { id: "2", name: "Recuperação Multifocal Anual", channel: "whatsapp", segmentName: "Inativos para Recompra (12M)", status: "running", budget: 1200.00, recipientsCount: 112, date: "2026-07-10" }
  ]);

  const [openCreate, setOpenCreate] = useState(false);
  const [newName, setNewName] = useState("");
  const [channel, setChannel] = useState<"whatsapp" | "email">("whatsapp");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newName) {
      toast.error("Por favor, preencha o nome da campanha.");
      return;
    }

    const nextCamp: Campaign = {
      id: Math.random().toString(),
      name: newName,
      channel: channel,
      segmentName: "Todos os Clientes",
      status: "draft",
      budget: 0,
      recipientsCount: 0,
      date: new Date().toISOString().slice(0, 10)
    };

    setCampaigns(prev => [...prev, nextCamp]);
    toast.success("Campanha criada como Rascunho!");
    setOpenCreate(false);
    setNewName("");
  };

  const handlePublish = (id: string) => {
    toast.success("Campanha homologada e agendada para disparo!");
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "nome",
      header: "Campanha",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground">Público: {row.segmentName} • Canal: {row.channel.toUpperCase()}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "publico",
      header: "Destinatários",
      cell: (row) => <span>{row.recipientsCount} contatos</span>
    },
    {
      id: "status",
      header: "Situação",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.status === "completed" && "bg-emerald-500/10 text-emerald-500",
          row.status === "running" && "bg-blue-500/10 text-blue-500",
          row.status === "scheduled" && "bg-amber-500/10 text-amber-500",
          row.status === "draft" && "bg-muted text-muted-foreground"
        )}>
          {row.status}
        </span>
      )
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          {row.status === "draft" && (
            <Button
              size="xs"
              onClick={() => handlePublish(row.id)}
              className="rounded-full h-7 px-3.5 text-[10px] font-semibold flex items-center gap-1 bg-emerald-500 hover:bg-emerald-600 text-white"
            >
              <Send className="h-3.5 w-3.5" />
              Publicar
            </Button>
          )}
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Campanhas de Relacionamento"
        description="Emita disparos direcionados para audiências pré-segmentadas com controle de frequência e consentimento LGPD."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Campanhas" }
        ]}
        pageKey="crm-campanhas"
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
              onClick={() => setOpenCreate(true)}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Plus className="h-4 w-4" />
              Criar Campanha
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={campaigns}
      />

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Nova Campanha</DialogTitle>
              <DialogDescription className="text-xs">Crie um rascunho de campanha de marketing ou transacional.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <label className="text-muted-foreground block mb-1">Nome Comercial da Campanha</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Lançamento Linha Verão..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Canal de Envio</label>
                <select
                  value={channel}
                  onChange={(e: any) => setChannel(e.target.value)}
                  className="w-full h-9 rounded-xl border border-border bg-card px-3 text-xs"
                >
                  <option value="whatsapp">WhatsApp Business</option>
                  <option value="email">E-mail Corporativo</option>
                </select>
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Criar Rascunho</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
