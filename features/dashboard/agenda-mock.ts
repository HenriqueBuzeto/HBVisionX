import { format } from "date-fns";
import type { AgendaAppointment, AgendaEmployee, AgendaPayload } from "./agenda-types";

export const FALLBACK_EMPLOYEES: AgendaEmployee[] = [
  { id: "emp-ana", name: "Ana", role: "Vendas", color: "#f97316" },
  { id: "emp-carlos", name: "Carlos", role: "Vendas", color: "#0ea5e9" },
  { id: "emp-julia", name: "Julia", role: "Recepção", color: "#22c55e" },
  { id: "emp-marcos", name: "Marcos", role: "Óptica", color: "#a855f7" }
];

function mk(
  date: string,
  start: string,
  end: string,
  employee: AgendaEmployee,
  customerName: string,
  type: AgendaAppointment["type"],
  status: AgendaAppointment["status"],
  notes?: string
): AgendaAppointment {
  return {
    id: `${date}-${employee.id}-${start}`,
    date,
    start,
    end,
    employeeId: employee.id,
    employeeName: employee.name,
    customerName,
    type,
    status,
    ...(notes ? { notes } : {})
  };
}

export function getAgendaPayload(dateInput: Date, employees?: AgendaEmployee[]): AgendaPayload {
  const date = format(dateInput, "yyyy-MM-dd");
  const list = employees?.length ? employees : FALLBACK_EMPLOYEES;

  const ana = list[0] ?? FALLBACK_EMPLOYEES[0];
  const carlos = list[1] ?? FALLBACK_EMPLOYEES[1];
  const julia = list[2] ?? FALLBACK_EMPLOYEES[2];
  const marcos = list[3] ?? FALLBACK_EMPLOYEES[3];

  const appointments: AgendaAppointment[] = [
    mk(date, "08:30", "09:00", julia, "Chegada - Check-in", "externo", "checked_in", "Confirmar dados e receita"),
    mk(date, "09:00", "09:40", ana, "Maria Souza", "consulta", "in_service", "Primeira consulta"),
    mk(date, "09:30", "10:00", carlos, "João Nunes", "orcamento", "scheduled", "Armação + lente"),
    mk(date, "10:10", "10:30", julia, "Contato - retorno", "externo", "scheduled", "Ligar sobre retirada"),
    mk(date, "10:30", "11:10", marcos, "Carla Lima", "ajuste", "scheduled"),
    mk(date, "11:20", "12:00", ana, "Pedro Martins", "retorno", "scheduled"),
    mk(date, "13:30", "14:00", julia, "Entrega pronta", "entrega", "scheduled"),
    mk(date, "14:10", "14:50", carlos, "Julia Reis", "consulta", "scheduled"),
    mk(date, "15:00", "15:30", marcos, "Ajuste armação", "ajuste", "scheduled"),
    mk(date, "16:10", "16:40", ana, "Cliente sem comparecer", "consulta", "no_show"),
    mk(date, "17:00", "17:20", julia, "Financeiro", "externo", "done")
  ];

  return { date, employees: list, appointments };
}
