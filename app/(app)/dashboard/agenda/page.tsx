"use client";

import { useEffect, useMemo, useState } from "react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import { CalendarDays, Filter, RefreshCcw, Download } from "lucide-react";
import { toast } from "sonner";
import { Calendar } from "@/components/ui/calendar";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { cn } from "@/lib/utils";
import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import { FALLBACK_EMPLOYEES, getAgendaPayload } from "@/features/dashboard/agenda-mock";
import type { AgendaAppointment, AgendaEmployee } from "@/features/dashboard/agenda-types";
import { AgendaDayBoard } from "@/features/dashboard/components/AgendaDayBoard";

function safeNameFromRegistry(record: RegistryRecord<any>) {
  const data = record?.data ?? {};
  return (
    data.nome ||
    data.name ||
    data.nomeCompleto ||
    data.fullName ||
    record?.id ||
    "Funcionário"
  );
}

export default function AgendaDoDiaPage() {
  const [date, setDate] = useState<Date>(new Date());
  const [employeeId, setEmployeeId] = useState<string>("all");
  const [employees, setEmployees] = useState<AgendaEmployee[]>(FALLBACK_EMPLOYEES);
  const [loadingEmployees, setLoadingEmployees] = useState(false);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let alive = true;
    const adapter = createRegistryAdapter("funcionarios");

    setLoadingEmployees(true);
    adapter
      .list({ page: 1, pageSize: 100, status: "active" })
      .then((res) => {
        if (!alive) return;
        const list: AgendaEmployee[] = (res.items ?? []).map((r) => ({
          id: r.id,
          name: safeNameFromRegistry(r)
        }));
        if (list.length > 0) setEmployees(list);
      })
      .catch(() => {
        // fallback já setado
      })
      .finally(() => {
        if (!alive) return;
        setLoadingEmployees(false);
      });

    return () => {
      alive = false;
    };
  }, []);

  const payload = useMemo(() => getAgendaPayload(date, employees), [date, employees]);

  const filteredAppointments = useMemo(() => {
    const base = payload.appointments as AgendaAppointment[];
    if (employeeId === "all") return base;
    return base.filter((a) => a.employeeId === employeeId);
  }, [payload.appointments, employeeId]);

  const kpis = useMemo(() => {
    const total = filteredAppointments.length;
    const inService = filteredAppointments.filter((a) => a.status === "in_service").length;
    const checkedIn = filteredAppointments.filter((a) => a.status === "checked_in").length;
    const done = filteredAppointments.filter((a) => a.status === "done").length;
    const scheduled = filteredAppointments.filter((a) => a.status === "scheduled").length;
    const noShow = filteredAppointments.filter((a) => a.status === "no_show").length;
    const canceled = filteredAppointments.filter((a) => a.status === "canceled").length;

    return { total, inService, checkedIn, done, scheduled, noShow, canceled };
  }, [filteredAppointments]);

  function applyRefresh() {
    setLoading(true);
    setTimeout(() => {
      setLoading(false);
      toast.success("Agenda atualizada");
    }, 420);
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "A agenda será exportada conforme os filtros selecionados."
    });
  }

  const prettyDate = format(date, "EEEE, dd 'de' MMMM", { locale: ptBR });

  return (
    <div className="space-y-10">
      <section className="relative rounded-2xl card-premium px-6 py-6 overflow-hidden">
        <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />

        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-foreground">Agenda do dia</h1>
            <p className="mt-0.5 text-[13px] text-muted-foreground/90">
              {prettyDate} • Controle por funcionário e visão geral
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
          <Popover>
            <PopoverTrigger asChild>
              <Button
                variant="outline"
                className={cn(
                  "h-9 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200",
                  "gap-2"
                )}
              >
                <CalendarDays className="h-4 w-4" />
                {format(date, "dd/MM/yyyy")}
              </Button>
            </PopoverTrigger>
            <PopoverContent className="w-auto p-0" align="start">
              <Calendar
                mode="single"
                selected={date}
                onSelect={(d) => d && setDate(d)}
                locale={ptBR}
                initialFocus
              />
            </PopoverContent>
          </Popover>

          <Select
            value={employeeId}
            onValueChange={(v) => setEmployeeId(v)}
            disabled={loadingEmployees}
          >
            <SelectTrigger className="h-9 w-[220px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Funcionário" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos os funcionários</SelectItem>
              {employees.map((e) => (
                <SelectItem key={e.id} value={e.id}>
                  {e.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>

          <div className="ml-auto hidden md:flex items-center gap-2 text-[12px] text-muted-foreground">
            <Filter className="h-4 w-4" />
            <span>Filtre para ver o dia de todos ou de um profissional.</span>
          </div>
        </div>
      </section>

      <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-6">
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Total</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.total}</div>
          </div>
        </div>
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Em atendimento</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.inService}</div>
          </div>
        </div>
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Check-in</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.checkedIn}</div>
          </div>
        </div>
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Concluídos</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.done}</div>
          </div>
        </div>
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Pendentes</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.scheduled}</div>
          </div>
        </div>
        <div className="card-premium rounded-[18px]">
          <div className="p-[18px]">
            <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Faltas</p>
            <div className="mt-4 text-[2.05rem] font-bold tracking-tight text-foreground tabular-nums leading-none">{kpis.noShow}</div>
          </div>
        </div>
      </section>

      {loading ? (
        <div className="card-premium rounded-[20px]">
          <div className="p-6">
            <div className="h-4 w-[260px] rounded bg-muted/60" />
            <div className="mt-4 h-24 rounded bg-muted/50" />
          </div>
        </div>
      ) : (
        <AgendaDayBoard
          mode={employeeId === "all" ? "all" : "single"}
          employees={employees}
          appointments={filteredAppointments}
          selectedEmployeeId={employeeId}
        />
      )}
    </div>
  );
}
