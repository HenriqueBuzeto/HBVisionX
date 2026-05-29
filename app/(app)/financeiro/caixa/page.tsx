"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger
} from "@/components/ui/dialog";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { toast } from "sonner";
import { formatBRL, toCentsFromPtBr } from "@/lib/finance/money";
import type { CashMovement, CashSession, PaymentMethod } from "@/lib/finance/types";
import {
  ArrowDownRight,
  ArrowUpRight,
  Banknote,
  ClipboardCheck,
  Clock,
  Filter,
  Landmark,
  Minus,
  Plus,
  Receipt,
  RefreshCcw,
  ShieldCheck,
  UserRound,
  Wallet
} from "lucide-react";

type SessionsResponse = { items: CashSession[] };

type MovementsResponse = {
  items: CashMovement[];
  totals: {
    byMethodCents: Partial<Record<PaymentMethod, number>>;
    grossInCents: number;
    grossOutCents: number;
    netCents: number;
  };
};

const paymentMethods: Array<{ value: PaymentMethod; label: string }> = [
  { value: "dinheiro", label: "Dinheiro" },
  { value: "pix", label: "PIX" },
  { value: "debito", label: "Débito" },
  { value: "credito", label: "Crédito" },
  { value: "boleto", label: "Boleto" },
  { value: "transferencia", label: "Transferência" },
  { value: "outros", label: "Outros" }
];

const movementTypes = [
  { value: "manual_receipt", label: "Recebimento avulso" },
  { value: "sale_receipt", label: "Venda" },
  { value: "supply", label: "Suprimento" },
  { value: "withdrawal", label: "Sangria" },
  { value: "cash_expense", label: "Despesa no caixa" },
  { value: "refund", label: "Estorno/Devolução" },
  { value: "chargeback", label: "Chargeback" },
  { value: "adjustment", label: "Ajuste" }
] as const;

function minutesAgo(iso?: string) {
  if (!iso) return null;
  const t = new Date(iso).getTime();
  if (Number.isNaN(t)) return null;
  const diffMs = Date.now() - t;
  const mins = Math.max(0, Math.round(diffMs / 60000));
  return mins;
}

function fmtDate(iso?: string) {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "—";
  return d.toLocaleString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
}

function movementTypeLabel(type: CashMovement["type"]) {
  return (
    movementTypes.find((t) => t.value === type)?.label ??
    (type === "withdrawal" ? "Sangria" : type)
  );
}

function QuickMovementButton({
  disabled,
  sessionId,
  type,
  label,
  icon,
  variant,
  onCreated
}: {
  disabled: boolean;
  sessionId: string;
  type: "supply" | "withdrawal" | "manual_receipt" | "cash_expense";
  label: string;
  icon: React.ReactNode;
  variant?: "outline" | "default";
  onCreated: () => void;
}) {
  return (
    <MovementDialog
      disabled={disabled}
      sessionId={sessionId}
      initialType={type}
      onCreated={() => {
        onCreated();
        toast.success("Movimentação registrada");
      }}
      trigger={
        <Button
          disabled={disabled}
          variant={variant ?? "outline"}
          className="h-10 rounded-xl gap-2 hover:brightness-105 hover:-translate-y-[1px] active:scale-[0.97]"
        >
          {icon}
          {label}
        </Button>
      }
    />
  );
}

function movementTypeBadgeClass(type: CashMovement["type"]) {
  switch (type) {
    case "sale_receipt":
      return "border-emerald-500/20 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300";
    case "manual_receipt":
      return "border-sky-500/20 bg-sky-500/10 text-sky-700 dark:text-sky-300";
    case "supply":
      return "border-blue-500/20 bg-blue-500/10 text-blue-700 dark:text-blue-300";
    case "withdrawal":
      return "border-rose-500/20 bg-rose-500/10 text-rose-700 dark:text-rose-300";
    case "adjustment":
      return "border-amber-500/20 bg-amber-500/10 text-amber-700 dark:text-amber-300";
    case "cash_expense":
      return "border-orange-500/20 bg-orange-500/10 text-orange-700 dark:text-orange-300";
    default:
      return "border-black/[0.08] bg-muted/40 text-foreground";
  }
}

function sessionStatusMeta(session: CashSession | null) {
  if (!session) {
    return {
      label: "Sem seleção",
      className: "border-black/[0.08] bg-muted/40 text-muted-foreground",
      icon: <Minus className="h-3.5 w-3.5" />
    };
  }

  const hasDiff = Object.values(session.differenceByMethodCents ?? {}).some((v) => Number(v ?? 0) !== 0);
  if (session.status === "open") {
    return {
      label: "Aberto",
      className: "border-emerald-500/20 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300",
      icon: <ArrowUpRight className="h-3.5 w-3.5" />
    };
  }

  if (hasDiff) {
    return {
      label: "Divergência",
      className: "border-orange-500/25 bg-orange-500/10 text-orange-700 dark:text-orange-300",
      icon: <ShieldCheck className="h-3.5 w-3.5" />
    };
  }

  return {
    label: "Fechado",
    className: "border-black/[0.10] bg-muted/50 text-muted-foreground",
    icon: <ClipboardCheck className="h-3.5 w-3.5" />
  };
}

