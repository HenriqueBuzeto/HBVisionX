"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

export type StatusBadgeVariant = "active" | "inactive" | "blocked" | "pending";

export function StatusBadge({
  variant,
  children,
  className,
}: {
  variant: StatusBadgeVariant;
  children: string;
  className?: string;
}) {
  const styles: Record<StatusBadgeVariant, string> = {
    active: "border-emerald-200 bg-emerald-50 text-emerald-700",
    inactive: "border-slate-200 bg-slate-100 text-slate-600",
    blocked: "border-red-200 bg-red-50 text-red-700",
    pending: "border-orange-200 bg-orange-50 text-orange-700",
  };

  return (
    <Badge variant="outline" className={cn("h-6 px-2.5", styles[variant], className)}>
      {children}
    </Badge>
  );
}
