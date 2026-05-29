"use client";

import { useEffect, useMemo, useState } from "react";
import { useTheme } from "@/components/providers/ThemeProvider";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { Skeleton } from "@/components/ui/skeleton";
import { DashboardTopbar } from "@/features/dashboard/components/DashboardTopbar";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import { AlertListCard } from "@/features/dashboard/components/AlertListCard";
import { GoalProgressCard } from "@/features/dashboard/components/GoalProgressCard";
import { RecentSalesTable } from "@/features/dashboard/components/RecentSalesTable";
import { BirthdaysWeekCard } from "@/features/dashboard/components/BirthdaysWeekCard";
import type { DashboardPayload, DashboardRole } from "@/features/dashboard/types";
import dynamic from "next/dynamic";
import {
  dashboardFiltersDefaults,
  dashboardFiltersSchema,
  type DashboardFiltersValues
} from "@/features/dashboard/filters-schema";

const DashboardChartsSection = dynamic(
  () => import("@/features/dashboard/components/DashboardChartsSection").then((m) => m.DashboardChartsSection),
  {
    ssr: false,
    loading: () => (
      <section className="grid gap-5 lg:grid-cols-3">
        {Array.from({ length: 3 }).map((_, i) => (
          <div key={i} className="card-premium rounded-[20px] overflow-hidden">
            <div className="px-6 pt-6 pb-4">
              <Skeleton className="h-4 w-44 rounded-full" />
              <Skeleton className="mt-2 h-3 w-64 rounded-full" />
            </div>
            <div className="px-6 pb-6">
              <Skeleton className="h-56 w-full rounded-2xl" />
            </div>
          </div>
        ))}
      </section>
    )
  }
);

const CHART_COLORS_LIGHT = ["#ea580c", "#c2410c", "#f97316", "#fb923c", "#fdba74"];
const CHART_COLORS_DARK = ["#f97316", "#fb923c", "#fdba74", "#fed7aa", "#ffedd5"];

export default function DashboardPage() {
  const { theme } = useTheme();
  const [role, setRole] = useState<DashboardRole>("gerente");
  const [loading, setLoading] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [data, setData] = useState<DashboardPayload | null>(null);
  const isDark = theme === "dark";
  const chartColors = isDark ? CHART_COLORS_DARK : CHART_COLORS_LIGHT;

  useEffect(() => {
    setMounted(true);
  }, []);

  const form = useForm<DashboardFiltersValues>({
    resolver: zodResolver(dashboardFiltersSchema),
    defaultValues: dashboardFiltersDefaults
  });
  const filters = form.watch();

  useEffect(() => {
    if (!mounted) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const url = new URL("/api/dashboard/summary", window.location.origin);
        const res = await fetch(url.toString());
        if (!res.ok) throw new Error("Falha ao carregar dashboard");
        const payload = (await res.json()) as DashboardPayload;
        if (!cancelled) setData(payload);
      } catch {
        if (!cancelled) setData(null);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, [mounted, role]);

  function applyRefresh() {
    if (!mounted) return;
    setLoading(true);
    const url = new URL("/api/dashboard/summary", window.location.origin);
    fetch(url.toString())
      .then((r) => {
        if (!r.ok) throw new Error("Falha ao atualizar");
        return r.json();
      })
      .then((payload) => {
        setData(payload as DashboardPayload);
        toast.success("Dashboard atualizado com sucesso");
      })
      .catch(() => toast.error("Falha ao atualizar"))
      .finally(() => setLoading(false));
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado conforme os filtros selecionados."
    });
  }

  function onFilterChange(key: keyof DashboardFiltersValues, value: string | null) {
    if (!value) return;
    form.setValue(key, value as any, { shouldValidate: true });
  }

  return (
    <div className="space-y-10">
      <DashboardTopbar
        role={role}
        onRoleChange={setRole}
        filters={filters}
        onFilterChange={onFilterChange}
        onRefresh={applyRefresh}
        onExport={applyExport}
      />

      {loading || !mounted || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-24 rounded-2xl" />
          ))}
        </div>
      ) : (
        <>
          {/* Gráficos */}
          <DashboardChartsSection
            data={data}
            chartColors={chartColors}
            isDark={isDark}
            sideCard={<BirthdaysWeekCard />}
          />

          {/* KPIs estratégicos */}
          <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {data.strategicKpis?.slice(0, 4).map((item, i) => (
              <KpiCard key={item.id} item={item} compact index={i} />
            ))}
          </section>

          {/* Meta + Alertas */}
          <section className="grid gap-5 lg:grid-cols-2">
            <GoalProgressCard
              label={data.goalProgress?.label ?? ''}
              current={data.goalProgress?.current ?? 0}
              target={data.goalProgress?.target ?? 0}
              unit={data.goalProgress?.unit ?? ''}
            />
            <AlertListCard title="Alertas e pendências" items={data.alerts ?? []} />
          </section>

          {/* Vendas recentes */}
          <section>
            <RecentSalesTable rows={data.recentSales ?? []} />
          </section>

          {/* KPIs operacionais */}
          <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {data.operationalKpis?.map((item, i) => (
              <KpiCard key={item.id} item={item} compact index={i} />
            ))}
          </section>
        </>
      )}
    </div>
  );
}

