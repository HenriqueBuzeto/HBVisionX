import type { PendingOrderRow, PendingOrdersPayload } from "./pending-orders-types";

export function getPendingOrdersPayload(now = new Date()): PendingOrdersPayload {
  return {
    kpis: {
      total: 0,
      late: 0,
      dueToday: 0,
      readyPickup: 0
    },
    byStage: [],
    orders: [] as PendingOrderRow[]
  };
}
