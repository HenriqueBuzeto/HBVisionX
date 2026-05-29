"use client";

import { useEffect, useMemo, useState } from "react";
import { useTheme } from "@/components/providers/ThemeProvider";
import { Download, Filter, RefreshCcw } from "lucide-react";
import { toast } from "sonner";
import { startOfDay } from "date-fns";
import {
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { ChartCard } from "@/features/dashboard/components/ChartCard";
import { PendingOrdersTable } from "@/features/dashboard/components/PendingOrdersTable";
import type { PendingOrderPriority, PendingOrderStage } from "@/features/dashboard/pending-orders-types";

const CHART_COLORS_LIGHT = ["#ea580c", "#c2410c", "#f97316", "#fb923c", "#fdba74"];
const CHART_COLORS_DARK = ["#f97316", "#fb923c", "#fdba74", "#fed7aa", "#ffedd5"];

type Filters = {
  branch: "all" | "Matriz" | "Centro" | "Sul";
  responsible: "all" | "Ana" | "Carlos" | "Julia";
  stage: "all" | PendingOrderStage;
  priority: "all" | PendingOrderPriority;
  due: "all" | "late" | "today";
};

const defaultFilters: Filters = {
  branch: "all",
  responsible: "all",
  stage: "all",
  priority: "all",
  due: "all"
};

export default function PedidosPendentesPage() {
  const { theme } = useTheme();
  const [loading, setLoading] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [filters, setFilters] = useState<Filters>(defaultFilters);
  const [payload, setPayload] = useState<{ orders: any[] } & Record<string, any>>({
    orders: [],
    kpis: { total: 0, late: 0, dueToday: 0, readyPickup: 0 },
    byStage: []
  });

  const isDark = theme === "dark";
  const chartColors = isDark ? CHART_COLORS_DARK : CHART_COLORS_LIGHT;

  useEffect(() => {
    setMounted(true);
  }, []);

  useEffect(() => {
    if (!mounted) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const res = await fetch(new URL("/api/dashboard/pending-orders", window.location.origin).toString());
        if (!res.ok) throw new Error("Falha ao carregar pedidos pendentes");
        const data = (await res.json()) as any;
        if (!cancelled) setPayload(data);
      } catch {
        if (!cancelled)
          setPayload({
            orders: [],
            kpis: { total: 0, late: 0, dueToday: 0, readyPickup: 0 },
            byStage: []
          });
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, [mounted]);

  const filteredOrders = useMemo(() => {
    const today = startOfDay(new Date());

    return payload.orders.filter((o) => {
      if (filters.branch !== "all" && o.branch !== filters.branch) return false;
      if (filters.responsible !== "all" && o.responsible !== filters.responsible) return false;
      if (filters.stage !== "all" && o.stage !== filters.stage) return false;
      if (filters.priority !== "all" && o.priority !== filters.priority) return false;
      if (filters.due === "late" && startOfDay(new Date(o.expectedAt)) >= today) return false;
      if (filters.due === "today") {
        const d = startOfDay(new Date(o.expectedAt));
        if (d.getTime() !== today.getTime()) return false;
      }
      return true;
    });
  }, [payload.orders, filters]);

  const kpis = useMemo(() => {
    const today = startOfDay(new Date());
    const late = filteredOrders.filter((o) => startOfDay(new Date(o.expectedAt)) < today).length;
    const dueToday = filteredOrders.filter((o) => startOfDay(new Date(o.expectedAt)).getTime() === today.getTime()).length;
    const readyPickup = filteredOrders.filter((o) => o.stage === "pronto_retirada").length;

    return {
      total: filteredOrders.length,
      late,
      dueToday,
      readyPickup
    };
  }, [filteredOrders]);

  const byStage = useMemo(() => {
    const map = new Map<PendingOrderStage, number>();
    for (const o of filteredOrders) map.set(o.stage, (map.get(o.stage) ?? 0) + 1);

    const order: Array<{ stage: PendingOrderStage; label: string }> = [
      { stage: "confirmacao", label: "Confirmação" },
      { stage: "laboratorio", label: "Laboratório" },
      { stage: "producao", label: "Produção" },
      { stage: "transporte", label: "Transporte" },
      { stage: "pronto_retirada", label: "Pronto p/ retirada" }
    ];

    return order.map((x) => ({ label: x.label, value: map.get(x.stage) ?? 0 }));
  }, [filteredOrders]);

  function applyRefresh() {
    if (!mounted) return;
    setLoading(true);
    fetch(new URL("/api/dashboard/pending-orders", window.location.origin).toString())
      .then((r) => {
        if (!r.ok) throw new Error("Falha ao atualizar");
        return r.json();
      })
      .then((data) => {
        setPayload(data as any);
        toast.success("Pedidos pendentes atualizados");
      })
      .catch(() => toast.error("Falha ao atualizar"))
      .finally(() => setLoading(false));
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado conforme os filtros selecionados."
    });
  }

  function setFilter<K extends keyof Filters>(key: K, value: Filters[K]) {
    setFilters((prev) => ({ ...prev, [key]: value }));
  }

  return (
    <div className="space-y-10">
      <section className="relative rounded-2xl card-premium px-6 py-6 overflow-hidden">
        <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />

        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-foreground">Pedidos pendentes</h1>
            <p className="mt-0.5 text-[13px] text-muted-foreground/90">
              Acompanhe pedidos em aberto por etapa, prioridade e prazo (SLA).
            </p>
          </div>

          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={applyExport}
              className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
            >
              <Download className="h-4 w-4" />
              Exportar
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={applyRefresh}
              className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
            >
              <RefreshCcw className="h-4 w-4" />
              Atualizar
            </Button>
          </div>
        </div>

        <div className="mt-6 flex flex-wrap items-center gap-2">
          <Select value={filters.branch} onValueChange={(v) => setFilter("branch", v as Filters["branch"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Filial" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas filiais</SelectItem>
              <SelectItem value="Matriz">Matriz</SelectItem>
              <SelectItem value="Centro">Centro</SelectItem>
              <SelectItem value="Sul">Sul</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.responsible} onValueChange={(v) => setFilter("responsible", v as Filters["responsible"])}>
            <SelectTrigger className="h-9 w-[170px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Responsável" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="Ana">Ana</SelectItem>
              <SelectItem value="Carlos">Carlos</SelectItem>
              <SelectItem value="Julia">Julia</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.stage} onValueChange={(v) => setFilter("stage", v as Filters["stage"])}>
            <SelectTrigger className="h-9 w-[190px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Etapa" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas etapas</SelectItem>
              <SelectItem value="confirmacao">Confirmação</SelectItem>
              <SelectItem value="laboratorio">Laboratório</SelectItem>
              <SelectItem value="producao">Produção</SelectItem>
              <SelectItem value="transporte">Transporte</SelectItem>
              <SelectItem value="pronto_retirada">Pronto p/ retirada</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.priority} onValueChange={(v) => setFilter("priority", v as Filters["priority"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Prioridade" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas</SelectItem>
              <SelectItem value="high">Alta</SelectItem>
              <SelectItem value="medium">Média</SelectItem>
              <SelectItem value="low">Baixa</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.due} onValueChange={(v) => setFilter("due", v as Filters["due"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Prazo" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="late">Atrasados</SelectItem>
              <SelectItem value="today">Vencem hoje</SelectItem>
            </SelectContent>
          </Select>

          <div className="ml-auto hidden md:flex items-center gap-2 text-[12px] text-muted-foreground">
            <Filter className="h-4 w-4" />
            <span>Use filtros para atacar gargalos por etapa e SLA.</span>
          </div>
        </div>
      </section>

      {loading || !mounted ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-24 rounded-2xl" />
          ))}
        </div>
      ) : (
        <>
          <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            <Kpi title="Total pendentes" value={kpis.total} />
            <Kpi title="Atrasados" value={kpis.late} tone="danger" />
            <Kpi title="Vencem hoje" value={kpis.dueToday} tone="warning" />
            <Kpi title="Prontos p/ retirada" value={kpis.readyPickup} tone="success" />
          </section>

          <section className="grid gap-5 lg:grid-cols-3">
            <ChartCard title="Pendências por etapa" subtitle="Distribuição do fluxo" index={0}>
              <div className="h-56">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={byStage}>
                    <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
                    <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <Tooltip
                      formatter={(v) => (typeof v === "number" ? v.toLocaleString("pt-BR") : v)}
                      contentStyle={{
                        borderRadius: "12px",
                        border: isDark ? "1px solid rgb(255 255 255 / 0.08)" : "1px solid rgb(0 0 0 / 0.06)",
                        boxShadow: isDark ? "0 12px 30px -10px rgba(0,0,0,0.5)" : "0 10px 30px -10px rgba(0,0,0,0.1)",
                        padding: "12px 16px",
                        fontSize: "13px",
                        backgroundColor: isDark ? "hsl(216, 20%, 12%)" : "white",
                        color: isDark ? "hsl(216, 33%, 97%)" : "inherit"
                      }}
                    />
                    <Bar dataKey="value" radius={[8, 8, 0, 0]} fill={chartColors[0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </ChartCard>

            <div className="lg:col-span-2">
              <PendingOrdersTable rows={filteredOrders} />
            </div>
          </section>
        </>
      )}
    </div>
  );
}

function Kpi({
  title,
  value,
  tone = "default"
}: {
  title: string;
  value: number;
  tone?: "default" | "success" | "warning" | "danger";
}) {
  const toneClass =
    tone === "danger"
      ? "text-destructive"
      : tone === "warning"
        ? "text-[hsl(var(--warning))]"
        : tone === "success"
          ? "text-[hsl(var(--success))]"
          : "text-foreground";

  return (
    <div className="card-premium rounded-[18px]">
      <div className="p-[18px]">
        <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">{title}</p>
        <div className={"mt-4 text-[2.05rem] font-bold tracking-tight tabular-nums leading-none " + toneClass}>{value}</div>
      </div>
    </div>
  );
}