function PillBadge({
  children,
  className
}: {
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <span
      className={
        "inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[11px] font-medium tracking-wide " +
        (className ?? "")
      }
    >
      {children}
    </span>
  );
}

function MetricCard({
  label,
  value,
  subtitle,
  tone = "neutral",
  meta
}: {
  label: string;
  value: string;
  subtitle: string;
  tone?: "neutral" | "success" | "warning" | "danger";
  meta?: string;
}) {
  const toneRing =
    tone === "success"
      ? "ring-emerald-500/10"
      : tone === "warning"
        ? "ring-orange-500/12"
        : tone === "danger"
          ? "ring-rose-500/12"
          : "ring-black/[0.08] dark:ring-white/[0.10]";

  const glow =
    tone === "success"
      ? "shadow-[0_14px_40px_rgba(16,185,129,0.10)]"
      : tone === "warning"
        ? "shadow-[0_14px_40px_rgba(249,115,22,0.12)]"
        : tone === "danger"
          ? "shadow-[0_14px_40px_rgba(244,63,94,0.10)]"
          : "shadow-[0_14px_40px_rgba(0,0,0,0.06)]";

  return (
    <div
      className={
        "group relative overflow-hidden rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-background/70 " +
        "p-4 ring-1 " +
        toneRing +
        " " +
        glow +
        " transition-all duration-200 ease-out hover:-translate-y-[1px] hover:shadow-[0_18px_55px_rgba(0,0,0,0.10)]"
      }
    >
      <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-white/60 to-transparent dark:from-white/[0.06]" />
      <div className="relative">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
              {label}
            </div>
            <div className="mt-2 text-2xl font-semibold tabular-nums text-foreground">
              {value}
            </div>
          </div>
          {meta ? (
            <PillBadge className="border-black/[0.08] bg-muted/40 text-muted-foreground">
              <Clock className="h-3.5 w-3.5" />
              {meta}
            </PillBadge>
          ) : null}
        </div>
        <div className="mt-3 h-px w-full bg-gradient-to-r from-black/[0.08] via-black/[0.04] to-transparent dark:from-white/[0.10] dark:via-white/[0.05]" />
        <div className="mt-3 text-xs text-muted-foreground">
          {subtitle}
        </div>
      </div>
    </div>
  );
}

