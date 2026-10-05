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
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons & Types
import { Plus, RefreshCcw, Landmark, User, Clock, ChevronRight } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { Opportunity } from "@/components/crm/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function PipelinePage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [funnel, setFunnel] = useState("venda_oculos"); // Venda Óculos, Lentes de Contato

  const [opportunities, setOpportunities] = useState<Opportunity[]>([
    {
      id: "1",
      code: "OP-1022",
      customerName: "Lucas Silva",
      stageId: "orcamento",
      value: 1200.00,
      probability: 0.7,
      expectedCloseDate: "2026-07-15",
      nextActionName: "Ligar sobre desconto",
      nextActionDate: "2026-07-11",
      assignedTo: "Vendedor André",
      version: 1,
      updatedAt: "2026-07-10T10:00:00Z"
    },
    {
      id: "2",
      code: "OP-1023",
      customerName: "Roberta Alencar",
      stageId: "contato",
      value: 650.00,
      probability: 0.3,
      expectedCloseDate: "2026-07-18",
      nextActionName: "Enviar mensagem Whatsapp",
      nextActionDate: "2026-07-12",
      assignedTo: "Vendedora Clara",
      version: 1,
      updatedAt: "2026-07-10T11:00:00Z"
    }
  ]);

  const [selectedOpportunity, setSelectedOpportunity] = useState<Opportunity | null>(null);
  const [openLostDialog, setOpenLostDialog] = useState(false);
  const [lostReason, setLostReason] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleStageAdvance = (id: string, targetStage: string) => {
    if (targetStage === "perdida") {
      const opp = opportunities.find(o => o.id === id);
      if (opp) {
        setSelectedOpportunity(opp);
        setOpenLostDialog(true);
      }
      return;
    }

    setOpportunities(prev =>
      prev.map(o => (o.id === id ? { ...o, stageId: targetStage } : o))
    );
    toast.success("Oportunidade atualizada de estágio!");
  };

  const handleConfirmLost = () => {
    if (!lostReason.trim()) {
      toast.error("Por favor, preencha a justificativa da perda da venda.");
      return;
    }

    setOpportunities(prev =>
      prev.map(o => (o.id === selectedOpportunity?.id ? { ...o, stageId: "perdida", lostReason } : o))
    );

    toast.success("Oportunidade marcada como Perdida.");
    setOpenLostDialog(false);
    setLostReason("");
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Funil Comercial (Pipeline)"
        description="Acompanhamento e conversão de orçamentos e propostas comerciais no Kanban."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Funil Comercial" }
        ]}
        pageKey="crm-pipeline"
        actions={
          <div className="flex items-center gap-2">
            <select
              value={funnel}
              onChange={(e) => setFunnel(e.target.value)}
              className="h-9 rounded-full border border-border bg-card px-3 text-xs"
            >
              <option value="venda_oculos">Funil: Óculos Completos</option>
              <option value="lentes_contato">Funil: Lentes de Contato</option>
            </select>
            <Button
              variant="outline"
              size="sm"
              onClick={loadData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      {/* Kanban Stages */}
      <div className="grid gap-4 sm:grid-cols-3 text-xs mt-2 select-none">
        {["contato", "orcamento", "negociacao"].map(st => (
          <div key={st} className="rounded-2xl border border-border bg-card p-4 space-y-3 min-h-[350px]">
            <div className="font-bold uppercase tracking-wider text-muted-foreground pb-2 border-b border-border/40 flex justify-between">
              <span>{st === "contato" ? "Primeiro Contato" : st === "orcamento" ? "Proposta / Orçamento" : "Negociação Ativa"}</span>
              <span>({opportunities.filter(o => o.stageId === st).length})</span>
            </div>
            <div className="space-y-2">
              {opportunities.filter(o => o.stageId === st).map(o => (
                <div key={o.id} className="p-3 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40 space-y-2">
                  <div className="font-bold flex justify-between">
                    <span>{o.code}</span>
                    <span className="text-primary font-bold">{formatBRL(o.value * 100)}</span>
                  </div>
                  <div>Cliente: <strong>{o.customerName}</strong></div>
                  <div className="text-[10px] text-muted-foreground">Próxima Ação: {o.nextActionName || "Sem ação agendada"}</div>

                  <div className="pt-2 border-t border-border/30 flex justify-between gap-1">
                    <Button
                      size="xs"
                      variant="outline"
                      onClick={() => handleStageAdvance(o.id, "perdida")}
                      className="rounded-full text-rose-500 border-rose-500/10 hover:bg-rose-500/10 text-[9px] px-2 h-7"
                    >
                      Perdida
                    </Button>
                    <Button
                      size="xs"
                      onClick={() => handleStageAdvance(o.id, st === "contato" ? "orcamento" : "negociacao")}
                      className="rounded-full h-7 px-2.5 text-[10px] font-semibold flex items-center gap-1"
                    >
                      Avançar <ChevronRight className="h-3 w-3" />
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        ))}
      </div>

      {/* Dialog: Lost Reason */}
      {openLostDialog && (
        <Dialog open={openLostDialog} onOpenChange={setOpenLostDialog}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-rose-500">Oportunidade Perdida</DialogTitle>
              <DialogDescription className="text-xs">Obrigatório informar a justificativa e causa raiz da perda para alimentar os relatórios de conversão.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Motivo do Fechamento Negativo</label>
                <select className="w-full h-9 rounded-xl border border-border bg-card px-3 text-xs">
                  <option value="price">Preço alto / Concorrente</option>
                  <option value="lead_ghost">Falta de retorno do cliente</option>
                  <option value="product_out">Produto indisponível</option>
                </select>
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Justificativa Detalhada</label>
                <Input className="h-9 rounded-xl text-xs" value={lostReason} onChange={(e) => setLostReason(e.target.value)} placeholder="Ex.: Achou o valor das lentes multifocais superior ao orçamento do concorrente..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenLostDialog(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleConfirmLost} className="rounded-full text-xs font-semibold h-9 px-4 bg-rose-500 hover:bg-rose-600 text-white">Marcar como Perdida</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
