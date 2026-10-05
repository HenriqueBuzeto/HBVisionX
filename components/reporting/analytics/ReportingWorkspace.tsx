"use client";

import React from "react";
import { cn } from "@/lib/utils";

interface ReportingWorkspaceProps {
  children: React.ReactNode;
  className?: string;
}

export function ReportingWorkspace({ children, className }: ReportingWorkspaceProps) {
  return (
    <div className={cn("space-y-5 pb-16 min-h-screen text-foreground max-w-[1700px] mx-auto", className)}>
      {children}
    </div>
  );
}
