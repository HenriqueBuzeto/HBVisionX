"use client";

import { cn } from "@/utils/cn";
import type { ConditionalOrderStatus, ConditionalItemStatus, SettlementStatus } from "../types";
import {
  ORDER_STATUS_LABELS,
  ORDER_STATUS_VARIANTS,
  ITEM_STATUS_LABELS,
  ITEM_STATUS_VARIANTS,
  SETTLEMENT_STATUS_LABELS,
  SETTLEMENT_STATUS_VARIANTS,
} from "../utils/statusLabels";

type BadgeProps = {
  status: ConditionalOrderStatus | ConditionalItemStatus | SettlementStatus;
  type?: "order" | "item" | "settlement";
  className?: string;
};

export function ConditionalStatusBadge({ status, type = "order", className }: BadgeProps) {
  const labels =
    type === "order"
      ? ORDER_STATUS_LABELS
      : type === "item"
        ? ITEM_STATUS_LABELS
        : SETTLEMENT_STATUS_LABELS;
  const variants =
    type === "order"
      ? ORDER_STATUS_VARIANTS
      : type === "item"
        ? ITEM_STATUS_VARIANTS
        : SETTLEMENT_STATUS_VARIANTS;

  const label = labels[status as keyof typeof labels] ?? status;
  const variant = variants[status as keyof typeof variants] ?? "default";

  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium",
        variant === "default" && "bg-muted text-muted-foreground",
        variant === "success" && "bg-emerald-500/15 text-emerald-700 dark:text-emerald-400",
        variant === "warning" && "bg-amber-500/15 text-amber-700 dark:text-amber-400",
        variant === "error" && "bg-rose-500/15 text-rose-700 dark:text-rose-400",
        className
      )}
    >
      {label}
    </span>
  );
}
