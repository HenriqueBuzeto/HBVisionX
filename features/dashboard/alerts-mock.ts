import { format, addDays, subDays, startOfDay } from "date-fns";
import type { AlertArea, AlertLevel, AlertRow, AlertsPayload } from "./alerts-types";

function mk(
  id: string,
  title: string,
  subtitle: string | undefined,
  level: AlertLevel,
  area: AlertArea,
  opts?: Partial<Pick<AlertRow, "branch" | "assignee" | "status" | "source" | "createdAt" | "dueAt">>
): AlertRow {
  const today = startOfDay(new Date());
  return {
    id,
    title,
    subtitle,
    level,
    area,
    status: opts?.status ?? "open",
    branch: opts?.branch,
    assignee: opts?.assignee,
    source: opts?.source,
    createdAt: opts?.createdAt ?? format(subDays(today, 1), "yyyy-MM-dd"),
    dueAt: opts?.dueAt
  };
}

export const areaLabels: Record<AlertArea, string> = {
  financeiro: "Financeiro",
  os_laboratorio: "OS & Laboratório",
  estoque: "Estoque",
  comercial: "Comercial",
  cadastros: "Cadastros",
  sistema: "Sistema"
};

export function getAlertsPayload(): AlertsPayload {
  const today = startOfDay(new Date());

  const alerts: AlertRow[] = [
    mk(
      "al-1",
      "12 contas vencem hoje",
      "Priorizar financeiro e renegociação",
      "warning",
      "financeiro",
      { branch: "Matriz", assignee: "Julia", dueAt: format(today, "yyyy-MM-dd"), source: "Contas a pagar" }
    ),
    mk(
      "al-2",
      "Laboratório X com atraso médio +2 dias",
      "Monitorar prazos e SLAs",
      "danger",
      "os_laboratorio",
      { branch: "Centro", assignee: "Marcos", dueAt: format(addDays(today, -1), "yyyy-MM-dd"), source: "OS" }
    ),
    mk(
      "al-3",
      "7 clientes com lentes vencendo",
      "Ação de pós-venda recomendada",
      "info",
      "comercial",
      { assignee: "Ana", dueAt: format(addDays(today, 1), "yyyy-MM-dd"), source: "CRM" }
    ),
    mk(
      "al-4",
      "Estoque crítico em 19 itens",
      "Itens com saldo abaixo do mínimo",
      "warning",
      "estoque",
      { branch: "Sul", assignee: "Carlos", dueAt: format(addDays(today, 2), "yyyy-MM-dd"), source: "Estoque" }
    ),
    mk(
      "al-5",
      "Caixas sem fechamento",
      "2 caixas abertos há mais de 24h",
      "danger",
      "financeiro",
      { branch: "Centro", assignee: "Julia", dueAt: format(addDays(today, -2), "yyyy-MM-dd"), source: "Caixa" }
    ),
    mk(
      "al-6",
      "Cadastro de cliente incompleto",
      "2 clientes sem telefone/cidade",
      "info",
      "cadastros",
      { assignee: "Julia", source: "Cadastros" }
    ),
    mk(
      "al-7",
      "Backup concluído",
      "Rotina diária executada",
      "success",
      "sistema",
      { status: "resolved", source: "Infra" }
    ),
    mk(
      "al-8",
      "Orçamentos abertos sem retorno",
      "14 orçamentos parados há 7 dias",
      "warning",
      "comercial",
      { assignee: "Ana", dueAt: format(addDays(today, -3), "yyyy-MM-dd"), source: "Orçamentos" }
    ),
    mk(
      "al-9",
      "Pagamento PIX pendente",
      "3 vendas aguardando confirmação",
      "warning",
      "financeiro",
      { branch: "Matriz", assignee: "Carlos", dueAt: format(today, "yyyy-MM-dd"), source: "PDV" }
    )
  ];

  return { alerts };
}
