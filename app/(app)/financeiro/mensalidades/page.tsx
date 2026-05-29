"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import { DataTable, type DataTableColumn } from "@/components/data-display/DataTable";
import { StatusBadge } from "@/components/status/StatusBadge";
import { Input } from "@/components/ui/input";
import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { apiFetch } from "@/lib/apiFetch";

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
};

function formatMoney(amount: number) {
  return new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL"
  }).format(Number.isFinite(amount) ? amount : 0);
}

function formatDate(date: string | null | undefined) {
  if (!date) return "-";
  const d = new Date(date);
  if (Number.isNaN(d.getTime())) return "-";
  return d.toLocaleDateString("pt-BR");
}

function formatDateTime(date: string | null | undefined) {
  if (!date) return "-";
  const d = new Date(date);
  if (Number.isNaN(d.getTime())) return "-";
  return d.toLocaleString("pt-BR");
}

function subscriptionStatusUi(status: string | null | undefined) {
  const s = String(status ?? "").trim().toLowerCase();
  if (s === "active") return { label: "Ativa", variant: "success" as const };
  if (s === "trialing") return { label: "Trial", variant: "default" as const };
  if (s === "past_due") return { label: "Em atraso", variant: "warning" as const };
  if (s === "suspended") return { label: "Suspensa", variant: "error" as const };
  if (s === "canceled") return { label: "Cancelada", variant: "error" as const };
  return { label: status ? String(status) : "-", variant: "default" as const };
}

function invoiceStatusUi(status: string | null | undefined) {
  const s = String(status ?? "").trim().toLowerCase();
  if (s === "paid") return { label: "Paga", variant: "success" as const };
  if (s === "open") return { label: "Aberta", variant: "default" as const };
  if (s === "overdue") return { label: "Vencida", variant: "warning" as const };
  if (s === "canceled") return { label: "Cancelada", variant: "error" as const };
  return { label: status ? String(status) : "-", variant: "default" as const };
}

function providerStatusUi(status: string | null | undefined) {
  const s = String(status ?? "").trim().toLowerCase();
  if (!s) return { label: "-", variant: "default" as const };

  const success = new Set(["received", "confirmed", "paid"]);
  const warning = new Set(["overdue", "pending", "waiting", "unpaid"]);
  const error = new Set(["deleted", "canceled", "refunded", "chargeback"]);

  if (success.has(s)) return { label: String(status), variant: "success" as const };
  if (warning.has(s)) return { label: String(status), variant: "warning" as const };
  if (error.has(s)) return { label: String(status), variant: "error" as const };

  return { label: String(status), variant: "default" as const };
}

