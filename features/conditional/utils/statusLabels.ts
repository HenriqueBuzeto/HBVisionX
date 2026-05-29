/**
 * Labels e variantes visuais para status do condicional
 */

import type { ConditionalOrderStatus, ConditionalItemStatus, SettlementStatus } from "../types";

export const ORDER_STATUS_LABELS: Record<ConditionalOrderStatus, string> = {
  draft: "Rascunho",
  awaiting_shipment: "Aguardando envio",
  in_transit: "Em trânsito",
  received_at_destination: "Recebido no destino",
  delivered_to_customer: "Entregue à cliente",
  partially_returned: "Parcialmente devolvido",
  partially_sold: "Parcialmente vendido",
  awaiting_return: "Aguardando retorno",
  awaiting_interbranch_settlement: "Aguardando acerto interfilial",
  finalized: "Finalizado",
  cancelled: "Cancelado",
};

export const ORDER_STATUS_VARIANTS: Record<
  ConditionalOrderStatus,
  "default" | "success" | "warning" | "error"
> = {
  draft: "default",
  awaiting_shipment: "default",
  in_transit: "warning",
  received_at_destination: "warning",
  delivered_to_customer: "warning",
  partially_returned: "warning",
  partially_sold: "warning",
  awaiting_return: "warning",
  awaiting_interbranch_settlement: "warning",
  finalized: "success",
  cancelled: "error",
};

export const ITEM_STATUS_LABELS: Record<ConditionalItemStatus, string> = {
  separated_at_origin: "Separado na origem",
  shipped: "Enviado",
  in_transit: "Em trânsito",
  received_at_destination: "Recebido no destino",
  delivered_to_customer: "Entregue à cliente",
  returned_by_customer: "Devolvido pela cliente",
  awaiting_return_to_origin: "Aguardando retorno à origem",
  returning_to_origin: "Retornando à origem",
  received_back_at_origin: "Recebido na origem",
  converted_to_sale: "Convertido em venda",
  liquidated_interbranch: "Liquidado interfilial",
  finalized: "Finalizado",
};

export const ITEM_STATUS_VARIANTS: Record<
  ConditionalItemStatus,
  "default" | "success" | "warning" | "error"
> = {
  separated_at_origin: "default",
  shipped: "default",
  in_transit: "warning",
  received_at_destination: "warning",
  delivered_to_customer: "warning",
  returned_by_customer: "default",
  awaiting_return_to_origin: "warning",
  returning_to_origin: "warning",
  received_back_at_origin: "success",
  converted_to_sale: "success",
  liquidated_interbranch: "success",
  finalized: "success",
};

export const SETTLEMENT_STATUS_LABELS: Record<SettlementStatus, string> = {
  pending: "Pendente",
  partially_settled: "Parcialmente liquidado",
  settled: "Liquidado",
  cancelled: "Cancelado",
  under_review: "Em análise",
};

export const SETTLEMENT_STATUS_VARIANTS: Record<
  SettlementStatus,
  "default" | "success" | "warning" | "error"
> = {
  pending: "warning",
  partially_settled: "warning",
  settled: "success",
  cancelled: "error",
  under_review: "default",
};
