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
import { ShieldAlert, ShieldCheck, User, RefreshCcw } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { Customer360 } from "@/components/crm/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function Clientes360Page() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [customers, setCustomers] = useState<Customer360[]>([
    {
      id: "1",
      name: "Lucas Silva",
      email: "lucas@email.com",
      phone: "(11) 99999-1234",
      rfmSegment: "vip",
      ltv: 2450.00,
      npsScore: 10,
      sphereOd: -2.00,
      cylinderOd: -0.75,
      sphereOe: -1.75,
      cylinderOe: -0.50,
      consentList: [
        { id: "1", purpose: "marketing_whatsapp", status: "granted", version: "1.0", updatedAt: "2026-07-10T10:00:00Z" }
      ]
    }
  ]);

  const [selectedCustomer, setSelectedCustomer] = useState<Customer360 | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [hasClinicalAccess, setHasClinicalAccess] = useState(false); // RBAC simulation toggle

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "nome",
      header: "Cliente",
      cell: (row) => <span className="font-bold">{row.name}</span>,
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "segmento",
      header: "Segmento RFM",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.rfmSegment === "vip" && "bg-amber-500/10 text-amber-500",
          row.rfmSegment === "active" && "bg-emerald-500/10 text-emerald-500",
          row.rfmSegment === "at_risk" && "bg-rose-500/10 text-rose-500"
        )}>
          {row.rfmSegment}
        </span>
      )
    },
    {
      id: "ltv",
      header: "LTV (Valor Consumido)",
      cell: (row) => <span className="font-bold">{formatBRL(row.ltv * 100)}</span>,
      enableSorting: true,
      sortingKey: "ltv"
    },
    {
      id: "nps",
      header: "Score NPS",
      cell: (row) => <span>{row.npsScore ?? "—"}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Clientes 360º"
        description="Ficha cadastral única consolidando compras, receitas ópticas, interações e consentimentos LGPD."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Clientes 360º" }
        ]}
        pageKey="crm-clientes-360"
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
        data={customers}
        onRowClick={(row: any) => {
          setSelectedCustomer(row);
          setIsDrawerOpen(true);
        }}
      />

      {/* Drawer */}
      {selectedCustomer && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={selectedCustomer.name}
          description={`Segmento: ${selectedCustomer.rfmSegment.toUpperCase()} • E-mail: ${selectedCustomer.email}`}
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Telefone</span>
                      <span className="font-bold">{selectedCustomer.phone}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">LTV Acumulado</span>
                      <span className="font-bold text-foreground">{formatBRL(selectedCustomer.ltv * 100)}</span>
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "receitas",
              label: "Receitas Ópticas",
              content: (
                <div className="space-y-4 text-xs">
                  {/* RBAC Toggle Simulation */}
                  <div className="p-3 bg-muted/10 dark:bg-white/[0.01] rounded-xl border border-border/40 flex justify-between items-center">
                    <span className="font-semibold">Modo de Acesso Técnico</span>
                    <Button
                      size="xs"
                      onClick={() => setHasClinicalAccess(!hasClinicalAccess)}
                      className={cn(
                        "rounded-full h-7 px-3.5 gap-1 font-semibold",
                        hasClinicalAccess ? "bg-emerald-500 hover:bg-emerald-600 text-white" : "bg-primary"
                      )}
                    >
                      {hasClinicalAccess ? <ShieldCheck className="h-3.5 w-3.5" /> : <ShieldAlert className="h-3.5 w-3.5" />}
                      {hasClinicalAccess ? "Liberado" : "Mascarar Dados"}
                    </Button>
                  </div>

                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40 leading-relaxed">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">OD (Grau Esférico)</span>
                      <span className="font-mono font-bold">
                        {hasClinicalAccess ? selectedCustomer.sphereOd?.toFixed(2) : "***"}
                      </span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">OE (Grau Esférico)</span>
                      <span className="font-mono font-bold">
                        {hasClinicalAccess ? selectedCustomer.sphereOe?.toFixed(2) : "***"}
                      </span>
                    </div>
                  </div>
                </div>
              )
            },
            { value: "interacoes", label: "Interações", content: <div className="text-xs text-muted-foreground">Timeline de atendimentos.</div> },
            { value: "oportunidades", label: "Oportunidades", content: <div className="text-xs text-muted-foreground">Oportunidades em aberto e perdidas.</div> },
            { value: "orcamentos", label: "Orçamentos", content: <div className="text-xs text-muted-foreground">Orçamentos e vendas anteriores.</div> },
            { value: "os", label: "OS", content: <div className="text-xs text-muted-foreground">Ordens de serviço vinculadas.</div> },
            { value: "produtos", label: "Produtos", content: <div className="text-xs text-muted-foreground">Histórico de produtos adquiridos.</div> },
            { value: "financeiro", label: "Financeiro", content: <div className="text-xs text-muted-foreground">Títulos a receber e boletos emitidos.</div> },
            { value: "tarefas", label: "Tarefas", content: <div className="text-xs text-muted-foreground">Agenda de follow-ups do cliente.</div> },
            { value: "campanhas", label: "Campanhas", content: <div className="text-xs text-muted-foreground">Campanhas disparadas.</div> },
            { value: "consentimentos", label: "Consentimentos", content: <div className="text-xs text-muted-foreground">Opt-in de canais LGPD.</div> },
            { value: "documentos", label: "Documentos", content: <div className="text-xs text-muted-foreground">Documentos anexados.</div> },
            { value: "auditoria", label: "Auditoria", content: <div className="text-xs text-muted-foreground">Auditoria de acessos e downloads.</div> }
          ]}
        />
      )}
    </FinancialPageLayout>
  );
}
