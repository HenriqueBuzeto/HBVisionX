"use client";

import { useEffect, useMemo, useState } from "react";
import { startOfDay } from "date-fns";
import { Download, Filter, RefreshCcw } from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { AlertsCenterList } from "@/features/dashboard/components/AlertsCenterList";
import { getAlertsPayload } from "@/features/dashboard/alerts-mock";
import type { AlertArea, AlertLevel, AlertStatus } from "@/features/dashboard/alerts-types";

type Filters = {
  level: "all" | AlertLevel;
  area: "all" | AlertArea;
  status: "all" | AlertStatus;
  branch: "all" | "Matriz" | "Centro" | "Sul";
  assignee: "all" | "Ana" | "Carlos" | "Julia" | "Marcos";
  due: "all" | "overdue" | "today" | "next7";
};

const defaultFilters: Filters = {
  level: "all",
  area: "all",
  status: "all",
  branch: "all",
  assignee: "all",
  due: "all"
};

export default function AlertasPage() {
  const [loading, setLoading] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [filters, setFilters] = useState<Filters>(defaultFilters);

  const today = useMemo(() => startOfDay(new Date()), []);

  useEffect(() => {
    setMounted(true);
  }, []);

  const payload = useMemo(() => getAlertsPayload(), []);

  const filtered = useMemo(() => {
    const next7 = startOfDay(new Date(Date.now() + 7 * 24 * 60 * 60 * 1000));

    return payload.alerts.filter((a) => {
      if (filters.level !== "all" && a.level !== filters.level) return false;
      if (filters.area !== "all" && a.area !== filters.area) return false;
      if (filters.status !== "all" && a.status !== filters.status) return false;
      if (filters.branch !== "all" && (a.branch ?? "") !== filters.branch) return false;
      if (filters.assignee !== "all" && (a.assignee ?? "") !== filters.assignee) return false;

      if (filters.due !== "all") {
        if (!a.dueAt) return false;
        const d = startOfDay(new Date(a.dueAt));
        if (filters.due === "overdue" && d >= today) return false;
        if (filters.due === "today" && d.getTime() !== today.getTime()) return false;
        if (filters.due === "next7" && !(d > today && d <= next7)) return false;
      }

      return true;
    });
  }, [payload.alerts, filters, today]);

  const kpis = useMemo(() => {
    const open = filtered.filter((a) => a.status === "open").length;
    const critical = filtered.filter((a) => a.level === "danger" && a.status === "open").length;
    const dueToday = filtered.filter((a) => a.dueAt && startOfDay(new Date(a.dueAt)).getTime() === today.getTime()).length;
    const overdue = filtered.filter((a) => a.dueAt && startOfDay(new Date(a.dueAt)) < today && a.status === "open").length;

    return { open, critical, dueToday, overdue };
  }, [filtered, today]);

  function setFilter<K extends keyof Filters>(key: K, value: Filters[K]) {
    setFilters((prev) => ({ ...prev, [key]: value }));
  }

  function applyRefresh() {
    setLoading(true);
    setTimeout(() => {
      setLoading(false);
      toast.success("Alertas atualizados");
    }, 480);
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado conforme os filtros selecionados."
    });
  }

  return (
    <div className="space-y-10">
      <section className="relative rounded-2xl card-premium px-6 py-6 overflow-hidden">
        <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />

        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-foreground">Alertas</h1>
            <p className="mt-0.5 text-[13px] text-muted-foreground/90">
              Central de alertas por área, severidade e prazo — para priorizar o que importa.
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
          <Select value={filters.level} onValueChange={(v) => setFilter("level", v as Filters["level"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Nível" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos níveis</SelectItem>
              <SelectItem value="danger">Crítico</SelectItem>
              <SelectItem value="warning">Atenção</SelectItem>
              <SelectItem value="info">Info</SelectItem>
              <SelectItem value="success">OK</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.area} onValueChange={(v) => setFilter("area", v as Filters["area"])}>
            <SelectTrigger className="h-9 w-[180px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Área" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas áreas</SelectItem>
              <SelectItem value="financeiro">Financeiro</SelectItem>
              <SelectItem value="os_laboratorio">OS & Laboratório</SelectItem>
              <SelectItem value="estoque">Estoque</SelectItem>
              <SelectItem value="comercial">Comercial</SelectItem>
              <SelectItem value="cadastros">Cadastros</SelectItem>
              <SelectItem value="sistema">Sistema</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.status} onValueChange={(v) => setFilter("status", v as Filters["status"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Status" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="open">Abertos</SelectItem>
              <SelectItem value="snoozed">Adiados</SelectItem>
              <SelectItem value="resolved">Resolvidos</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.branch} onValueChange={(v) => setFilter("branch", v as Filters["branch"])}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Filial" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas</SelectItem>
              <SelectItem value="Matriz">Matriz</SelectItem>
              <SelectItem value="Centro">Centro</SelectItem>
              <SelectItem value="Sul">Sul</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.assignee} onValueChange={(v) => setFilter("assignee", v as Filters["assignee"])}>
            <SelectTrigger className="h-9 w-[170px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Responsável" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="Ana">Ana</SelectItem>
              <SelectItem value="Carlos">Carlos</SelectItem>
              <SelectItem value="Julia">Julia</SelectItem>
              <SelectItem value="Marcos">Marcos</SelectItem>
            </SelectContent>
          </Select>

          <Select value={filters.due} onValueChange={(v) => setFilter("due", v as Filters["due"])}>
            <SelectTrigger className="h-9 w-[160px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Prazo" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="overdue">Atrasados</SelectItem>
              <SelectItem value="today">Vence hoje</SelectItem>
              <SelectItem value="next7">Próx. 7 dias</SelectItem>
            </SelectContent>
          </Select>

          <div className="ml-auto hidden md:flex items-center gap-2 text-[12px] text-muted-foreground">
            <Filter className="h-4 w-4" />
            <span>Centralize pendências e trate alertas críticos primeiro.</span>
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
            <Kpi title="Abertos" value={kpis.open} />
            <Kpi title="Críticos" value={kpis.critical} tone="danger" />
            <Kpi title="Vencem hoje" value={kpis.dueToday} tone="warning" />
            <Kpi title="Atrasados" value={kpis.overdue} tone="danger" />
          </section>

          <section className="grid gap-5 lg:grid-cols-3">
            <div className="lg:col-span-2">
              <AlertsCenterList
                title="Central de alertas"
                subtitle="Ordenado por severidade, com metadados e ações rápidas."
                rows={filtered}
              />
            </div>

            <div className="grid gap-5">
              <AlertsCenterList
                title="Críticos"
                subtitle="Atenção imediata"
                rows={filtered.filter((a) => a.level === "danger" && a.status === "open").slice(0, 6)}
              />
              <AlertsCenterList
                title="Vencem hoje"
                subtitle="Para não estourar prazo"
                rows={filtered.filter((a) => a.dueAt && startOfDay(new Date(a.dueAt)).getTime() === today.getTime()).slice(0, 6)}
              />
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
