"use client";

import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export function FormGrid({
  children,
  className,
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn("grid grid-cols-1 gap-5 md:grid-cols-12", className)}>
      {children}
    </div>
  );
}
