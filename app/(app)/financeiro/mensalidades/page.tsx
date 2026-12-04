"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { apiFetch } from "@/lib/apiFetch";

// Core UI & Layout Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";

// Icons
import {
  CreditCard,
  RefreshCcw,
  CheckCircle,
  HelpCircle,
  AlertTriangle,
  ExternalLink,
  Copy,
  Clock,
  Unlock,
  CornerDownRight
} from "lucide-react";

import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";

type SubscriptionDto = {
  id: string;
  status: string;
  planCode: string;
  monthlyAmount: number;
  currency: string;
  trialStartedAt?: string | null;
  trialEndsAt?: string | null;
  currentPeriodStartedAt?: string | null;
  currentPeriodEndsAt?: string | null;
  nextBillingAt?: string | null;
  graceUntil?: string | null;
  lastManualGraceAt?: string | null;
  provider: string;
  providerSubscriptionId?: string | null;
};

type InvoiceDto = {
  id: string;
  subscriptionId: string;
  competence?: string | null;
  status: string;
  issueDate: string;
  dueDate: string;
  paidAt?: string | null;
  overdueAt?: string | null;
  amount: number;
  currency: string;
  provider: string;
  providerInvoiceId?: string | null;
  providerStatus?: string | null;
  paymentLinkUrl?: string | null;
  boletoUrl?: string | null;
  pixCopyPaste?: string | null;
  branchName?: string | null;
  legalEntityCnpj?: string | null;
  planCodeSnapshot?: string | null;
  baseAmount?: number | null;
  discountAmount?: number | null;
};

function formatDateTime(date: string | null | undefined) {
  if (!date) return "-";
  const d = new Date(date);
  if (Number.isNaN(d.getTime())) return "-";
  return d.toLocaleString("pt-BR");
}

