"use client";

import { useEffect, useMemo, useState } from "react";
import { Cake, ChevronRight } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { ChartCard } from "@/features/dashboard/components/ChartCard";

type BirthdayPerson = {
  id: string;
  code?: string;
  name?: string;
  birthDate?: string;
  branchName?: string;
};

type ClientesListResponse = {
  items: Array<{
    id: string;
    branchName?: string;
    data?: {
      code?: string;
      name?: string;
      birthDate?: string;
    };
  }>;
  total: number;
  page: number;
  pageSize: number;
};

function parseBirthDate(value?: string): { month: number; day: number } | null {
  if (!value) return null;
  const m = value.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (!m) return null;
  const month = Number(m[2]);
  const day = Number(m[3]);
  if (!month || !day) return null;
  return { month, day };
}

function nextOccurrenceInDays(md: { month: number; day: number }, from = new Date()): number | null {
  const start = new Date(from);
  start.setHours(0, 0, 0, 0);

  const candidate = new Date(start);
  candidate.setMonth(md.month - 1, md.day);

  if (Number.isNaN(candidate.getTime())) return null;

  if (candidate < start) {
    candidate.setFullYear(candidate.getFullYear() + 1);
  }

  const diffMs = candidate.getTime() - start.getTime();
  return Math.round(diffMs / 86400000);
}

function fmtDayMonth(md: { month: number; day: number }) {
  const d = new Date();
  d.setMonth(md.month - 1, md.day);
  return d.toLocaleDateString("pt-BR", { day: "2-digit", month: "short" });
}

export function BirthdaysWeekCard() {
  const [loading, setLoading] = useState(true);
  const [people, setPeople] = useState<BirthdayPerson[]>([]);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const url = new URL("/api/cadastros/clientes", window.location.origin);
        url.searchParams.set("page", "1");
        url.searchParams.set("pageSize", "500");
        url.searchParams.set("status", "active");

        const res = await fetch(url.toString());
        if (!res.ok) throw new Error("Falha ao carregar clientes");
        const data = (await res.json()) as ClientesListResponse;

        const mapped: BirthdayPerson[] = (data.items ?? []).map((r) => ({
          id: r.id,
          branchName: r.branchName,
          code: r.data?.code,
          name: r.data?.name,
          birthDate: r.data?.birthDate
        }));

        if (!cancelled) setPeople(mapped);
      } catch {
        if (!cancelled) setPeople([]);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, []);

  const computed = useMemo(() => {
    const upcoming = people
      .map((p) => {
        const md = parseBirthDate(p.birthDate);
        if (!md) return null;
        const days = nextOccurrenceInDays(md);
        if (days == null) return null;
        return { ...p, md, days };
      })
      .filter(Boolean) as Array<BirthdayPerson & { md: { month: number; day: number }; days: number }>;

    const week = upcoming
      .filter((x) => x.days >= 0 && x.days <= 7)
      .sort((a, b) => a.days - b.days);

    return {
      countWeek: week.length,
      list: week.slice(0, 6)
    };
  }, [people]);

  return (
    <ChartCard
      title="Aniversariantes da semana"
      subtitle="Clientes com aniversário nos próximos 7 dias"
      action={
        <Badge className="h-7 gap-1.5 rounded-full bg-orange-500/10 text-orange-700 dark:text-orange-300">
          <Cake className="h-4 w-4" />
          {loading ? "—" : computed.countWeek}
        </Badge>
      }
      index={0}
    >
      <div className="w-full">
        {loading ? (
          <div className="space-y-3">
            {Array.from({ length: 4 }).map((_, i) => (
              <div key={i} className="flex items-center justify-between gap-3">
                <div className="min-w-0 flex-1">
                  <Skeleton className="h-3.5 w-40 rounded-full" />
                  <Skeleton className="mt-2 h-3 w-28 rounded-full" />
                </div>
                <Skeleton className="h-7 w-20 rounded-full" />
              </div>
            ))}
          </div>
        ) : computed.list.length === 0 ? (
          <div className="rounded-2xl border border-dashed border-border/60 bg-card/40 p-5 text-sm text-muted-foreground">
            Nenhum aniversariante nos próximos 7 dias.
          </div>
        ) : (
          <div className="space-y-3">
            {computed.list.map((p) => (
              <div key={p.id} className="flex items-center justify-between gap-3">
                <div className="min-w-0">
                  <div className="truncate text-sm font-semibold text-foreground">{p.name ?? "—"}</div>
                  <div className="mt-0.5 text-xs text-muted-foreground truncate">
                    {p.code ? `${p.code} · ` : ""}{p.branchName ?? "—"}
                  </div>
                </div>
                <Badge className="h-7 rounded-full bg-muted text-muted-foreground">
                  {fmtDayMonth((p as any).md)}
                </Badge>
              </div>
            ))}

            <div className="pt-2">
              <Button variant="outline" className="h-9 w-full rounded-xl justify-between" asChild>
                <a href="/crm/aniversariantes">
                  Ver lista completa
                  <ChevronRight className="h-4 w-4" />
                </a>
              </Button>
            </div>
          </div>
        )}
      </div>
    </ChartCard>
  );
}
