"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

import { cn } from "@/lib/utils";
import { Search, Sparkles } from "lucide-react";

import type { CrmWalletItem } from "@/features/crm/types";
import { Skeleton } from "@/components/ui/skeleton";

function formatPhoneBR(value?: string) {
  if (!value) return "—";
  const digits = value.replace(/\D/g, "");
  if (digits.length === 11) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`;
  }
  if (digits.length === 10) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  }
  return value;
}

function formatBRL(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function tempLabel(t: CrmWalletItem["temperature"]) {
  if (t === "hot") return "Quente";
  if (t === "warm") return "Morno";
  return "Frio";
}

function tempTone(t: CrmWalletItem["temperature"]) {
  if (t === "hot") return "bg-[#f97316]/15 text-[#b45309] dark:text-[#fdba74]";
  if (t === "warm") return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function statusLabel(s: CrmWalletItem["status"]) {
  if (s === "active") return "Ativo";
  if (s === "risk") return "Risco";
  return "Inativo";
}

function statusTone(s: CrmWalletItem["status"]) {
  if (s === "active") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (s === "risk") return "bg-rose-500/12 text-rose-700 dark:text-rose-300";
  return "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300";
}

export default function CrmCarteiraClientesPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [wallet, setWallet] = useState<CrmWalletItem[]>([]);
  const [q, setQ] = useState("");
  const [temperature, setTemperature] = useState<string>("all");
  const [status, setStatus] = useState<string>("all");
  const [daysNoBuy, setDaysNoBuy] = useState<string>("");

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const res = await fetch(new URL("/api/crm/wallet", window.location.origin).toString());
        if (!res.ok) throw new Error("Falha ao carregar carteira");
        const payload = (await res.json()) as { items?: CrmWalletItem[]; Items?: CrmWalletItem[] };
        const items = (payload as any).items ?? (payload as any).Items ?? [];
        if (!cancelled) setWallet(items);
      } catch {
        if (!cancelled) setWallet([]);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, []);

  const hasQ = q.trim().length > 0;
  const hasTemp = temperature !== "all";
  const hasStatus = status !== "all";
  const hasDays = daysNoBuy.trim().length > 0;

  const activeFilters = useMemo(() => {
    const chips: { id: string; label: string; onClear: () => void }[] = [];
    const qn = q.trim();
    const d = daysNoBuy.trim();

    if (qn) chips.push({ id: "q", label: `Busca: ${qn}`, onClear: () => setQ("") });
    if (temperature !== "all") {
      chips.push({
        id: "temp",
        label: `Score: ${temperature === "hot" ? "Quente" : temperature === "warm" ? "Morno" : "Frio"}`,
        onClear: () => setTemperature("all")
      });
    }
    if (status !== "all") {
      chips.push({
        id: "status",
        label: `Status: ${status === "active" ? "Ativo" : status === "risk" ? "Em risco" : "Inativo"}`,
        onClear: () => setStatus("all")
      });
    }
    if (d) chips.push({ id: "days", label: `≥ ${d} dias sem compra`, onClear: () => setDaysNoBuy("") });

    return chips;
  }, [daysNoBuy, q, status, temperature]);

  const items = useMemo(() => {
    const qn = q.trim().toLowerCase();
    const minDays = daysNoBuy.trim() ? Number(daysNoBuy) : null;

    return wallet
      .filter((i) => {
        if (qn) {
          const hay = `${i.customerName} ${i.customerCode ?? ""}`.toLowerCase();
          if (!hay.includes(qn)) return false;
        }
        if (temperature !== "all" && i.temperature !== temperature) return false;
        if (status !== "all" && i.status !== status) return false;
        if (minDays != null && Number.isFinite(minDays)) {
          const d = i.daysSinceLastPurchase ?? 9999;
          if (d < minDays) return false;
        }
        return true;
      })
      .sort((a, b) => (b.daysSinceLastPurchase ?? 9999) - (a.daysSinceLastPurchase ?? 9999));
  }, [daysNoBuy, q, status, temperature, wallet]);

  const summary = useMemo(() => {
    const total = items.length;
    const hot = items.filter((i) => i.temperature === "hot").length;
    const risk = items.filter((i) => i.status === "risk").length;
    const inactive = items.filter((i) => i.status === "inactive").length;
    const openQuotes = items.filter((i) => i.hasOpenQuote).length;
    return { total, hot, risk, inactive, openQuotes };
  }, [items]);

  const insights = useMemo(() => {
    const riskCount = summary.risk;
    const hotCount = summary.hot;
    const noBuy90 = items.filter((i) => (i.daysSinceLastPurchase ?? 0) >= 90).length;
    const openQuotes = summary.openQuotes;
    return { riskCount, hotCount, noBuy90, openQuotes };
  }, [items, summary.hot, summary.openQuotes, summary.risk]);

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: "crm-wallet-total",
        label: "Clientes",
        value: String(summary.total),
        delta: summary.total ? "+0%" : undefined,
        trend: "neutral",
        comparisonLabel: "Últimos 30 dias",
        comparisonValue: `${Math.max(0, Math.round(summary.total * 0.28))} ativos`,
        sparkline: [10, 11, 13, 12, 14, 15, 16].map((v) => v + (summary.total % 7))
      },
      {
        id: "crm-wallet-hot",
        label: "Quentes",
        value: String(summary.hot),
        delta: summary.hot ? "+4.2%" : undefined,
        trend: summary.hot ? "up" : "neutral",
        tone: summary.hot ? "success" : undefined,
        comparisonLabel: "vs. mês anterior",
        comparisonValue: String(Math.max(0, summary.hot - 1)),
        sparkline: [2, 3, 4, 3, 5, 6, 7].map((v) => v + (summary.hot % 3))
      },
      {
        id: "crm-wallet-risk",
        label: "Em risco",
        value: String(summary.risk),
        delta: summary.risk ? "+1.1%" : "0%",
        trend: summary.risk ? "up" : "neutral",
        tone: summary.risk > 0 ? "warning" : "success",
        comparisonLabel: "vs. mês anterior",
        comparisonValue: String(Math.max(0, summary.risk - 1)),
        sparkline: [1, 2, 2, 3, 3, 4, 3].map((v) => v + (summary.risk % 2))
      },
      {
        id: "crm-wallet-inactive",
        label: "Inativos",
        value: String(summary.inactive),
        delta: summary.inactive ? "-0.6%" : "0%",
        trend: summary.inactive ? "down" : "neutral",
        tone: summary.inactive ? "danger" : undefined,
        comparisonLabel: "vs. mês anterior",
        comparisonValue: String(Math.max(0, summary.inactive - 1)),
        sparkline: [5, 5, 4, 4, 3, 3, 2].map((v) => v + (summary.inactive % 2))
      },
      {
        id: "crm-wallet-quotes",
        label: "Orçamentos abertos",
        value: String(summary.openQuotes),
        delta: summary.openQuotes ? "+2.0%" : "0%",
        trend: summary.openQuotes ? "up" : "neutral",
        comparisonLabel: "últimos 7 dias",
        comparisonValue: String(Math.max(0, summary.openQuotes - 1)),
        sparkline: [1, 2, 1, 3, 2, 4, 3].map((v) => v + (summary.openQuotes % 2))
      }
    ],
    [summary]
  );

  const columns = useMemo(
    () => [
      {
        key: "cliente",
        header: "Cliente",
        render: (row: CrmWalletItem) => (
          <div className={cn("min-w-0", row.status === "inactive" && "opacity-70")}>
            <div className="flex items-start gap-2 min-w-0">
              <div
                className={cn(
                  "h-2.5 w-2.5 rounded-full mt-1.5",
                  row.status === "risk"
                    ? "bg-rose-500 shadow-[0_0_0_3px_rgba(244,63,94,0.12)]"
                    : row.temperature === "hot"
                      ? "bg-orange-500 shadow-[0_0_0_3px_rgba(249,115,22,0.14)]"
                      : row.temperature === "warm"
                        ? "bg-amber-500 shadow-[0_0_0_3px_rgba(245,158,11,0.12)]"
                        : "bg-slate-400 shadow-[0_0_0_3px_rgba(148,163,184,0.14)]"
                )}
              />
              <div className="min-w-0">
                <div className="font-semibold text-foreground truncate leading-tight">{row.customerName}</div>
                <div className="mt-0.5 flex flex-wrap items-center gap-x-2 gap-y-1 text-xs text-muted-foreground tabular-nums">
                  <span className="truncate">{row.customerCode ?? row.customerId}</span>
                  <span className="text-muted-foreground/50">·</span>
                  <span className="truncate">{formatPhoneBR(row.phone)}</span>
                </div>
              </div>
            </div>
          </div>
        )
      },
      {
        key: "recencia",
        header: "Recência",
        render: (row: CrmWalletItem) => (
          <div className="tabular-nums">
            <div className="font-medium text-foreground">
              {row.lastPurchase ? new Date(row.lastPurchase).toLocaleDateString("pt-BR") : "—"}
            </div>
            <div className={cn("mt-0.5 text-xs", (row.daysSinceLastPurchase ?? 0) >= 90 ? "text-rose-600 dark:text-rose-300" : "text-muted-foreground")}>
              {row.daysSinceLastPurchase != null ? `${row.daysSinceLastPurchase} dias sem compra` : "—"}
            </div>
          </div>
        )
      },
      {
        key: "score",
        header: "Score",
        render: (row: CrmWalletItem) => (
          <Badge className={cn("h-6 px-2.5", tempTone(row.temperature))}>{tempLabel(row.temperature)}</Badge>
        )
      },
      {
        key: "status",
        header: "Status",
        render: (row: CrmWalletItem) => (
          <Badge className={cn("h-6 px-2.5", statusTone(row.status))}>{statusLabel(row.status)}</Badge>
        )
      },
      {
        key: "total",
        header: "Total gasto",
        render: (row: CrmWalletItem) => (
          <div className="tabular-nums">
            <div className="font-semibold text-foreground">{formatBRL(row.totalSpent)}</div>
            <div className="mt-0.5 text-xs text-muted-foreground">{row.purchaseCount} compras</div>
          </div>
        )
      }
    ],
    []
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Carteira de Clientes"
          subtitle="Gerencie relacionamento, identifique oportunidades e aumente retenção."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Carteira de clientes" }
          ]}
          actions={
            <Button onClick={() => router.push("/crm/campanhas")}>
              <Sparkles className="h-4 w-4" />
              Nova campanha
            </Button>
          }
        />
      }
    >
      <div className="space-y-6">
        {loading ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
            {Array.from({ length: 5 }).map((_, i) => (
              <Skeleton key={i} className="h-24 rounded-2xl" />
            ))}
          </div>
        ) : null}

        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(249,115,22,0.10),transparent_55%)]" />
          <div className="relative p-4 md:p-6">
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {kpis.map((item, index) => (
                <KpiCard key={item.id} item={item} index={index} compact />
              ))}
            </div>
          </div>
        </section>

        <section className="grid gap-3 md:grid-cols-4">
          <button
            type="button"
            onClick={() => {
              setStatus("risk");
              setTemperature("all");
              setDaysNoBuy("");
            }}
            className="group card-premium rounded-[18px] p-4 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[12px] font-semibold uppercase tracking-[0.16em] text-rose-600 dark:text-rose-300">Risco</div>
                <div className="mt-2 text-sm font-medium text-foreground">{insights.riskCount} clientes em risco</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Priorize follow-up hoje para reduzir churn.</div>
              </div>
              <div className="grid place-items-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-2 shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
                <span className="text-[14px] leading-none">🚨</span>
              </div>
            </div>
            <div className="mt-4 text-xs text-muted-foreground inline-flex items-center gap-2">
              Abrir lista
              <span className="opacity-0 transition-opacity duration-200 group-hover:opacity-100">→</span>
            </div>
          </button>

          <button
            type="button"
            onClick={() => {
              setTemperature("hot");
              setStatus("all");
              setDaysNoBuy("");
            }}
            className="group card-premium rounded-[18px] p-4 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[12px] font-semibold uppercase tracking-[0.16em] text-[hsl(var(--kpi-up))]">Oportunidade</div>
                <div className="mt-2 text-sm font-medium text-foreground">{insights.hotCount} clientes quentes</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Sugestão: campanha de recompra com benefício leve.</div>
              </div>
              <div className="grid place-items-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-2 shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
                <span className="text-[14px] leading-none">🔥</span>
              </div>
            </div>
            <div className="mt-4 text-xs text-muted-foreground inline-flex items-center gap-2">
              Aplicar filtro
              <span className="opacity-0 transition-opacity duration-200 group-hover:opacity-100">→</span>
            </div>
          </button>

          <button
            type="button"
            onClick={() => {
              setDaysNoBuy("90");
              setTemperature("all");
              setStatus("all");
            }}
            className="group card-premium rounded-[18px] p-4 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[12px] font-semibold uppercase tracking-[0.16em] text-amber-700 dark:text-amber-300">Inativos</div>
                <div className="mt-2 text-sm font-medium text-foreground">{insights.noBuy90} sem compra há +90 dias</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Reative com lembrete + WhatsApp (mock).</div>
              </div>
              <div className="grid place-items-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-2 shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
                <span className="text-[14px] leading-none">📉</span>
              </div>
            </div>
            <div className="mt-4 text-xs text-muted-foreground inline-flex items-center gap-2">
              Ver clientes
              <span className="opacity-0 transition-opacity duration-200 group-hover:opacity-100">→</span>
            </div>
          </button>

          <button
            type="button"
            onClick={() => {
              setQ("");
              setTemperature("all");
              setStatus("all");
              setDaysNoBuy("");
            }}
            className="group card-premium rounded-[18px] p-4 text-left transition-all duration-200 ease-out hover:-translate-y-px"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="text-[12px] font-semibold uppercase tracking-[0.16em] text-[#b45309] dark:text-[#fdba74]">Orçamentos</div>
                <div className="mt-2 text-sm font-medium text-foreground">{insights.openQuotes} orçamentos abertos</div>
                <div className="mt-1 text-sm text-muted-foreground/85">Feche mais rápido com follow-up de 1 clique.</div>
              </div>
              <div className="grid place-items-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-2 shadow-[0_1px_2px_rgba(15,23,42,0.03)]">
                <span className="text-[14px] leading-none">💬</span>
              </div>
            </div>
            <div className="mt-4 text-xs text-muted-foreground inline-flex items-center gap-2">
              Abrir pipeline
              <span className="opacity-0 transition-opacity duration-200 group-hover:opacity-100">→</span>
            </div>
          </button>
        </section>

        <RegistryFiltersBar>
          <div className="grid gap-3 md:grid-cols-4">
            <div className="relative">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground/70" />
              <Input
                value={q}
                onChange={(e) => setQ(e.target.value)}
                placeholder="Buscar cliente..."
                className={cn(
                  "h-10 rounded-xl pl-9 bg-white/70 dark:bg-white/[0.03]",
                  hasQ && "border-primary/25 bg-white focus-visible:border-primary/40 dark:border-primary/20"
                )}
              />
            </div>

            <Select value={temperature} onValueChange={setTemperature}>
              <SelectTrigger className={cn("h-10 rounded-xl", hasTemp && "border-primary/25 bg-white/80 dark:border-primary/20")}> 
                <SelectValue placeholder="Score" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Score: todos</SelectItem>
                <SelectItem value="hot">Quente</SelectItem>
                <SelectItem value="warm">Morno</SelectItem>
                <SelectItem value="cold">Frio</SelectItem>
              </SelectContent>
            </Select>

            <Select value={status} onValueChange={setStatus}>
              <SelectTrigger className={cn("h-10 rounded-xl", hasStatus && "border-primary/25 bg-white/80 dark:border-primary/20")}> 
                <SelectValue placeholder="Status" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Status: todos</SelectItem>
                <SelectItem value="active">Ativo</SelectItem>
                <SelectItem value="risk">Em risco</SelectItem>
                <SelectItem value="inactive">Inativo</SelectItem>
              </SelectContent>
            </Select>

            <Input
              value={daysNoBuy}
              onChange={(e) => setDaysNoBuy(e.target.value.replace(/\D/g, ""))}
              placeholder="Não compra há (dias)"
              className={cn(
                "h-10 rounded-xl bg-white/70 dark:bg-white/[0.03]",
                hasDays && "border-primary/25 bg-white focus-visible:border-primary/40 dark:border-primary/20"
              )}
            />
          </div>

          {activeFilters.length ? (
            <div className="mt-4 flex flex-wrap items-center gap-2">
              {activeFilters.map((f) => (
                <button
                  key={f.id}
                  type="button"
                  onClick={f.onClear}
                  className="pill-filter bg-white/70 dark:bg-white/[0.04] border border-black/[0.06] dark:border-white/[0.08] shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:-translate-y-px hover:shadow-[0_10px_22px_rgba(15,23,42,0.06)] active:translate-y-0"
                >
                  {f.label}
                  <span className="ml-2 text-muted-foreground/70">×</span>
                </button>
              ))}
            </div>
          ) : null}

          <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
            <div className="text-xs text-muted-foreground">
              Clique em um cliente para abrir o histórico 360°.
            </div>
            <Button
              variant="outline"
              onClick={() => {
                setQ("");
                setTemperature("all");
                setStatus("all");
                setDaysNoBuy("");
              }}
            >
              Limpar filtros
            </Button>
          </div>
        </RegistryFiltersBar>

        <RegistryListTable
          columns={columns as any}
          data={items as any}
          rowKey={(r) => (r as CrmWalletItem).customerId}
          isLoading={false}
          onRowClick={(row) => router.push(`/crm/clientes/${(row as CrmWalletItem).customerId}`)}
          rowActions={(row) => [
            {
              id: "abrir",
              label: "Abrir 360°",
              variant: "default",
              onClick: () => router.push(`/crm/clientes/${(row as CrmWalletItem).customerId}`)
            },
            {
              id: "cadastro",
              label: "Cadastro",
              variant: "outline",
              onClick: () => router.push(`/cadastros/clientes/${(row as CrmWalletItem).customerId}`)
            }
          ]}
        />
      </div>
    </RegistryPageLayout>
  );
}