export default function MensalidadesPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(true);
  const [subscription, setSubscription] = useState<SubscriptionDto | null>(null);
  const [invoices, setInvoices] = useState<InvoiceDto[]>([]);
  const [actionLoading, setActionLoading] = useState<"pix" | "boleto" | "link" | "refresh" | null>(null);
  const [filterStatus, setFilterStatus] = useState<string>("all");
  const [filterCompetence, setFilterCompetence] = useState<string>("");
  const [filterCompetenceQuery, setFilterCompetenceQuery] = useState<string>("");
  const [onlyOpenOverdue, setOnlyOpenOverdue] = useState<boolean>(false);
  const [detailsOpen, setDetailsOpen] = useState(false);
  const [selectedInvoiceId, setSelectedInvoiceId] = useState<string | null>(null);

  const [priorityPulse, setPriorityPulse] = useState(false);
  const priorityRef = useRef(null as HTMLDivElement | null);

  const openInvoice = useMemo(() => {
    const ordered = [...invoices].sort((a, b) => {
      const pri = (x: InvoiceDto) => (x.status === "overdue" ? 0 : x.status === "open" ? 1 : 2);
      return pri(a) - pri(b);
    });
    return ordered.find((x) => x.status === "open" || x.status === "overdue") ?? null;
  }, [invoices]);

  const billingSummary = useMemo(() => {
    const counts = {
      overdue: 0,
      open: 0,
      paid: 0,
      canceled: 0
    };

    let totalOpenAmount = 0;
    for (const inv of invoices) {
      const s = String(inv.status ?? "").trim().toLowerCase();
      if (s === "overdue") counts.overdue += 1;
      else if (s === "open") counts.open += 1;
      else if (s === "paid") counts.paid += 1;
      else if (s === "canceled") counts.canceled += 1;

      if (s === "open" || s === "overdue") {
        totalOpenAmount += Number.isFinite(inv.amount) ? inv.amount : 0;
      }
    }

    return { ...counts, totalOpenAmount };
  }, [invoices]);

  async function load() {
    setLoading(true);
    try {
      const sub = await apiFetch<SubscriptionDto>("/api/finance/subscription");
      const list = await apiFetch<{ items: InvoiceDto[] }>("/api/finance/subscription-invoices");

      setSubscription(sub);
      setInvoices(Array.isArray(list?.items) ? list.items : []);
    } catch (err: any) {
      toast.error("Não foi possível carregar mensalidades", {
        description: String(err?.message ?? "Erro")
      });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function ensurePaymentLinks(invoiceId: string) {
    setActionLoading("refresh");
    try {
      const res = await apiFetch<any>(`/api/finance/subscription-invoices/${invoiceId}/payment-link`);
      const data = res?.data ?? res;

      setInvoices((prev) =>
        prev.map((inv) =>
          inv.id === invoiceId
            ? {
                ...inv,
                providerInvoiceId: data?.providerInvoiceId ?? inv.providerInvoiceId,
                status: inv.status,
                provider: inv.provider,
                ...(data?.providerStatus ? { providerStatus: data.providerStatus } : {}),
                ...(data?.paymentLinkUrl ? { paymentLinkUrl: data.paymentLinkUrl } : {}),
                ...(data?.boletoUrl ? { boletoUrl: data.boletoUrl } : {}),
                ...(data?.pixCopyPaste ? { pixCopyPaste: data.pixCopyPaste } : {})
              }
            : inv
        )
      );

      return data;
    } catch (err: any) {
      toast.error("Falha ao consultar o provedor de pagamento", {
        description: String(err?.message ?? "Erro")
      });
      return null;
    } finally {
      setActionLoading(null);
    }
  }

  useEffect(() => {
    if (!subscription) return;
    if (subscription.status === "suspended") return;
    try {
      window.sessionStorage.removeItem("subscription_suspended");
    } catch {
      // ignore
    }
  }, [subscription]);

  async function requestGrace() {
    try {
      await apiFetch("/api/finance/subscription", {
        method: "POST",
        body: { days: 3 }
      });

      toast.success("Liberação por confiança solicitada", {
        description: "Se disponível, você terá 3 dias para regularizar o pagamento."
      });

      await load();
    } catch (err: any) {
      toast.error("Não foi possível solicitar liberação", {
        description: String(err?.message ?? "Erro")
      });
    }
  }

  const statusLabel = subscription?.status ?? "";

  const subUi = subscriptionStatusUi(subscription?.status);

  const invoicesSorted = useMemo(() => {
    return [...invoices].sort((a, b) => {
      const aKey = a.competence ?? a.issueDate ?? "";
      const bKey = b.competence ?? b.issueDate ?? "";
      return String(bKey).localeCompare(String(aKey));
    });
  }, [invoices]);

  const competenceOptions = useMemo(() => {
    const set = new Set<string>();
    for (const inv of invoices) {
      const c = (inv.competence ?? "").trim();
      if (c) set.add(c);
    }
    return Array.from(set).sort((a, b) => b.localeCompare(a));
  }, [invoices]);

  const invoicesFiltered = useMemo(() => {
    const status = String(filterStatus ?? "all").trim().toLowerCase();
    const comp = filterCompetence.trim();
    const compQuery = filterCompetenceQuery.trim();

    return invoicesSorted.filter((inv) => {
      if (onlyOpenOverdue && inv.status !== "open" && inv.status !== "overdue") return false;
      if (status !== "all" && String(inv.status ?? "").toLowerCase() !== status) return false;
      if (comp && String(inv.competence ?? "") !== comp) return false;
      if (compQuery && !String(inv.competence ?? "").includes(compQuery)) return false;
      return true;
    });
  }, [filterCompetence, filterCompetenceQuery, filterStatus, invoicesSorted, onlyOpenOverdue]);

  const selectedInvoice = useMemo(() => {
    if (!selectedInvoiceId) return null;
    return invoices.find((x) => x.id === selectedInvoiceId) ?? null;
  }, [invoices, selectedInvoiceId]);

  const invoiceColumns: DataTableColumn<InvoiceDto>[] = useMemo(
    () => [
      {
        key: "competence",
        header: "Competência",
        render: (row) => <span className="font-medium tabular-nums">{row.competence ?? "-"}</span>
      },
      {
        key: "dueDate",
        header: "Vencimento",
        render: (row) => <span className="tabular-nums">{formatDate(row.dueDate)}</span>
      },
      {
        key: "status",
        header: "Status",
        render: (row) => {
          const ui = invoiceStatusUi(row.status);
          return <StatusBadge label={ui.label} variant={ui.variant} />;
        }
      },
      {
        key: "providerStatus",
        header: "Provedor",
        render: (row) => {
          const ui = providerStatusUi(row.providerStatus);
          return ui.label === "-" ? <span className="text-xs text-muted-foreground">-</span> : <StatusBadge label={ui.label} variant={ui.variant} />;
        }
      },
      {
        key: "amount",
        header: "Valor",
        render: (row) => <span className="font-semibold tabular-nums">{formatMoney(row.amount)}</span>
      },
      {
        key: "paidAt",
        header: "Pago em",
        render: (row) => <span className="tabular-nums">{formatDateTime(row.paidAt)}</span>
      },
      {
        key: "overdueAt",
        header: "Atrasado desde",
        render: (row) => <span className="tabular-nums">{formatDateTime(row.overdueAt)}</span>
      },
      {
        key: "actions",
        header: "Ações",
        render: (row) => {
          const actionable = row.status === "open" || row.status === "overdue";
          const disabled = actionLoading !== null;

          return (
            <div className="flex flex-wrap gap-2">
              <Button
                variant="outline"
                size="sm"
                disabled={disabled}
                onClick={() => {
                  setSelectedInvoiceId(row.id);
                  setDetailsOpen(true);
                }}
              >
                Ver detalhes
              </Button>

              <Button
                variant="outline"
                size="sm"
                disabled={disabled || !actionable}
                onClick={() => ensurePaymentLinks(row.id)}
              >
                {actionLoading === "refresh" ? "Atualizando..." : "Atualizar dados"}
              </Button>

              <Button
                variant="secondary"
                size="sm"
                disabled={disabled || !actionable}
                onClick={async () => {
                  setActionLoading("pix");
                  try {
                    let pix = row.pixCopyPaste ?? null;
                    if (!pix) {
                      const data = await ensurePaymentLinks(row.id);
                      pix = data?.pixCopyPaste ?? null;
                    }

                    if (!pix) {
                      toast.error("PIX indisponível", {
                        description: "Não foi possível obter o PIX para esta cobrança. Atualize os dados ou use boleto/link."
                      });
                      return;
                    }

                    await navigator.clipboard.writeText(pix);
                    toast.success("PIX copiado", { description: "Código PIX copiado para a área de transferência." });
                  } catch (err: any) {
                    toast.error("Não foi possível copiar o PIX", {
                      description: String(err?.message ?? "Erro")
                    });
                  } finally {
                    setActionLoading(null);
                  }
                }}
              >
                {actionLoading === "pix" ? "Copiando..." : "PIX"}
              </Button>

              <Button
                variant="secondary"
                size="sm"
                disabled={disabled || !actionable}
                onClick={async () => {
                  setActionLoading("boleto");
                  try {
                    let url = row.boletoUrl ?? null;
                    if (!url) {
                      const data = await ensurePaymentLinks(row.id);
                      url = data?.boletoUrl ?? null;
                    }

                    if (!url) {
                      toast.error("Boleto indisponível", {
                        description: "Não foi possível obter o boleto desta cobrança. Atualize os dados ou use PIX/link."
                      });
                      return;
                    }

                    window.open(url, "_blank", "noopener,noreferrer");
                  } catch (err: any) {
                    toast.error("Não foi possível abrir o boleto", {
                      description: String(err?.message ?? "Erro")
                    });
                  } finally {
                    setActionLoading(null);
                  }
                }}
              >
                {actionLoading === "boleto" ? "Abrindo..." : "Boleto"}
              </Button>

              <Button
                variant="secondary"
                size="sm"
                disabled={disabled || !actionable}
                onClick={async () => {
                  setActionLoading("link");
                  try {
                    let url = row.paymentLinkUrl ?? null;
                    if (!url) {
                      const data = await ensurePaymentLinks(row.id);
                      url = data?.paymentLinkUrl ?? null;
                    }

                    if (!url) {
                      toast.error("Link indisponível", {
                        description: "Não foi possível obter o link de pagamento desta cobrança."
                      });
                      return;
                    }

                    window.open(url, "_blank", "noopener,noreferrer");
                  } catch (err: any) {
                    toast.error("Não foi possível abrir o link", {
                      description: String(err?.message ?? "Erro")
                    });
                  } finally {
                    setActionLoading(null);
                  }
                }}
              >
                {actionLoading === "link" ? "Abrindo..." : "Link"}
              </Button>
            </div>
          );
        }
      }
    ],
    [actionLoading]
  );

  return (
    <div className="space-y-6">
      <Breadcrumbs items={[{ label: "Dashboard", href: "/dashboard" }, { label: "Financeiro", href: "/financeiro" }, { label: "Mensalidades" }]} />

      <PageTitle
        title="Mensalidades"
        description="Acompanhe o status da sua assinatura e regularize pagamentos em aberto."
      />

      <div
        className={
          subscription?.status === "suspended"
            ? "rounded-2xl border border-rose-500/25 bg-white dark:bg-background p-6 shadow-sm"
            : subscription?.status === "past_due"
              ? "rounded-2xl border border-orange-500/25 bg-white dark:bg-background p-6 shadow-sm"
              : "rounded-2xl border bg-white dark:bg-background p-6 shadow-sm"
        }
      >
        <div className="flex flex-col gap-3 md:flex-row md:items-start md:justify-between">
          <div>
            <div className="flex items-center gap-3">
              <h2 className="text-base font-semibold">Assinatura</h2>
              {loading ? <StatusBadge label="Carregando..." variant="default" /> : <StatusBadge label={subUi.label} variant={subUi.variant} />}
            </div>
            <p className="mt-1 text-sm text-muted-foreground">
              {subscription?.status === "suspended"
                ? "Sua assinatura está suspensa por pendência financeira. Regularize o pagamento para liberar o acesso ao sistema."
                : subscription?.status === "past_due"
                  ? "Existem mensalidades em atraso. Regularize para evitar bloqueio de acesso."
                  : "Assim que o pagamento for confirmado, o acesso é liberado automaticamente."}
            </p>
          </div>

          <div className="flex flex-col gap-2 sm:flex-row">
            <Button onClick={load} disabled={loading || actionLoading !== null} variant="outline">
              Atualizar
            </Button>
            {subscription?.status && (subscription.status === "suspended" || subscription.status === "past_due") && openInvoice ? (
              <Button
                disabled={loading || actionLoading !== null}
                onClick={async () => {
                  try {
                    setPriorityPulse(true);
                    setTimeout(() => setPriorityPulse(false), 1200);

                    if (priorityRef?.current) {
                      priorityRef.current.scrollIntoView({ behavior: "smooth", block: "start" });
                    }

                    await ensurePaymentLinks(openInvoice.id);
                  } catch {
                    // ignore
                  }
                }}
              >
                Regularizar agora
              </Button>
            ) : null}
            <Button
              onClick={requestGrace}
              disabled={loading || Boolean(subscription?.graceUntil)}
              variant="secondary"
              className="bg-emerald-600 text-white hover:bg-emerald-700"
              title={subscription?.graceUntil ? "Liberação já está ativa" : ""}
            >
              Liberação de confiança (3 dias)
            </Button>
            {subscription?.status && subscription.status !== "suspended" ? (
              <Button onClick={() => router.replace("/dashboard")} disabled={loading} variant="outline">
                Voltar ao sistema
              </Button>
            ) : null}
          </div>
        </div>

        <div className="mt-5 grid gap-3 md:grid-cols-4">
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Plano</p>
            <p className="mt-1 text-sm font-semibold">{loading ? "Carregando..." : subscription?.planCode || "-"}</p>
            <p className="mt-1 text-xs text-muted-foreground">{subscription ? `${formatMoney(subscription.monthlyAmount)} / mês` : ""}</p>
          </div>

          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Trial até</p>
            <p className="mt-1 text-sm font-semibold">{loading ? "Carregando..." : formatDateTime(subscription?.trialEndsAt)}</p>
          </div>

          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Próxima cobrança</p>
            <p className="mt-1 text-sm font-semibold">{loading ? "Carregando..." : formatDateTime(subscription?.nextBillingAt)}</p>
          </div>

          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Confiança</p>
            <p className="mt-1 text-sm font-semibold">
              {loading ? "Carregando..." : subscription?.graceUntil ? `Ativa até ${formatDateTime(subscription.graceUntil)}` : "Não ativa"}
            </p>
          </div>
        </div>

        {openInvoice ? (
          <div
            ref={priorityRef as any}
            className={
              "mt-5 rounded-xl border bg-white dark:bg-background p-4 shadow-sm transition-shadow " +
              (priorityPulse ? "shadow-[0_0_0_4px_rgba(249,115,22,0.18)]" : "")
            }
          >
            <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <p className="text-xs font-medium text-muted-foreground">Mensalidade prioritária</p>
                <div className="mt-1 flex flex-wrap items-center gap-2">
                  <span className="text-sm font-semibold">{openInvoice.competence ?? "-"}</span>
                  <StatusBadge {...invoiceStatusUi(openInvoice.status)} />
                  <span className="text-sm text-muted-foreground">Vence em {formatDate(openInvoice.dueDate)}</span>
                  <span className="text-sm font-semibold">{formatMoney(openInvoice.amount)}</span>
                </div>
              </div>

              <div className="flex flex-wrap gap-2">
                <Button
                  variant="outline"
                  disabled={actionLoading !== null}
                  onClick={() => ensurePaymentLinks(openInvoice.id)}
                >
                  {actionLoading === "refresh" ? "Atualizando..." : "Atualizar/gerar pagamento"}
                </Button>
              </div>
            </div>
          </div>
        ) : null}
      </div>

      <div className="rounded-2xl border bg-white dark:bg-background p-6 shadow-sm">
        <div className="flex items-center justify-between gap-3">
          <div>
            <h2 className="text-base font-semibold">Mensalidades</h2>
            <p className="mt-1 text-sm text-muted-foreground">Histórico e detalhes das cobranças da assinatura.</p>
          </div>
        </div>

        <div className="mt-4 grid gap-3 md:grid-cols-5">
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Vencidas</p>
            <p className="mt-1 text-sm font-semibold tabular-nums">{billingSummary.overdue}</p>
          </div>
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Abertas</p>
            <p className="mt-1 text-sm font-semibold tabular-nums">{billingSummary.open}</p>
          </div>
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Pagas</p>
            <p className="mt-1 text-sm font-semibold tabular-nums">{billingSummary.paid}</p>
          </div>
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Canceladas</p>
            <p className="mt-1 text-sm font-semibold tabular-nums">{billingSummary.canceled}</p>
          </div>
          <div className="rounded-xl border bg-white dark:bg-background px-4 py-3 shadow-sm">
            <p className="text-xs font-medium text-muted-foreground">Total em aberto</p>
            <p className="mt-1 text-sm font-semibold tabular-nums">{formatMoney(billingSummary.totalOpenAmount)}</p>
          </div>
        </div>

        <div className="mt-4 grid gap-3 md:grid-cols-12">
          <div className="md:col-span-3">
            <p className="text-xs font-medium text-muted-foreground mb-1">Status</p>
            <Select value={filterStatus} onValueChange={setFilterStatus}>
              <SelectTrigger className="w-full">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todos</SelectItem>
                <SelectItem value="open">Aberta</SelectItem>
                <SelectItem value="overdue">Vencida</SelectItem>
                <SelectItem value="paid">Paga</SelectItem>
                <SelectItem value="canceled">Cancelada</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div className="md:col-span-3">
            <p className="text-xs font-medium text-muted-foreground mb-1">Competência</p>
            <Select value={filterCompetence || "all"} onValueChange={(v) => setFilterCompetence(v === "all" ? "" : v)}>
              <SelectTrigger className="w-full">
                <SelectValue placeholder="Todas" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todas</SelectItem>
                {competenceOptions.map((c) => (
                  <SelectItem key={c} value={c}>
                    {c}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <div className="md:col-span-3">
            <p className="text-xs font-medium text-muted-foreground mb-1">Somente em aberto/atrasadas</p>
            <div className="flex items-center gap-2">
              <input
                type="checkbox"
                className="h-4 w-4 rounded border-border/80 text-primary focus-visible:ring-ring"
                checked={onlyOpenOverdue}
                onChange={(e) => setOnlyOpenOverdue(e.target.checked)}
              />
              <span className="text-sm text-muted-foreground">Exibir só pendentes</span>
            </div>
          </div>

          <div className="md:col-span-3">
            <p className="text-xs font-medium text-muted-foreground mb-1">Busca rápida</p>
            <Input
              placeholder="Ex.: 2026-05"
              value={filterCompetenceQuery}
              onChange={(e) => setFilterCompetenceQuery(e.target.value)}
            />
          </div>
        </div>

        <div className="mt-4">
          <DataTable
            columns={invoiceColumns}
            data={invoicesFiltered}
            isLoading={loading}
            emptyMessage="Nenhuma mensalidade encontrada para esta assinatura."
            getRowClassName={(row) =>
              row.status === "overdue"
                ? "bg-orange-500/5 hover:bg-orange-500/10"
                : row.status === "open"
                  ? "bg-primary/0"
                  : ""
            }
            onRowClick={(row) => {
              setSelectedInvoiceId(row.id);
              setDetailsOpen(true);
            }}
          />
        </div>
      </div>

      <Sheet open={detailsOpen} onOpenChange={setDetailsOpen}>
        <SheetContent className="sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Detalhes da mensalidade</SheetTitle>
            <SheetDescription>Visualização auditável (sem payload e sem dados sensíveis).</SheetDescription>
          </SheetHeader>

          <div className="px-4 space-y-4">
            {!selectedInvoice ? (
              <p className="text-sm text-muted-foreground">Nenhuma mensalidade selecionada.</p>
            ) : (
              <div className="space-y-4">
                <div className="grid grid-cols-2 gap-3">
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Competência</p>
                    <p className="mt-1 text-sm font-semibold tabular-nums">{selectedInvoice.competence ?? "-"}</p>
                  </div>
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Valor</p>
                    <p className="mt-1 text-sm font-semibold tabular-nums">{formatMoney(selectedInvoice.amount)}</p>
                  </div>
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Vencimento</p>
                    <p className="mt-1 text-sm font-semibold tabular-nums">{formatDate(selectedInvoice.dueDate)}</p>
                  </div>
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Status interno</p>
                    <div className="mt-1">
                      <StatusBadge {...invoiceStatusUi(selectedInvoice.status)} />
                    </div>
                  </div>
                </div>

                <div className="rounded-xl border bg-white dark:bg-background p-3 shadow-sm">
                  <p className="text-xs text-muted-foreground">Status do provedor</p>
                  <p className="mt-1 text-sm font-semibold tabular-nums">{selectedInvoice.providerStatus ?? "-"}</p>
                  <p className="mt-2 text-xs text-muted-foreground">ID no provedor</p>
                  <p className="mt-1 text-sm font-semibold tabular-nums break-all">{selectedInvoice.providerInvoiceId ?? "-"}</p>
                </div>

                <div className="grid grid-cols-2 gap-3">
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Pago em</p>
                    <p className="mt-1 text-sm font-semibold tabular-nums">{formatDateTime(selectedInvoice.paidAt)}</p>
                  </div>
                  <div className="rounded-xl border bg-white dark:bg-background px-3 py-2 shadow-sm">
                    <p className="text-xs text-muted-foreground">Atrasado desde</p>
                    <p className="mt-1 text-sm font-semibold tabular-nums">{formatDateTime(selectedInvoice.overdueAt)}</p>
                  </div>
                </div>

                <div className="rounded-xl border bg-white dark:bg-background p-3 shadow-sm">
                  <p className="text-xs text-muted-foreground">Links disponíveis</p>
                  <div className="mt-2 flex flex-wrap gap-2">
                    <Button
                      variant="outline"
                      disabled={actionLoading !== null || (selectedInvoice.status !== "open" && selectedInvoice.status !== "overdue")}
                      onClick={() => ensurePaymentLinks(selectedInvoice.id)}
                    >
                      {actionLoading === "refresh" ? "Atualizando..." : "Atualizar/gerar pagamento"}
                    </Button>

                    <Button
                      variant="secondary"
                      className="bg-emerald-600 text-white hover:bg-emerald-700"
                      disabled={actionLoading !== null || (selectedInvoice.status !== "open" && selectedInvoice.status !== "overdue")}
                      onClick={async () => {
                        setActionLoading("pix");
                        try {
                          let pix = selectedInvoice.pixCopyPaste ?? null;
                          if (!pix) {
                            const data = await ensurePaymentLinks(selectedInvoice.id);
                            pix = data?.pixCopyPaste ?? null;
                          }

                          if (!pix) {
                            toast.error("PIX indisponível", {
                              description: "Não foi possível obter o PIX desta cobrança. Atualize os dados ou use boleto/link."
                            });
                            return;
                          }

                          await navigator.clipboard.writeText(pix);
                          toast.success("PIX copiado", { description: "Código PIX copiado para a área de transferência." });
                        } catch (err: any) {
                          toast.error("Não foi possível copiar o PIX", {
                            description: String(err?.message ?? "Erro")
                          });
                        } finally {
                          setActionLoading(null);
                        }
                      }}
                    >
                      {actionLoading === "pix" ? "Copiando..." : "PIX"}
                    </Button>

                    <Button
                      variant="secondary"
                      className="bg-indigo-600 text-white hover:bg-indigo-700"
                      disabled={actionLoading !== null || (selectedInvoice.status !== "open" && selectedInvoice.status !== "overdue")}
                      onClick={async () => {
                        setActionLoading("boleto");
                        try {
                          let url = selectedInvoice.boletoUrl ?? null;
                          if (!url) {
                            const data = await ensurePaymentLinks(selectedInvoice.id);
                            url = data?.boletoUrl ?? null;
                          }

                          if (!url) {
                            toast.error("Boleto indisponível", {
                              description: "Não foi possível obter o boleto desta cobrança. Atualize os dados ou use PIX/link."
                            });
                            return;
                          }

                          window.open(url, "_blank", "noopener,noreferrer");
                        } catch (err: any) {
                          toast.error("Não foi possível abrir o boleto", {
                            description: String(err?.message ?? "Erro")
                          });
                        } finally {
                          setActionLoading(null);
                        }
                      }}
                    >
                      {actionLoading === "boleto" ? "Abrindo..." : "Boleto"}
                    </Button>

                    <Button
                      variant="secondary"
                      className="bg-sky-600 text-white hover:bg-sky-700"
                      disabled={actionLoading !== null || (selectedInvoice.status !== "open" && selectedInvoice.status !== "overdue")}
                      onClick={async () => {
                        setActionLoading("link");
                        try {
                          let url = selectedInvoice.paymentLinkUrl ?? null;
                          if (!url) {
                            const data = await ensurePaymentLinks(selectedInvoice.id);
                            url = data?.paymentLinkUrl ?? null;
                          }

                          if (!url) {
                            toast.error("Link indisponível", {
                              description: "Não foi possível obter o link de pagamento desta cobrança."
                            });
                            return;
                          }

                          window.open(url, "_blank", "noopener,noreferrer");
                        } catch (err: any) {
                          toast.error("Não foi possível abrir o link", {
                            description: String(err?.message ?? "Erro")
                          });
                        } finally {
                          setActionLoading(null);
                        }
                      }}
                    >
                      {actionLoading === "link" ? "Abrindo..." : "Link"}
                    </Button>
                  </div>
                </div>
              </div>
            )}
          </div>

          <SheetFooter>
            <Button variant="outline" onClick={() => setDetailsOpen(false)}>
              Fechar
            </Button>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </div>
  );
}
