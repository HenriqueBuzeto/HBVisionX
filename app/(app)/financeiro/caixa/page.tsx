"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

// Core UI & Layout Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialActionCards } from "@/components/financial/FinancialActionCards";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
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

// Icons & Utils
import {
  Wallet,
  ArrowUpRight,
  ArrowDownRight,
  ClipboardCheck,
  RefreshCcw,
  UserRound,
  Clock,
  Landmark,
  Plus,
  Minus,
  HelpCircle,
  Receipt,
  FileText
} from "lucide-react";

import { cn } from "@/lib/utils";
import { usePermissions } from "@/hooks/usePermissions";
import { formatBRL, toCentsFromPtBr } from "@/lib/finance/money";
import type { CashMovement, CashSession, PaymentMethod } from "@/lib/finance/types";
import { FinancialKpi, FinancialInsight, FinancialActionCard, FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip } from "recharts";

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

export default function CaixaPage() {
  const { can } = usePermissions();
  const canViewBalance = can("cash.balance.view") || can("cash.reports.view");
  const router = useRouter();

  const [loading, setLoading] = useState(true);
  const [sessions, setSessions] = useState<CashSession[]>([]);
  const [activeSessionId, setActiveSessionId] = useState<string>("");

  const [lastUpdatedAt, setLastUpdatedAt] = useState<string | null>(null);

  const [movLoading, setMovLoading] = useState(false);
  const [movements, setMovements] = useState<CashMovement[]>([]);
  const [totals, setTotals] = useState<MovementsResponse["totals"] | null>(null);

  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [selectedMovement, setSelectedMovement] = useState<CashMovement | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  // Dialog triggers
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [dialogType, setDialogType] = useState<"open" | "close" | "supply" | "withdrawal" | null>(null);

  const activeSession = useMemo(() => sessions.find((s) => s.id === activeSessionId) ?? null, [sessions, activeSessionId]);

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

  // KPIs Mapping
  const kpis: FinancialKpi[] = useMemo(() => {
    if (!canViewBalance) {
      return [
        {
          id: "status_turno",
          title: "Status do Turno",
          value: activeSession?.status === "open" ? 1 : 0,
          format: "number",
          iconName: "piggy",
          changeLabel: activeSession?.status === "open" ? "Caixa Aberto" : "Caixa Fechado"
        },
        {
          id: "operador_ativo",
          title: "Movimentos Registrados",
          value: movements.length,
          format: "number",
          iconName: "up",
          changeLabel: "Frente de Caixa"
        }
      ];
    }

    const balance = totals?.netCents ? totals.netCents / 100 : 0;
    const inputs = totals?.grossInCents ? totals.grossInCents / 100 : 0;
    const outputs = totals?.grossOutCents ? totals.grossOutCents / 100 : 0;
    const difference = activeSession?.differenceByMethodCents?.dinheiro 
      ? activeSession.differenceByMethodCents.dinheiro / 100 
      : 0;

    return [
      {
        id: "saldo_atual",
        title: "Saldo em Caixa",
        value: balance,
        format: "currency",
        iconName: "piggy",
        changePercent: inputs > 0 ? Number(((inputs - outputs) / inputs * 100).toFixed(1)) : 0,
        changeLabel: "Margem de Entrada",
        sparklineData: [0, inputs * 0.3, inputs * 0.5, inputs * 0.7, balance]
      },
      {
        id: "entradas_hoje",
        title: "Entradas",
        value: inputs,
        format: "currency",
        iconName: "up",
        sparklineData: [0, inputs * 0.2, inputs * 0.6, inputs]
      },
      {
        id: "saidas_hoje",
        title: "Saídas",
        value: outputs,
        format: "currency",
        iconName: "down",
        sparklineData: [0, outputs * 0.4, outputs * 0.8, outputs]
      },
      {
        id: "diferenca_caixa",
        title: "Divergência",
        value: difference,
        format: "currency",
        iconName: "warning",
        changeLabel: difference !== 0 ? "Requer Ajuste" : "Sem Diferenças"
      }
    ];
  }, [totals, activeSession]);

  // Insights Mapping
  const insights: FinancialInsight[] = useMemo(() => {
    const list: FinancialInsight[] = [];
    if (activeSession && activeSession.status === "open") {
      list.push({
        id: "session_open",
        type: "info",
        message: `Sessão de caixa aberta por ${activeSession.operatorName} desde ${fmtDate(activeSession.openedAt)}.`,
        actionLabel: "Fechar Caixa",
        onAction: () => {
          setDialogType("close");
          setIsDialogOpen(true);
        }
      });
    }
    const difference = activeSession?.differenceByMethodCents?.dinheiro ?? 0;
    if (difference !== 0) {
      list.push({
        id: "session_diff",
        type: "warning",
        message: `Este caixa possui uma divergência de fechamento de ${formatBRL(difference)}. Avalie o histórico contábil.`
      });
    }
    return list;
  }, [activeSession]);

  // Action Cards Mapping
  const actions: FinancialActionCard[] = useMemo(() => {
    const list: FinancialActionCard[] = [];
    
    if (!activeSession || activeSession.status !== "open") {
      list.push({
        id: "abrir_caixa",
        label: "Abrir Caixa",
        description: "Iniciar novo turno",
        iconName: "plus",
        onClick: () => {
          setDialogType("open");
          setIsDialogOpen(true);
        },
        variant: "cyan"
      });
    } else {
      list.push({
        id: "fechar_caixa",
        label: "Fechar Caixa",
        description: "Concluir turno",
        iconName: "lock",
        onClick: () => {
          setDialogType("close");
          setIsDialogOpen(true);
        },
        variant: "secondary"
      });
      list.push({
        id: "suprimento",
        label: "Suprimento",
        description: "Inserir troco",
        iconName: "plus",
        onClick: () => {
          setDialogType("supply");
          setIsDialogOpen(true);
        },
        variant: "outline"
      });
      list.push({
        id: "sangria",
        label: "Sangria",
        description: "Retirar dinheiro",
        iconName: "minus",
        onClick: () => {
          setDialogType("withdrawal");
          setIsDialogOpen(true);
        },
        variant: "outline"
      });
    }
    return list;
  }, [activeSession]);

  // Filtered movements for data table
  const filteredMovements = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return movements.filter((m) => {
      if (filterState.paymentMethod && filterState.paymentMethod !== "all" && m.paymentMethod !== filterState.paymentMethod) return false;
      if (q) {
        const hay = `${movementTypeLabel(m.type)} ${m.paymentMethod} ${m.createdBy} ${m.note ?? ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
  }, [movements, filterState]);

  // Columns definition for table
  const columns: ColumnDef<CashMovement>[] = [
    {
      id: "tipo",
      header: "Tipo",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.type === "supply" || row.type === "sale_receipt" || row.type === "manual_receipt"
            ? "bg-emerald-500/10 text-emerald-500"
            : "bg-rose-500/10 text-rose-500"
        )}>
          {movementTypeLabel(row.type)}
        </span>
      )
    },
    {
      id: "forma_pagto",
      header: "Forma de Pagamento",
      cell: (row) => <span className="capitalize">{row.paymentMethod}</span>,
      enableSorting: true,
      sortingKey: "paymentMethod"
    },
    {
      id: "valor",
      header: "Valor",
      cell: (row) => <span className="font-bold">{formatBRL(row.grossCents)}</span>,
      enableSorting: true,
      sortingKey: "grossCents"
    },
    {
      id: "operador",
      header: "Operador",
      cell: (row) => <span>{row.createdBy}</span>,
      enableSorting: true,
      sortingKey: "createdBy"
    },
    {
      id: "data",
      header: "Data",
      cell: (row) => <span>{fmtDate(row.date)}</span>,
      enableSorting: true,
      sortingKey: "date"
    }
  ];

  const handleRowClick = (row: CashMovement) => {
    setSelectedMovement(row);
    setIsDrawerOpen(true);
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Controle de Caixa"
        description="Acompanhamento operacional em tempo real de suprimentos, sangrias e faturamento físico."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Caixa" }
        ]}
        pageKey="caixa"
        actions={
          <div className="flex items-center gap-2">
            <Select value={activeSessionId} onValueChange={setActiveSessionId}>
              <SelectTrigger className="h-9 rounded-full w-48 text-xs font-semibold">
                <SelectValue placeholder="Selecione o caixa" />
              </SelectTrigger>
              <SelectContent className="rounded-xl border border-border bg-popover text-xs">
                {sessions.map((s) => (
                  <SelectItem key={s.id} value={s.id} className="rounded-lg cursor-pointer">
                    {s.cashLabel || s.cashId} ({s.status === "open" ? "Aberto" : "Fechado"})
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>

            <Button
              variant="outline"
              size="sm"
              onClick={() => activeSessionId && loadMovements(activeSessionId)}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
            >
              <RefreshCcw className={cn("h-4 w-4", movLoading && "animate-spin")} />
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      <FinancialInsightPanel insights={insights} />

      <FinancialActionCards actions={actions} />

      {/* Entradas x Saídas Chart */}
      <FinancialChartCard title="Evolução de Fluxo do Turno" description="Demonstrativo gráfico de receitas e retiradas executadas no caixa ativo.">
        <ResponsiveContainer width="100%" height={250}>
          <AreaChart data={movements.slice().reverse()} margin={{ top: 10, right: 10, left: 10, bottom: 0 }}>
            <defs>
              <linearGradient id="colorVal" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#10b981" stopOpacity={0.2} />
                <stop offset="95%" stopColor="#10b981" stopOpacity={0} />
              </linearGradient>
            </defs>
            <CartesianGrid strokeDasharray="3 3" vertical={false} strokeOpacity={0.15} />
            <XAxis dataKey="date" tickFormatter={(v) => new Date(v).toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" })} strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <YAxis tickFormatter={(v) => `R$ ${v / 100}`} strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <RechartsTooltip formatter={(v: any) => [formatBRL(v), "Valor"]} labelFormatter={(l) => fmtDate(l)} />
            <Area type="monotone" dataKey="grossCents" stroke="#10b981" strokeWidth={2} fillOpacity={1} fill="url(#colorVal)" />
          </AreaChart>
        </ResponsiveContainer>
      </FinancialChartCard>

      <FinancialFilters
        onChange={setFilterState}
        options={{
          paymentMethods: paymentMethods.map(p => ({ id: p.value, name: p.label }))
        }}
      />

      <FinancialDataTable
        columns={columns}
        data={filteredMovements}
        onRowClick={handleRowClick}
      />

      {/* Detail Drawer */}
      {selectedMovement && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Detalhamento de Lançamento #${selectedMovement.id.slice(0, 8)}`}
          description="Detecção e auditoria de ações contábeis por terminal."
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Tipo</span>
                      <span className="font-bold">{movementTypeLabel(selectedMovement.type)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Forma de Pagto</span>
                      <span className="font-bold capitalize">{selectedMovement.paymentMethod}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Valor Líquido</span>
                      <span className="font-bold text-foreground text-sm">{formatBRL(selectedMovement.grossCents)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Registrado por</span>
                      <span className="font-bold">{selectedMovement.createdBy}</span>
                    </div>
                  </div>
                  <div>
                    <span className="text-muted-foreground block mb-1">Notas</span>
                    <p className="p-3 bg-muted/10 dark:bg-white/[0.01] rounded-xl border border-border/40 leading-relaxed italic">
                      {selectedMovement.note || "— Nenhuma nota associada —"}
                    </p>
                  </div>
                </div>
              )
            },
            {
              value: "auditoria",
              label: "Auditoria",
              content: (
                <div className="space-y-3 text-xs leading-relaxed">
                  <div className="p-4 bg-muted/10 dark:bg-white/[0.01] rounded-xl border border-border/40 space-y-2">
                    <div>
                      <span className="text-muted-foreground block">ID Único de Lançamento</span>
                      <span className="font-mono text-[10px] break-all">{selectedMovement.id}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block">Origem do Evento</span>
                      <span className="capitalize">{selectedMovement.origin}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block">Status de Conciliação</span>
                      <span className="capitalize">{selectedMovement.status}</span>
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* Actions Dialog Wrapper */}
      {isDialogOpen && (
        <Dialog open={isDialogOpen} onOpenChange={setIsDialogOpen}>
          <DialogContent className="sm:max-w-lg rounded-2xl">
            {dialogType === "open" && (
              <OpenCashForm
                onCreated={(s) => {
                  setSessions((prev) => [s, ...prev]);
                  setActiveSessionId(s.id);
                  setIsDialogOpen(false);
                  toast.success("Caixa aberto");
                }}
                onClose={() => setIsDialogOpen(false)}
              />
            )}
            {dialogType === "close" && activeSession && (
              <CloseCashForm
                session={activeSession}
                totals={canViewBalance ? totals : null}
                canViewBalance={canViewBalance}
                onClosed={(next) => {
                  setSessions((prev) => prev.map((p) => (p.id === next.id ? next : p)));
                  setIsDialogOpen(false);
                  toast.success("Caixa fechado");
                }}
                onClose={() => setIsDialogOpen(false)}
              />
            )}
            {(dialogType === "supply" || dialogType === "withdrawal") && activeSession && (
              <MovementForm
                sessionId={activeSession.id}
                type={dialogType}
                onCreated={() => {
                  loadMovements(activeSession.id);
                  setIsDialogOpen(false);
                  toast.success("Movimentação registrada");
                }}
                onClose={() => setIsDialogOpen(false)}
              />
            )}
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}

// Dialog Child Forms
function OpenCashForm({ onCreated, onClose }: { onCreated: (s: CashSession) => void; onClose: () => void }) {
  const [submitting, setSubmitting] = useState(false);
  const [cashLabel, setCashLabel] = useState("Caixa Principal");
  const [cashId, setCashId] = useState("CX-MATRIZ");
  const [shift, setShift] = useState("Manhã");
  const [initialCash, setInitialCash] = useState("0,00");
  const [openingNote, setOpeningNote] = useState("");

  const submit = async () => {
    setSubmitting(true);
    try {
      const res = await fetch("/api/finance/cash/sessions", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          cashLabel,
          cashId,
          shift,
          initialByMethodCents: { dinheiro: toCentsFromPtBr(initialCash) },
          openingNote
        })
      });

      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao abrir: ${res.status}`);
      onCreated(body as CashSession);
    } catch (e: any) {
      toast.error("Não foi possível abrir o caixa", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-base font-bold">Abertura de caixa</DialogTitle>
        <DialogDescription className="text-xs">Registre o saldo inicial e o operador responsável pelo turno.</DialogDescription>
      </DialogHeader>

      <div className="grid gap-3 sm:grid-cols-2 text-xs">
        <div>
          <label className="text-muted-foreground block mb-1">Caixa</label>
          <Input className="h-9 rounded-xl text-xs" value={cashLabel} onChange={(e) => setCashLabel(e.target.value)} />
        </div>
        <div>
          <label className="text-muted-foreground block mb-1">Código</label>
          <Input className="h-9 rounded-xl text-xs" value={cashId} onChange={(e) => setCashId(e.target.value)} />
        </div>
        <div>
          <label className="text-muted-foreground block mb-1">Turno</label>
          <Input className="h-9 rounded-xl text-xs" value={shift} onChange={(e) => setShift(e.target.value)} />
        </div>
        <div>
          <label className="text-muted-foreground block mb-1">Saldo inicial (Dinheiro)</label>
          <Input className="h-9 rounded-xl text-xs" value={initialCash} onChange={(e) => setInitialCash(e.target.value)} placeholder="0,00" />
        </div>
        <div className="sm:col-span-2">
          <label className="text-muted-foreground block mb-1">Observação</label>
          <Input className="h-9 rounded-xl text-xs" value={openingNote} onChange={(e) => setOpeningNote(e.target.value)} placeholder="Ex.: Troco conferido..." />
        </div>
      </div>

      <DialogFooter className="mt-4 gap-2">
        <Button variant="outline" onClick={onClose} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
        <Button onClick={submit} disabled={submitting} className="rounded-full text-xs font-semibold h-9 px-4 gap-1.5">
          <ClipboardCheck className="h-4 w-4" />
          {submitting ? "Abrindo..." : "Confirmar abertura"}
        </Button>
      </DialogFooter>
    </>
  );
}

function CloseCashForm({
  session,
  totals,
  canViewBalance,
  onClosed,
  onClose
}: {
  session: CashSession;
  totals: MovementsResponse["totals"] | null;
  canViewBalance?: boolean;
  onClosed: (s: CashSession) => void;
  onClose: () => void;
}) {
  const [submitting, setSubmitting] = useState(false);
  // Fechamento estritamente cego: inicia vazio sem pré-preenchimento
  const [countedCash, setCountedCash] = useState("");
  const [justification, setJustification] = useState("");

  const submit = async () => {
    if (!countedCash.trim()) {
      toast.error("Informe o valor contado em dinheiro");
      return;
    }
    setSubmitting(true);
    try {
      const res = await fetch(`/api/finance/cash/sessions/${session.id}/close`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          countedAmount: toCentsFromPtBr(countedCash) / 100,
          countedByMethodCents: { dinheiro: toCentsFromPtBr(countedCash) },
          justification,
          differenceApprovalThresholdCents: 0
        })
      });

      const body = await res.json().catch(() => ({}));
      if (!res.ok) throw new Error(body?.message ?? `Falha ao fechar: ${res.status}`);

      onClosed((body.session || session) as CashSession);
    } catch (e: any) {
      toast.error("Não foi possível fechar o caixa", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  const expected = Number(totals?.byMethodCents?.dinheiro ?? 0);
  const counted = (() => {
    try {
      return toCentsFromPtBr(countedCash || "0,00");
    } catch {
      return 0;
    }
  })();
  const diff = counted - expected;

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-base font-bold">Fechamento Cego de Caixa</DialogTitle>
        <DialogDescription className="text-xs">
          {canViewBalance 
            ? "Conferência gerencial de fechamento de turno." 
            : "Informe o valor físico apurado em dinheiro na gaveta sem pré-visualização de saldo."}
        </DialogDescription>
      </DialogHeader>

      <div className="grid gap-3 sm:grid-cols-2 text-xs">
        {canViewBalance && (
          <>
            <div className="rounded-xl border border-border/40 bg-muted/20 dark:bg-white/[0.01] p-3">
              <div className="text-muted-foreground text-[10px] uppercase font-bold tracking-wider">Esperado (Dinheiro)</div>
              <div className="mt-1 text-base font-bold tabular-nums">{formatBRL(expected)}</div>
            </div>
            <div className="rounded-xl border border-border/40 bg-muted/20 dark:bg-white/[0.01] p-3">
              <div className="text-muted-foreground text-[10px] uppercase font-bold tracking-wider">Diferença</div>
              <div className={cn("mt-1 text-base font-bold tabular-nums", diff === 0 ? "text-foreground" : diff > 0 ? "text-emerald-500" : "text-rose-500")}>
                {formatBRL(diff)}
              </div>
            </div>
          </>
        )}

        <div className="sm:col-span-2">
          <label className="text-muted-foreground block mb-1 font-semibold">
            Valor Físico Contado em Dinheiro (R$) *
          </label>
          <Input
            data-testid="counted-cash-input"
            className="h-10 rounded-xl text-sm font-semibold"
            value={countedCash}
            onChange={(e) => setCountedCash(e.target.value)}
            placeholder="0,00"
            autoFocus
          />
        </div>
        <div className="sm:col-span-2">
          <label className="text-muted-foreground block mb-1">Observações / Justificativa</label>
          <Input
            data-testid="close-justification-input"
            className="h-9 rounded-xl text-xs"
            value={justification}
            onChange={(e) => setJustification(e.target.value)}
            placeholder="Ex.: Fechamento de turno matutino sem ocorrências..."
          />
        </div>
      </div>

      <DialogFooter className="mt-4 gap-2">
        <Button variant="outline" onClick={onClose} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
        <Button onClick={submit} disabled={submitting} className="rounded-full text-xs font-semibold h-9 px-4 gap-1.5">
          <ClipboardCheck className="h-4 w-4" />
          {submitting ? "Fechando..." : "Confirmar fechamento"}
        </Button>
      </DialogFooter>
    </>
  );
}

function MovementForm({
  sessionId,
  type,
  onCreated,
  onClose
}: {
  sessionId: string;
  type: "supply" | "withdrawal";
  onCreated: () => void;
  onClose: () => void;
}) {
  const [submitting, setSubmitting] = useState(false);
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>("dinheiro");
  const [value, setValue] = useState("0,00");
  const [note, setNote] = useState("");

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

      onCreated();
    } catch (e: any) {
      toast.error("Não foi possível registrar", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle className="text-base font-bold capitalize">{type === "supply" ? "Suprimento de Caixa" : "Sangria de Caixa"}</DialogTitle>
        <DialogDescription className="text-xs">Registre a entrada ou saída manual de saldo no caixa atual.</DialogDescription>
      </DialogHeader>

      <div className="grid gap-3 sm:grid-cols-2 text-xs">
        <div>
          <label className="text-muted-foreground block mb-1">Forma de pagamento</label>
          <Select value={paymentMethod} onValueChange={(v) => setPaymentMethod(v as any)}>
            <SelectTrigger className="mt-1 h-9 rounded-xl text-xs">
              <SelectValue placeholder="Selecione" />
            </SelectTrigger>
            <SelectContent className="rounded-xl border border-border bg-popover text-xs">
              {paymentMethods.map((p) => (
                <SelectItem key={p.value} value={p.value} className="rounded-lg cursor-pointer">
                  {p.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <div>
          <label className="text-muted-foreground block mb-1">Valor</label>
          <Input className="mt-1 h-9 rounded-xl text-xs" value={value} onChange={(e) => setValue(e.target.value)} placeholder="0,00" />
        </div>
        <div className="sm:col-span-2">
          <label className="text-muted-foreground block mb-1">Motivo / observação</label>
          <Input className="mt-1 h-9 rounded-xl text-xs" value={note} onChange={(e) => setNote(e.target.value)} placeholder="Ex.: Troco, retirada para depósito..." />
        </div>
      </div>

      <DialogFooter className="mt-4 gap-2">
        <Button variant="outline" onClick={onClose} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
        <Button onClick={submit} disabled={submitting} className="rounded-full text-xs font-semibold h-9 px-4 gap-1.5">
          <Receipt className="h-4 w-4" />
          {submitting ? "Registrando..." : "Registrar"}
        </Button>
      </DialogFooter>
    </>
  );
}
