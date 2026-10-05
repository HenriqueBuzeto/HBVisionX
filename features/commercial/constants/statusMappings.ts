import { type VariantProps } from "class-variance-authority";
import { badgeVariants } from "@/components/ui/badge";

export type CommercialStatusType = "Quote" | "SalesOrder" | "SalesReturn" | "ReturnInventory" | "ReturnRefund";

export interface StatusMapping {
  value: string;
  label: string;
  variant: VariantProps<typeof badgeVariants>["variant"];
  description?: string;
  isTerminal?: boolean;
}

export const QuoteStatusMap: Record<string, StatusMapping> = {
  draft: { value: "draft", label: "Rascunho", variant: "secondary", description: "Orçamento em edição" },
  open: { value: "open", label: "Aberto", variant: "default", description: "Orçamento aberto / enviado" },
  accepted: { value: "accepted", label: "Aceito", variant: "default", description: "Orçamento aceito pelo cliente" },
  rejected: { value: "rejected", label: "Rejeitado", variant: "destructive", isTerminal: true },
  expired: { value: "expired", label: "Expirado", variant: "outline", isTerminal: true },
  converted: { value: "converted", label: "Convertido", variant: "outline", isTerminal: true },
  canceled: { value: "canceled", label: "Cancelado", variant: "destructive", isTerminal: true },
};

export const SalesOrderStatusMap: Record<string, StatusMapping> = {
  draft: { value: "draft", label: "Rascunho", variant: "secondary" },
  confirmed: { value: "confirmed", label: "Confirmado", variant: "default" },
  expired: { value: "expired", label: "Expirado", variant: "outline", isTerminal: true },
  converted: { value: "converted", label: "Convertido", variant: "outline", isTerminal: true },
  canceled: { value: "canceled", label: "Cancelado", variant: "destructive", isTerminal: true },
};

export const SalesReturnStatusMap: Record<string, StatusMapping> = {
  requested: { value: "requested", label: "Solicitado", variant: "secondary" },
  in_review: { value: "in_review", label: "Em Análise", variant: "secondary" },
  approved: { value: "approved", label: "Aprovado", variant: "default" },
  rejected: { value: "rejected", label: "Rejeitado", variant: "destructive", isTerminal: true },
  processing: { value: "processing", label: "Processando", variant: "default" },
  completed: { value: "completed", label: "Concluído", variant: "default", isTerminal: true },
  canceled: { value: "canceled", label: "Cancelado", variant: "destructive", isTerminal: true },
};

export const ReturnInventoryDispositionMap: Record<string, StatusMapping> = {
  restock: { value: "restock", label: "Restaurar Estoque", variant: "default" },
  quarantine: { value: "quarantine", label: "Quarentena", variant: "secondary" },
  damaged: { value: "damaged", label: "Avariado", variant: "destructive" },
  no_physical_return: { value: "no_physical_return", label: "Sem Retorno Físico", variant: "outline" },
};

export const ReturnRefundStatusMap: Record<string, StatusMapping> = {
  not_required: { value: "not_required", label: "Não Exigido", variant: "outline" },
  pending: { value: "pending", label: "Pendente", variant: "secondary" },
  partially_refunded: { value: "partially_refunded", label: "Reembolsado Parcialmente", variant: "default" },
  refunded: { value: "refunded", label: "Reembolsado", variant: "default" },
  failed: { value: "failed", label: "Falha", variant: "destructive" },
};

export function getStatusMapping(type: CommercialStatusType, value: string): StatusMapping {
  let map: Record<string, StatusMapping> = {};
  switch (type) {
    case "Quote": map = QuoteStatusMap; break;
    case "SalesOrder": map = SalesOrderStatusMap; break;
    case "SalesReturn": map = SalesReturnStatusMap; break;
    case "ReturnInventory": map = ReturnInventoryDispositionMap; break;
    case "ReturnRefund": map = ReturnRefundStatusMap; break;
  }
  return map[value] || { value, label: value, variant: "outline" };
}
