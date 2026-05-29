"use client";

import { useMemo } from "react";
import type { AgendaAppointment, AgendaEmployee } from "../agenda-types";
import { cn } from "@/lib/utils";

function statusBadge(status: AgendaAppointment["status"]) {
  if (status === "done") return "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25";
  if (status === "in_service") return "bg-sky-500/12 text-sky-700 border border-sky-500/20 dark:bg-sky-500/18 dark:text-sky-200 dark:border-sky-500/25";
  if (status === "checked_in") return "bg-indigo-500/12 text-indigo-700 border border-indigo-500/20 dark:bg-indigo-500/18 dark:text-indigo-200 dark:border-indigo-500/25";
  if (status === "no_show") return "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25";
  if (status === "canceled") return "bg-slate-500/10 text-slate-700 border border-slate-500/15 dark:bg-white/[0.04] dark:text-zinc-200 dark:border-white/[0.10]";
  return "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25";
}

function statusLabel(status: AgendaAppointment["status"]) {
  if (status === "scheduled") return "Agendado";
  if (status === "checked_in") return "Check-in";
  if (status === "in_service") return "Em atendimento";
  if (status === "done") return "Concluído";
  if (status === "no_show") return "Não compareceu";
  return "Cancelado";
}

function typeLabel(type: AgendaAppointment["type"]) {
  if (type === "consulta") return "Consulta";
  if (type === "retorno") return "Retorno";
  if (type === "ajuste") return "Ajuste";
  if (type === "orcamento") return "Orçamento";
  if (type === "entrega") return "Entrega";
  return "Interno";
}

export function AgendaDayBoard({
  mode,
  employees,
  appointments,
  selectedEmployeeId
}: {
  mode: "all" | "single";
  employees: AgendaEmployee[];
  appointments: AgendaAppointment[];
  selectedEmployeeId: string;
}) {
  const byEmployee = useMemo(() => {
    const map = new Map<string, AgendaAppointment[]>();
    for (const appt of appointments) {
      const key = appt.employeeId;
      const list = map.get(key) ?? [];
      list.push(appt);
      map.set(key, list);
    }
    for (const [, list] of map) {
      list.sort((a, b) => a.start.localeCompare(b.start));
    }
    return map;
  }, [appointments]);

  const visibleEmployees = useMemo(() => {
    if (mode === "single") return employees;
    if (selectedEmployeeId === "all") return employees;
    return employees.filter((e) => e.id === selectedEmployeeId);
  }, [employees, mode, selectedEmployeeId]);

  if (appointments.length === 0) {
    return (
      <div className="card-premium rounded-[20px]">
        <div className="p-6">
          <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Sem compromissos</h3>
          <p className="mt-1 text-[13px] text-muted-foreground">Nenhum agendamento para os filtros selecionados.</p>
        </div>
      </div>
    );
  }

  if (mode === "single") {
    const list = appointments.slice().sort((a, b) => a.start.localeCompare(b.start));

    return (
      <div className="card-premium rounded-[20px]">
        <div className="px-6 pt-6 pb-4">
          <h3 className="text-[15px] font-semibold tracking-tight text-foreground">Linha do tempo</h3>
          <p className="mt-1 text-[13px] text-muted-foreground">Agenda detalhada do profissional selecionado.</p>
        </div>
        <div className="px-6 pb-6">
          <div className="space-y-2">
            {list.map((appt) => (
              <div
                key={appt.id}
                className="rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-4 transition-colors duration-200 hover:bg-muted/40 dark:hover:bg-white/[0.05]"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="min-w-[240px]">
                    <div className="flex items-center gap-2">
                      <span className="text-[13px] font-semibold text-foreground tabular-nums">{appt.start}</span>
                      <span className="text-[13px] text-muted-foreground tabular-nums">— {appt.end}</span>
                      <span className={cn("ml-1 rounded-full px-2.5 py-1 text-[12px] font-semibold", statusBadge(appt.status))}>
                        {statusLabel(appt.status)}
                      </span>
                    </div>
                    <div className="mt-2 text-[14px] font-semibold text-foreground">{appt.customerName}</div>
                    <div className="mt-0.5 text-[13px] text-muted-foreground">{typeLabel(appt.type)}</div>
                  </div>
                  <div className="flex items-center gap-2">
                    <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
                      {appt.employeeName}
                    </span>
                  </div>
                </div>
                {appt.notes ? <div className="mt-3 text-[13px] text-muted-foreground">{appt.notes}</div> : null}
              </div>
            ))}
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="grid gap-5 lg:grid-cols-2 xl:grid-cols-3">
      {visibleEmployees.map((emp) => {
        const list = (byEmployee.get(emp.id) ?? []).slice();

        const inService = list.filter((a) => a.status === "in_service").length;
        const scheduled = list.filter((a) => a.status === "scheduled").length;
        const noShow = list.filter((a) => a.status === "no_show").length;

        return (
          <div key={emp.id} className="card-premium rounded-[20px] overflow-hidden flex flex-col">
            <div className="px-6 pt-6 pb-4">
              <div className="flex items-start justify-between gap-3">
                <div>
                  <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{emp.name}</h3>
                  <p className="mt-1 text-[13px] text-muted-foreground">{emp.role ?? "Agenda do dia"}</p>
                </div>
                <div className="flex flex-col items-end gap-1">
                  <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
                    {list.length} itens
                  </span>
                  <div className="flex items-center gap-1.5 text-[12px] text-muted-foreground tabular-nums">
                    <span>Atend.: {inService}</span>
                    <span className="opacity-60">•</span>
                    <span>Pend.: {scheduled}</span>
                    <span className="opacity-60">•</span>
                    <span>Faltas: {noShow}</span>
                  </div>
                </div>
              </div>
            </div>

            <div className="px-6 pb-6 flex-1">
              {list.length === 0 ? (
                <div className="rounded-[16px] border border-dashed border-black/[0.10] dark:border-white/[0.10] bg-muted/20 dark:bg-white/[0.02] p-4">
                  <p className="text-[13px] text-muted-foreground">Sem agendamentos hoje.</p>
                </div>
              ) : (
                <div className="space-y-2">
                  {list.map((appt) => (
                    <div
                      key={appt.id}
                      className="rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-4 transition-colors duration-200 hover:bg-muted/40 dark:hover:bg-white/[0.05]"
                    >
                      <div className="flex items-start justify-between gap-3">
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="text-[13px] font-semibold text-foreground tabular-nums">{appt.start}</span>
                            <span className="text-[13px] text-muted-foreground tabular-nums">— {appt.end}</span>
                          </div>
                          <div className="mt-2 text-[14px] font-semibold text-foreground">{appt.customerName}</div>
                          <div className="mt-0.5 text-[13px] text-muted-foreground">{typeLabel(appt.type)}</div>
                        </div>
                        <span className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", statusBadge(appt.status))}>
                          {statusLabel(appt.status)}
                        </span>
                      </div>
                      {appt.notes ? <div className="mt-3 text-[13px] text-muted-foreground">{appt.notes}</div> : null}
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        );
      })}
    </div>
  );
}