export default function MensalidadesPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(true);
  const [subscription, setSubscription] = useState<SubscriptionDto | null>(null);
  const [invoices, setInvoices] = useState<InvoiceDto[]>([]);
  const [actionLoading, setActionLoading] = useState<"pix" | "boleto" | "link" | "refresh" | "grace" | null>(null);

  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [selectedInvoiceId, setSelectedInvoiceId] = useState<string | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  const selectedInvoice = useMemo(() => invoices.find(inv => inv.id === selectedInvoiceId) ?? null, [invoices, selectedInvoiceId]);

  async function load() {
    setLoading(true);
    try {
      const subRes = (await apiFetch("/api/admin-saas/finance/subscription")) as any;
      if (subRes.ok) {
        const subData = await subRes.json();
        setSubscription(subData);
      }
      const invRes = (await apiFetch("/api/admin-saas/finance/invoices")) as any;
      if (invRes.ok) {
        const invData = await invRes.json();
        setInvoices(Array.isArray(invData) ? invData : invData.items || []);
      }
    } catch (e: any) {
      toast.error("Erro ao carregar dados da assinatura");
    } finally {
      setLoading(false);
    }
  }

  async function ensurePaymentLinks(invoiceId: string) {
    setActionLoading("refresh");
    try {
      const res = (await apiFetch(`/api/admin-saas/finance/invoices/${invoiceId}/links`, { method: "POST" })) as any;
      if (!res.ok) throw new Error("Erro ao obter links");
      const nextInvoice = (await res.json()) as InvoiceDto;
      setInvoices((prev) => prev.map((x) => (x.id === invoiceId ? nextInvoice : x)));
      toast.success("Dados de pagamento atualizados.");
      return nextInvoice;
    } catch (err: any) {
      toast.error("Erro ao atualizar dados", { description: err?.message ?? "Tente novamente." });
      return null;
    } finally {
      setActionLoading(null);
    }
  }

  async function requestGrace() {
    setActionLoading("grace");
    try {
      const res = (await apiFetch("/api/admin-saas/finance/subscription/grace", { method: "POST" })) as any;
      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao liberar: ${res.status}`);
      toast.success("Liberação efetuada!", { description: "Seu sistema está liberado por 3 dias." });
      load();
    } catch (err: any) {
      toast.error("Falha ao liberar", { description: err?.message ?? "Liberação excedida ou indisponível." });
    } finally {
      setActionLoading(null);
    }
  }

  useEffect(() => {
    load();
  }, []);

  // MRR and billing metrics
  const kpis: FinancialKpi[] = useMemo(() => {
    const monthlyAmt = subscription?.monthlyAmount ?? 0;
    const totalOpen = invoices.filter(i => i.status === "open" || i.status === "overdue").reduce((acc, i) => acc + i.amount, 0);
    const totalVencidas = invoices.filter(i => i.status === "overdue").length;

    return [
      {
        id: "plan_mrr",
        title: "Mensalidade do Plano",
        value: monthlyAmt,
        format: "currency",
        iconName: "card",
        changeLabel: subscription?.planCode ? `Plano: ${subscription.planCode}` : "—"
      },
      {
        id: "total_aberto",
        title: "Total em Aberto",
        value: totalOpen,
        format: "currency",
        iconName: "piggy"
      },
      {
        id: "vencidas_count",
        title: "Faturas Vencidas",
        value: totalVencidas,
        format: "number",
        iconName: "warning",
        changeLabel: totalVencidas > 0 ? "Requer Regularização" : "Mensalidades em dia"
      }
    ];
  }, [subscription, invoices]);

  // Insights
  const insights: FinancialInsight[] = useMemo(() => {
    const list: FinancialInsight[] = [];
    if (subscription?.status === "suspended") {
      list.push({
        id: "suspended_sub",
        type: "error",
        message: "Assinatura suspensa por inadimplência. Use a Liberação de Confiança para liberar temporariamente por 3 dias."
      });
    } else if (subscription?.status === "past_due") {
      list.push({
        id: "past_due_sub",
        type: "warning",
        message: "Existem mensalidades em atraso. Efetue o pagamento para evitar o bloqueio da conta."
      });
    }
    return list;
  }, [subscription]);

  // Action links helper
  const handlePixCopy = async (row: InvoiceDto) => {
    let pix = row.pixCopyPaste ?? null;
    if (!pix) {
      const data = await ensurePaymentLinks(row.id);
      pix = data?.pixCopyPaste ?? null;
    }
    if (pix) {
      await navigator.clipboard.writeText(pix);
      toast.success("PIX copiado!");
    }
  };

  const handleOpenLink = async (row: InvoiceDto, type: "boleto" | "link") => {
    let url = type === "boleto" ? row.boletoUrl : row.paymentLinkUrl;
    if (!url) {
      const data = await ensurePaymentLinks(row.id);
      url = data ? (type === "boleto" ? data.boletoUrl : data.paymentLinkUrl) : null;
    }
    if (url) {
      window.open(url, "_blank", "noopener,noreferrer");
    } else {
      toast.error("Link de pagamento indisponível.");
    }
  };

  // Filtered invoices
  const filteredInvoices = useMemo(() => {
    return invoices.filter((i) => {
      if (filterState.status && filterState.status !== "all" && i.status !== filterState.status) return false;
      return true;
    });
  }, [invoices, filterState]);

  // Columns definition
  const columns: ColumnDef<InvoiceDto>[] = [
    {
      id: "filial",
      header: "Loja / CNPJ",
      cell: (row) => (
        <div className="flex flex-col gap-0.5">
          <div className="flex items-center gap-1.5">
            <span className="font-semibold text-slate-800 dark:text-slate-100">
              {row.branchName || "Matriz Principal"}
            </span>
            {row.planCodeSnapshot && (
              <span className={cn(
                "text-[10px] uppercase font-bold px-1.5 py-0.5 rounded tracking-wider",
                row.planCodeSnapshot.toUpperCase() === "PRO"
                  ? "bg-purple-100 text-purple-700 dark:bg-purple-950/60 dark:text-purple-300 border border-purple-200"
                  : "bg-blue-100 text-blue-700 dark:bg-blue-950/60 dark:text-blue-300 border border-blue-200"
              )}>
                {row.planCodeSnapshot}
              </span>
            )}
          </div>
          {row.legalEntityCnpj && (
            <span className="text-xs text-muted-foreground font-mono">
              CNPJ: {row.legalEntityCnpj}
            </span>
          )}
        </div>
      ),
      enableSorting: true,
      sortingKey: "branchName"
    },
    {
      id: "competencia",
      header: "Competência",
      cell: (row) => <span className="font-bold">{row.competence || "Mensalidade"}</span>,
      enableSorting: true,
      sortingKey: "competence"
    },
    {
      id: "vencimento",
      header: "Vencimento",
      cell: (row) => <span>{new Date(row.dueDate).toLocaleDateString("pt-BR")}</span>,
      enableSorting: true,
      sortingKey: "dueDate"
    },
    {
      id: "valor",
      header: "Valor",
      cell: (row) => <span className="font-bold">{formatBRL(row.amount * 100)}</span>,
      enableSorting: true,
      sortingKey: "amount"
    },
    {
      id: "status",
      header: "Situação",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.status === "paid" && "bg-emerald-500/10 text-emerald-500",
          row.status === "open" && "bg-blue-500/10 text-blue-500",
          row.status === "overdue" && "bg-rose-500/10 text-rose-500"
        )}>
          {row.status === "paid" ? "Paga" : row.status === "open" ? "Aberta" : "Vencida"}
        </span>
      )
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        row.status !== "paid" ? (
          <div className="flex gap-1.5" onClick={(e) => e.stopPropagation()}>
            <Button size="xs" variant="outline" className="rounded-full h-7 text-[10px]" onClick={() => handlePixCopy(row)}>
              Copiar PIX
            </Button>
            <Button size="xs" variant="outline" className="rounded-full h-7 text-[10px]" onClick={() => handleOpenLink(row, "boleto")}>
              Boleto
            </Button>
          </div>
        ) : null
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Mensalidades da Assinatura"
        description="Consulte faturas de seu plano SaaS e gerencie prazos de pagamentos."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Mensalidades" }
        ]}
        pageKey="mensalidades"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={load}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>

            <Button
              onClick={requestGrace}
              disabled={loading || Boolean(subscription?.graceUntil)}
              variant="secondary"
              size="sm"
              className="h-9 rounded-full bg-emerald-600 hover:bg-emerald-700 text-white font-semibold text-xs px-4 flex items-center gap-1"
            >
              <Unlock className="h-3.5 w-3.5" />
              Liberação Confiança
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      <FinancialInsightPanel insights={insights} />

      <FinancialFilters
        onChange={setFilterState}
        options={{
          statuses: [
            { id: "all", name: "Todos" },
            { id: "open", name: "Aberta" },
            { id: "overdue", name: "Vencida" },
            { id: "paid", name: "Paga" }
          ]
        }}
      />

      <FinancialDataTable
        columns={columns}
        data={filteredInvoices}
        onRowClick={(row) => {
          setSelectedInvoiceId(row.id);
          setIsDrawerOpen(true);
        }}
      />

      {/* Drawer */}
      {selectedInvoice && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Detalhamento da Fatura #${selectedInvoice.id.slice(0, 8)}`}
          description="Consulte links e histórico de pagamento desta competência."
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Competência</span>
                      <span className="font-bold">{selectedInvoice.competence || "Mensalidade"}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Valor</span>
                      <span className="font-bold text-foreground text-sm">{formatBRL(selectedInvoice.amount * 100)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Vencimento</span>
                      <span className="font-bold">{new Date(selectedInvoice.dueDate).toLocaleDateString("pt-BR")}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Provedor</span>
                      <span className="font-bold capitalize">{selectedInvoice.provider}</span>
                    </div>
                  </div>
                  {selectedInvoice.status !== "paid" && (
                    <div className="flex flex-col gap-2">
                      <Button size="sm" variant="outline" className="w-full rounded-xl gap-1.5 h-9" onClick={() => handlePixCopy(selectedInvoice)}>
                        <Copy className="h-4 w-4" /> Copiar Código PIX
                      </Button>
                      <Button size="sm" variant="outline" className="w-full rounded-xl gap-1.5 h-9" onClick={() => handleOpenLink(selectedInvoice, "link")}>
                        <ExternalLink className="h-4 w-4" /> Abrir Link de Pagamento
                      </Button>
                    </div>
                  )}
                </div>
              )
            }
          ]}
        />
      )}
    </FinancialPageLayout>
  );
}
