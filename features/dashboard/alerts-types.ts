export type AlertLevel = "info" | "warning" | "danger" | "success";

export type AlertArea = "financeiro" | "os_laboratorio" | "estoque" | "comercial" | "cadastros" | "sistema";

export type AlertStatus = "open" | "snoozed" | "resolved";

export type AlertRow = {
  id: string;
  title: string;
  subtitle?: string;
  level: AlertLevel;
  area: AlertArea;
  status: AlertStatus;
  branch?: string;
  assignee?: string;
  createdAt: string; // yyyy-MM-dd
  dueAt?: string; // yyyy-MM-dd
  source?: string;
};

export type AlertsPayload = {
  alerts: AlertRow[];
};
