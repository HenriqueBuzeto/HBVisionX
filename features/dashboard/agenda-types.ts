export type AgendaEmployee = {
  id: string;
  name: string;
  role?: string;
  color?: string;
};

export type AgendaStatus = "scheduled" | "checked_in" | "in_service" | "done" | "no_show" | "canceled";

export type AgendaAppointment = {
  id: string;
  date: string; // yyyy-MM-dd
  start: string; // HH:mm
  end: string; // HH:mm
  employeeId: string;
  employeeName: string;
  customerName: string;
  type: "consulta" | "retorno" | "ajuste" | "orcamento" | "entrega" | "externo";
  status: AgendaStatus;
  notes?: string;
};

export type AgendaPayload = {
  date: string; // yyyy-MM-dd
  employees: AgendaEmployee[];
  appointments: AgendaAppointment[];
};