export default function CaixaPage() {
  const router = useRouter();

  const [loading, setLoading] = useState(true);
  const [sessions, setSessions] = useState<CashSession[]>([]);
  const [activeSessionId, setActiveSessionId] = useState<string>("");

  const [lastUpdatedAt, setLastUpdatedAt] = useState<string | null>(null);

  const [movLoading, setMovLoading] = useState(false);
  const [movements, setMovements] = useState<CashMovement[]>([]);
  const [totals, setTotals] = useState<MovementsResponse["totals"] | null>(null);

  const [activeTab, setActiveTab] = useState("operacao");

  const [filterType, setFilterType] = useState<string>("all");
  const [filterPaymentMethod, setFilterPaymentMethod] = useState<string>("all");
  const [filterStatus, setFilterStatus] = useState<string>("all");
  const [filterOperator, setFilterOperator] = useState<string>("all");
  const [filterPeriod, setFilterPeriod] = useState<string>("today");
  const [filterQuery, setFilterQuery] = useState<string>("");

  const activeSession = useMemo(() => sessions.find((s) => s.id === activeSessionId) ?? null, [sessions, activeSessionId]);

  const kpis = useMemo(() => {
    const openedNow = sessions.filter((s) => s.status === "open").length;
    const closedToday = sessions.filter((s) => (s.closedAt ?? "").slice(0, 10) === new Date().toISOString().slice(0, 10)).length;
    const net = totals?.netCents ?? 0;
    const updatedMins = lastUpdatedAt ? minutesAgo(lastUpdatedAt) : null;
    const meta = updatedMins === null ? "—" : updatedMins === 0 ? "Agora" : `Há ${updatedMins} min`;

    return {
      openedNow,
      closedToday,
      net,
      inCents: totals?.grossInCents ?? 0,
      outCents: totals?.grossOutCents ?? 0,
      meta
    };
  }, [sessions, totals, lastUpdatedAt]);

  const loadSessions = async () => {
    setLoading(true);
    try {
      const res = await fetch("/api/finance/cash/sessions");
      if (!res.ok) throw new Error(`Falha ao carregar: ${res.status}`);
      const data = (await res.json()) as SessionsResponse;
      setSessions(data.items ?? []);

      const openSession = (data.items ?? []).find((s) => s.status === "open") ?? null;
      if (openSession && !activeSessionId) setActiveSessionId(openSession.id);
      if (!openSession && data.items?.length && !activeSessionId) setActiveSessionId(data.items[0].id);
      setLastUpdatedAt(new Date().toISOString());
    } catch (e: any) {
      toast.error("Não foi possível carregar caixas", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setLoading(false);
    }
  };

  const loadMovements = async (sessionId: string) => {
    setMovLoading(true);
    try {
      const res = await fetch(`/api/finance/cash/sessions/${sessionId}/movements`);
      if (!res.ok) throw new Error(`Falha ao carregar: ${res.status}`);
      const data = (await res.json()) as MovementsResponse;
      setMovements(data.items ?? []);
      setTotals(data.totals ?? null);
      setLastUpdatedAt(new Date().toISOString());
    } catch (e: any) {
      toast.error("Não foi possível carregar movimentações", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setMovLoading(false);
    }
  };

  useEffect(() => {
    loadSessions();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (!activeSessionId) {
      setMovements([]);
      setTotals(null);
      return;
    }
    loadMovements(activeSessionId);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeSessionId]);

  const lastMovementAt = useMemo(() => movements?.[0]?.date ?? null, [movements]);
  const statusMeta = useMemo(() => sessionStatusMeta(activeSession), [activeSession]);

  const operatorOptions = useMemo(() => {
    const set = new Set<string>();
    for (const m of movements) {
      if (m.createdBy) set.add(m.createdBy);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b));
  }, [movements]);

  const filteredMovements = useMemo(() => {
    const q = filterQuery.trim().toLowerCase();
    const now = new Date();
    const startOfToday = new Date(now);
    startOfToday.setHours(0, 0, 0, 0);
    const startOfWeek = new Date(now);
    const day = startOfWeek.getDay();
    const diff = (day === 0 ? -6 : 1) - day;
    startOfWeek.setDate(startOfWeek.getDate() + diff);
    startOfWeek.setHours(0, 0, 0, 0);

    return movements.filter((m) => {
      if (filterType !== "all" && m.type !== filterType) return false;
      if (filterPaymentMethod !== "all" && m.paymentMethod !== filterPaymentMethod) return false;
      if (filterStatus !== "all" && m.status !== filterStatus) return false;
      if (filterOperator !== "all" && m.createdBy !== filterOperator) return false;

      if (filterPeriod !== "all") {
        const t = new Date(m.date).getTime();
        if (Number.isNaN(t)) return false;
        if (filterPeriod === "today" && t < startOfToday.getTime()) return false;
        if (filterPeriod === "week" && t < startOfWeek.getTime()) return false;
      }

      if (q) {
        const hay = `${movementTypeLabel(m.type)} ${m.paymentMethod} ${m.createdBy} ${m.origin} ${m.note ?? ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }

      return true;
    });
  }, [
    movements,
    filterType,
    filterPaymentMethod,
    filterStatus,
    filterOperator,
    filterPeriod,
    filterQuery
  ]);

  const panels = {
    operacao: (
      <div className="space-y-4">
        <div className="relative overflow-hidden rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-background/70 shadow-[0_18px_60px_rgba(0,0,0,0.08)]">
          <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-white/60 to-transparent dark:from-white/[0.06]" />
          <div className="relative p-5">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                    Operação do caixa
                  </div>
                  <PillBadge className={statusMeta.className}>
                    {statusMeta.icon}
                    {statusMeta.label}
                  </PillBadge>
                  {lastUpdatedAt ? (
                    <PillBadge className="border-black/[0.08] bg-muted/40 text-muted-foreground">
                      <RefreshCcw className={"h-3.5 w-3.5 " + (movLoading ? "animate-spin" : "")} />
                      Última atualização: {kpis.meta}
                    </PillBadge>
                  ) : null}
                </div>

                <div className="mt-2 text-lg font-semibold text-foreground">
                  {activeSession ? activeSession.cashLabel ?? activeSession.cashId : "Selecione um caixa para iniciar"}
                </div>

                <div className="mt-1 text-sm text-muted-foreground">
                  {activeSession ? (
                    <span className="inline-flex flex-wrap items-center gap-x-4 gap-y-2">
                      <span className="inline-flex items-center gap-1.5">
                        <UserRound className="h-4 w-4" />
                        Operador: <span className="font-medium text-foreground">{activeSession.operatorName}</span>
                      </span>
                      <span className="inline-flex items-center gap-1.5">
                        <Clock className="h-4 w-4" />
                        Abertura: <span className="font-medium text-foreground">{fmtDate(activeSession.openedAt)}</span>
                      </span>
                      <span className="inline-flex items-center gap-1.5">
                        <Landmark className="h-4 w-4" />
                        Turno: <span className="font-medium text-foreground">{activeSession.shift ?? "—"}</span>
                      </span>
                    </span>
                  ) : (
                    "Escolha uma sessão existente ou abra um novo caixa para começar a operar."
                  )}
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <OpenCashDialog
                  onCreated={(s) => {
                    setSessions((prev) => [s, ...prev]);
                    setActiveSessionId(s.id);
                    toast.success("Caixa aberto");
                  }}
                />

                <CloseCashDialog
                  disabled={!activeSession || activeSession.status !== "open"}
                  session={activeSession}
                  totals={totals}
                  onClosed={(next) => {
                    setSessions((prev) => prev.map((p) => (p.id === next.id ? next : p)));
                    toast.success("Caixa fechado");
                  }}
                />
              </div>
            </div>

            <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
              <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4">
                <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">Saldo inicial</div>
                <div className="mt-2 text-lg font-semibold tabular-nums text-foreground">
                  {formatBRL(Number(activeSession?.initialByMethodCents?.dinheiro ?? 0))}
                </div>
                <div className="mt-1 text-xs text-muted-foreground">Dinheiro (abertura)</div>
              </div>
              <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4">
                <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">Saldo atual</div>
                <div className="mt-2 text-lg font-semibold tabular-nums text-foreground">
                  {formatBRL(Number(totals?.netCents ?? 0))}
                </div>
                <div className="mt-1 text-xs text-muted-foreground">Saldo líquido do turno</div>
              </div>
              <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4">
                <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">Última movimentação</div>
                <div className="mt-2 text-sm font-semibold text-foreground">
                  {lastMovementAt ? fmtDate(lastMovementAt) : "—"}
                </div>
                <div className="mt-1 text-xs text-muted-foreground">Atualiza ao lançar/fechar</div>
              </div>
              <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4">
                <div className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">Por forma de pagamento</div>
                <div className="mt-2 text-sm text-muted-foreground">
                  {totals ? (
                    <div className="space-y-1">
                      {paymentMethods.slice(0, 3).map((p) => (
                        <div key={p.value} className="flex items-center justify-between gap-2">
                          <span className="truncate">{p.label}</span>
                          <span className="font-semibold tabular-nums text-foreground">
                            {formatBRL(Number(totals.byMethodCents?.[p.value] ?? 0))}
                          </span>
                        </div>
                      ))}
                    </div>
                  ) : (
                    "—"
                  )}
                </div>
              </div>
            </div>

            <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-2">
                <QuickMovementButton
                  disabled={!activeSession || activeSession.status !== "open"}
                  sessionId={activeSession?.id ?? ""}
                  variant="outline"
                  label="Suprimento"
                  icon={<ArrowUpRight className="h-4 w-4" />}
                  type="supply"
                  onCreated={() => activeSession?.id && loadMovements(activeSession.id)}
                />
                <QuickMovementButton
                  disabled={!activeSession || activeSession.status !== "open"}
                  sessionId={activeSession?.id ?? ""}
                  variant="outline"
                  label="Sangria"
                  icon={<ArrowDownRight className="h-4 w-4" />}
                  type="withdrawal"
                  onCreated={() => activeSession?.id && loadMovements(activeSession.id)}
                />
                <QuickMovementButton
                  disabled={!activeSession || activeSession.status !== "open"}
                  sessionId={activeSession?.id ?? ""}
                  variant="outline"
                  label="Avulso"
                  icon={<Receipt className="h-4 w-4" />}
                  type="manual_receipt"
                  onCreated={() => activeSession?.id && loadMovements(activeSession.id)}
                />
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <Select value={activeSessionId} onValueChange={setActiveSessionId}>
                  <SelectTrigger className="h-10 min-w-[280px] rounded-xl">
                    <SelectValue placeholder="Selecione um caixa" />
                  </SelectTrigger>
                  <SelectContent>
                    {sessions.map((s) => (
                      <SelectItem key={s.id} value={s.id}>
                        {s.cashLabel ?? s.cashId} · {s.operatorName} ({s.status === "open" ? "Aberto" : "Fechado"})
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>

                <Button
                  variant="outline"
                  className="h-10 rounded-xl gap-2"
                  onClick={() => activeSessionId && loadMovements(activeSessionId)}
                  disabled={!activeSessionId || movLoading}
                >
                  <RefreshCcw className={"h-4 w-4 " + (movLoading ? "animate-spin" : "")} />
                  {movLoading ? "Atualizando" : "Atualizar"}
                </Button>
              </div>
            </div>
          </div>
        </div>

        <RegistrySectionCard title="Movimentações" description="Extrato completo do turno, com auditoria e totais por forma de pagamento.">
          <div className="rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.03] p-4 shadow-[0_10px_40px_rgba(0,0,0,0.06)]">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-2">
                <PillBadge className="border-black/[0.08] bg-muted/40 text-muted-foreground">
                  <Filter className="h-3.5 w-3.5" />
                  Filtros
                </PillBadge>
                <div className="text-xs text-muted-foreground">
                  {totals
                    ? `Entradas ${formatBRL(totals.grossInCents)} · Saídas ${formatBRL(totals.grossOutCents)} · Líquido ${formatBRL(totals.netCents)}`
                    : "—"}
                </div>
              </div>
              <div className="text-xs text-muted-foreground inline-flex items-center gap-2">
                <ShieldCheck className="h-4 w-4" />
                Financeiro: valores em centavos, sem aproximação
              </div>
            </div>

            <div className="mt-3 grid gap-2 sm:grid-cols-2 lg:grid-cols-6">
              <Select value={filterPeriod} onValueChange={setFilterPeriod}>
                <SelectTrigger className="h-10 rounded-xl">
                  <SelectValue placeholder="Período" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="today">Hoje</SelectItem>
                  <SelectItem value="week">Esta semana</SelectItem>
                  <SelectItem value="all">Tudo</SelectItem>
                </SelectContent>
              </Select>

              <Select value={filterType} onValueChange={setFilterType}>
                <SelectTrigger className="h-10 rounded-xl">
                  <SelectValue placeholder="Tipo" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos os tipos</SelectItem>
                  {movementTypes.map((t) => (
                    <SelectItem key={t.value} value={t.value}>
                      {t.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <Select value={filterPaymentMethod} onValueChange={setFilterPaymentMethod}>
                <SelectTrigger className="h-10 rounded-xl">
                  <SelectValue placeholder="Forma" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas as formas</SelectItem>
                  {paymentMethods.map((p) => (
                    <SelectItem key={p.value} value={p.value}>
                      {p.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <Select value={filterOperator} onValueChange={setFilterOperator}>
                <SelectTrigger className="h-10 rounded-xl">
                  <SelectValue placeholder="Operador" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos os operadores</SelectItem>
                  {operatorOptions.map((o) => (
                    <SelectItem key={o} value={o}>
                      {o}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <Select value={filterStatus} onValueChange={setFilterStatus}>
                <SelectTrigger className="h-10 rounded-xl">
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos</SelectItem>
                  <SelectItem value="active">Ativo</SelectItem>
                  <SelectItem value="void">Estornado/Anulado</SelectItem>
                  <SelectItem value="inactive">Inativo</SelectItem>
                  <SelectItem value="blocked">Bloqueado</SelectItem>
                </SelectContent>
              </Select>

              <Input
                className="h-10 rounded-xl"
                value={filterQuery}
                onChange={(e) => setFilterQuery(e.target.value)}
                placeholder="Buscar (tipo, obs., origem...)"
              />
            </div>
          </div>

          <div className="mt-4 rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] shadow-[0_10px_40px_rgba(0,0,0,0.06)] overflow-hidden">
            <Table>
              <TableHeader>
                <TableRow className="bg-gradient-to-b from-muted/60 to-muted/30">
                  <TableHead>Data/Hora</TableHead>
                  <TableHead>Tipo</TableHead>
                  <TableHead>Forma</TableHead>
                  <TableHead>Usuário</TableHead>
                  <TableHead>Origem</TableHead>
                  <TableHead>Status</TableHead>
                  <TableHead className="text-right">Valor</TableHead>
                  <TableHead>Observação</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredMovements.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={8} className="py-10">
                      <div className="flex flex-col items-center justify-center gap-2 text-center">
                        <div className="flex h-12 w-12 items-center justify-center rounded-2xl border border-black/[0.06] dark:border-white/[0.08] bg-muted/40">
                          <Wallet className="h-6 w-6 text-muted-foreground" />
                        </div>
                        <div className="text-sm font-semibold text-foreground">
                          {activeSessionId ? "Sem movimentações para os filtros atuais" : "Selecione um caixa para iniciar operação"}
                        </div>
                        <div className="max-w-[520px] text-sm text-muted-foreground">
                          {activeSessionId
                            ? "Ajuste período/tipo/forma para visualizar itens."
                            : "Você pode abrir um novo caixa ou selecionar uma sessão existente acima."}
                        </div>
                      </div>
                    </TableCell>
                  </TableRow>
                ) : (
                  filteredMovements.map((m, idx) => (
                    <TableRow
                      key={m.id}
                      className={
                        "hover:bg-muted/40 " +
                        (idx % 2 === 1 ? "bg-black/[0.01] dark:bg-white/[0.02]" : "")
                      }
                    >
                      <TableCell className="text-xs text-muted-foreground">{fmtDate(m.date)}</TableCell>
                      <TableCell>
                        <PillBadge className={movementTypeBadgeClass(m.type)}>
                          {movementTypeLabel(m.type)}
                        </PillBadge>
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground">
                        {paymentMethods.find((p) => p.value === m.paymentMethod)?.label ?? m.paymentMethod}
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground">{m.createdBy ?? "—"}</TableCell>
                      <TableCell className="text-xs text-muted-foreground">{m.origin ?? "—"}</TableCell>
                      <TableCell>
                        <PillBadge
                          className={
                            m.status === "active"
                              ? "border-emerald-500/20 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300"
                              : m.status === "void"
                                ? "border-black/[0.10] bg-muted/50 text-muted-foreground"
                                : "border-black/[0.08] bg-muted/40 text-muted-foreground"
                          }
                        >
                          {m.status === "active" ? "Ativo" : m.status === "void" ? "Anulado" : m.status}
                        </PillBadge>
                      </TableCell>
                      <TableCell className="text-right font-semibold tabular-nums text-foreground">
                        {formatBRL(m.netCents)}
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground max-w-[340px] truncate">{m.note ?? "—"}</TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </div>
        </RegistrySectionCard>
      </div>
    ),
    auditoria: (
      <RegistrySectionCard title="Auditoria" description="Ações críticas registradas por sessão (abertura/fechamento).">
        <div className="space-y-3">
          {!activeSession ? (
            <div className="text-sm text-muted-foreground">Selecione uma sessão de caixa para visualizar auditoria.</div>
          ) : activeSession.audit.length === 0 ? (
            <div className="text-sm text-muted-foreground">Sem eventos de auditoria.</div>
          ) : (
            activeSession.audit
              .slice()
              .reverse()
              .map((a) => (
                <div key={a.id} className="rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4 shadow-[0_10px_40px_rgba(0,0,0,0.06)]">
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <div className="text-sm font-semibold text-foreground">{a.action}</div>
                      <div className="mt-1 text-xs text-muted-foreground">{a.note ?? "—"}</div>
                    </div>
                    <div className="text-right">
                      <div className="text-xs font-medium text-muted-foreground">{a.userName}</div>
                      <div className="mt-1 text-xs text-muted-foreground">{fmtDate(a.date)}</div>
                    </div>
                  </div>
                </div>
              ))
          )}
        </div>
      </RegistrySectionCard>
    )
  } as const;

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Caixa"
          subtitle="Abertura, fechamento e movimentações com rastreabilidade e regras de integridade."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Financeiro", href: "/financeiro" },
            { label: "Caixa" }
          ]}
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/financeiro")}
              onNew={undefined}
              onSave={undefined}
              onDelete={undefined}
            />
          }
        />
      }
    >
      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
        <MetricCard
          label="Caixas abertos"
          value={String(kpis.openedNow)}
          subtitle={kpis.openedNow > 0 ? "Operação em andamento" : "Nenhum caixa aberto"}
          tone={kpis.openedNow > 0 ? "success" : "neutral"}
          meta={"Hoje"}
        />
        <MetricCard
          label="Saldo no caixa"
          value={formatBRL(kpis.net)}
          subtitle={kpis.net >= 0 ? "Saldo líquido atual" : "Atenção: saldo negativo"}
          tone={kpis.net < 0 ? "danger" : "neutral"}
          meta={kpis.meta}
        />
        <MetricCard
          label="Entradas"
          value={formatBRL(kpis.inCents)}
          subtitle="Recebimentos no período"
          tone="success"
          meta={"Hoje"}
        />
        <MetricCard
          label="Saídas"
          value={formatBRL(kpis.outCents)}
          subtitle="Sangrias e despesas"
          tone="warning"
          meta={"Hoje"}
        />
        <MetricCard
          label="Fechados hoje"
          value={String(kpis.closedToday)}
          subtitle="Turnos encerrados"
          tone="neutral"
          meta={"Hoje"}
        />
      </section>

      <RegistryTabs
        items={[
          { id: "operacao", label: "Operação" },
          { id: "auditoria", label: "Auditoria" }
        ]}
        value={activeTab}
        onValueChange={setActiveTab}
        panels={panels as any}
      />

      {loading ? (
        <div className="text-sm text-muted-foreground">Carregando...</div>
      ) : null}
    </RegistryPageLayout>
  );
}

function OpenCashDialog({ onCreated }: { onCreated: (s: CashSession) => void }) {
  const [open, setOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  const [cashId, setCashId] = useState("CX-01");
  const [cashLabel, setCashLabel] = useState("Caixa principal");
  const [shift, setShift] = useState("Manhã");
  const [openingNote, setOpeningNote] = useState("");
  const [initialCash, setInitialCash] = useState("0,00");

  const submit = async () => {
    setSubmitting(true);
    try {
      const res = await fetch("/api/finance/cash/sessions", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          cashId,
          cashLabel,
          shift,
          openingNote,
          initialByMethodCents: { dinheiro: toCentsFromPtBr(initialCash) }
        })
      });

      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao abrir: ${res.status}`);
      onCreated(body as CashSession);
      setOpen(false);
    } catch (e: any) {
      toast.error("Não foi possível abrir o caixa", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button className="h-10 rounded-xl gap-2 bg-gradient-to-b from-orange-500 to-orange-600 text-white shadow-[0_14px_34px_rgba(249,115,22,0.20)] hover:brightness-105 hover:-translate-y-[1px] active:scale-[0.97]">
          <Wallet className="h-4 w-4" />
          Abrir caixa
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Abertura de caixa</DialogTitle>
          <DialogDescription>Registre o saldo inicial e o operador responsável pelo turno.</DialogDescription>
        </DialogHeader>

        <div className="grid gap-3 sm:grid-cols-2">
          <div>
            <div className="text-xs text-muted-foreground">Caixa</div>
            <Input className="mt-1 h-10 rounded-xl" value={cashLabel} onChange={(e) => setCashLabel(e.target.value)} />
          </div>
          <div>
            <div className="text-xs text-muted-foreground">Código</div>
            <Input className="mt-1 h-10 rounded-xl" value={cashId} onChange={(e) => setCashId(e.target.value)} />
          </div>
          <div>
            <div className="text-xs text-muted-foreground">Turno</div>
            <Input className="mt-1 h-10 rounded-xl" value={shift} onChange={(e) => setShift(e.target.value)} />
          </div>
          <div>
            <div className="text-xs text-muted-foreground">Saldo inicial (Dinheiro)</div>
            <Input className="mt-1 h-10 rounded-xl" value={initialCash} onChange={(e) => setInitialCash(e.target.value)} placeholder="0,00" />
          </div>
          <div className="sm:col-span-2">
            <div className="text-xs text-muted-foreground">Observação</div>
            <Input className="mt-1 h-10 rounded-xl" value={openingNote} onChange={(e) => setOpeningNote(e.target.value)} placeholder="Ex.: Troco conferido, alteração de turno..." />
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => setOpen(false)} className="rounded-xl">Cancelar</Button>
          <Button onClick={submit} disabled={submitting} className="rounded-xl gap-2">
            <ClipboardCheck className="h-4 w-4" />
            {submitting ? "Abrindo..." : "Confirmar abertura"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function MovementDialog({
  disabled,
  sessionId,
  onCreated,
  initialType,
  trigger
}: {
  disabled: boolean;
  sessionId: string;
  onCreated: () => void;
  initialType?: "supply" | "withdrawal" | "manual_receipt" | "cash_expense";
  trigger?: React.ReactNode;
}) {
  const [open, setOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [type, setType] = useState<"supply" | "withdrawal" | "manual_receipt" | "cash_expense">(
    initialType ?? "manual_receipt"
  );
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>("dinheiro");
  const [value, setValue] = useState("0,00");
  const [note, setNote] = useState("");

  useEffect(() => {
    if (!open) return;
    setType(initialType ?? "manual_receipt");
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open]);

  const submit = async () => {
    setSubmitting(true);
    try {
      const res = await fetch(`/api/finance/cash/sessions/${sessionId}/movements`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          origin: "manual",
          type,
          paymentMethod,
          grossCents: toCentsFromPtBr(value),
          note
        })
      });

      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao registrar: ${res.status}`);

      setOpen(false);
      setValue("0,00");
      setNote("");
      onCreated();
    } catch (e: any) {
      toast.error("Não foi possível registrar", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        {trigger ? (
          <>{trigger}</>
        ) : (
          <Button
            disabled={disabled}
            variant="outline"
            className="h-10 rounded-xl gap-2 hover:brightness-105 hover:-translate-y-[1px] active:scale-[0.97]"
          >
            <Plus className="h-4 w-4" />
            Lançar
          </Button>
        )}
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Movimentação</DialogTitle>
          <DialogDescription>Suprimento, sangria, recebimento ou despesa no caixa.</DialogDescription>
        </DialogHeader>

        <div className="grid gap-3 sm:grid-cols-2">
          <div>
            <div className="text-xs text-muted-foreground">Tipo</div>
            <Select value={type} onValueChange={(v) => setType(v as any)}>
              <SelectTrigger className="mt-1 h-10 rounded-xl">
                <SelectValue placeholder="Selecione" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="manual_receipt">Recebimento avulso</SelectItem>
                <SelectItem value="supply">Suprimento</SelectItem>
                <SelectItem value="withdrawal">Sangria</SelectItem>
                <SelectItem value="cash_expense">Despesa no caixa</SelectItem>
              </SelectContent>
            </Select>
          </div>
          <div>
            <div className="text-xs text-muted-foreground">Forma de pagamento</div>
            <Select value={paymentMethod} onValueChange={(v) => setPaymentMethod(v as any)}>
              <SelectTrigger className="mt-1 h-10 rounded-xl">
                <SelectValue placeholder="Selecione" />
              </SelectTrigger>
              <SelectContent>
                {paymentMethods.map((p) => (
                  <SelectItem key={p.value} value={p.value}>
                    {p.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <div>
            <div className="text-xs text-muted-foreground">Valor</div>
            <Input className="mt-1 h-10 rounded-xl" value={value} onChange={(e) => setValue(e.target.value)} placeholder="0,00" />
          </div>
          <div className="sm:col-span-2">
            <div className="text-xs text-muted-foreground">Motivo / observação</div>
            <Input className="mt-1 h-10 rounded-xl" value={note} onChange={(e) => setNote(e.target.value)} placeholder="Ex.: Troco, retirada para banco, pagamento de despesa..." />
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => setOpen(false)} className="rounded-xl">Cancelar</Button>
          <Button onClick={submit} disabled={submitting} className="rounded-xl gap-2">
            <Receipt className="h-4 w-4" />
            {submitting ? "Salvando..." : "Registrar"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function CloseCashDialog({
  disabled,
  session,
  totals,
  onClosed
}: {
  disabled: boolean;
  session: CashSession | null;
  totals: MovementsResponse["totals"] | null;
  onClosed: (s: CashSession) => void;
}) {
  const [open, setOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);

  const [countedCash, setCountedCash] = useState("0,00");
  const [justification, setJustification] = useState("");

  useEffect(() => {
    if (!open) return;
    const expected = Number(totals?.byMethodCents?.dinheiro ?? 0);
    setCountedCash(String((expected / 100).toFixed(2)).replace(".", ","));
  }, [open, totals]);

  const submit = async () => {
    if (!session) return;
    setSubmitting(true);
    try {
      const res = await fetch(`/api/finance/cash/sessions/${session.id}/close`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          countedByMethodCents: { dinheiro: toCentsFromPtBr(countedCash) },
          justification,
          differenceApprovalThresholdCents: 0
        })
      });

      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao fechar: ${res.status}`);

      onClosed(body.session as CashSession);
      setOpen(false);
      setJustification("");
    } catch (e: any) {
      toast.error("Não foi possível fechar o caixa", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  const expected = Number(totals?.byMethodCents?.dinheiro ?? 0);
  const counted = (() => {
    try {
      return toCentsFromPtBr(countedCash);
    } catch {
      return 0;
    }
  })();
  const diff = counted - expected;

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button
          disabled={disabled}
          variant="outline"
          className="h-10 rounded-xl gap-2 hover:brightness-105 hover:-translate-y-[1px] active:scale-[0.97]"
        >
          <Banknote className="h-4 w-4" />
          Fechar
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Fechamento de caixa</DialogTitle>
          <DialogDescription>Conferência final e registro de diferença (se houver).</DialogDescription>
        </DialogHeader>

        <div className="grid gap-3 sm:grid-cols-2">
          <div className="rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4 shadow-[0_10px_40px_rgba(0,0,0,0.06)]">
            <div className="text-xs text-muted-foreground">Esperado (Dinheiro)</div>
            <div className="mt-2 text-lg font-semibold tabular-nums">{formatBRL(expected)}</div>
          </div>
          <div className="rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/60 dark:bg-white/[0.04] p-4 shadow-[0_10px_40px_rgba(0,0,0,0.06)]">
            <div className="text-xs text-muted-foreground">Diferença</div>
            <div className={"mt-2 text-lg font-semibold tabular-nums " + (diff === 0 ? "text-foreground" : diff > 0 ? "text-emerald-600 dark:text-emerald-300" : "text-rose-600 dark:text-rose-300")}
            >
              {formatBRL(diff)}
            </div>
          </div>

          <div className="sm:col-span-2">
            <div className="text-xs text-muted-foreground">Conferido (Dinheiro)</div>
            <Input className="mt-1 h-10 rounded-xl" value={countedCash} onChange={(e) => setCountedCash(e.target.value)} placeholder="0,00" />
          </div>
          <div className="sm:col-span-2">
            <div className="text-xs text-muted-foreground">Justificativa (obrigatória se houver diferença)</div>
            <Input className="mt-1 h-10 rounded-xl" value={justification} onChange={(e) => setJustification(e.target.value)} placeholder="Ex.: Troco, falha de registro, conferência..." />
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => setOpen(false)} className="rounded-xl">Cancelar</Button>
          <Button onClick={submit} disabled={submitting} className="rounded-xl gap-2">
            <ClipboardCheck className="h-4 w-4" />
            {submitting ? "Fechando..." : "Confirmar fechamento"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
