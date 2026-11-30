"use client";

import React from "react";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "@/components/ui/tooltip";

export type PermissionGateProps = {
  permission: string;
  children: React.ReactNode;
  fallback?: React.ReactNode;
  behavior?: "hide" | "disable";
  disabledTooltip?: string;
};

export function PermissionGate({
  permission,
  children,
  fallback = null,
  behavior = "hide",
  disabledTooltip = "Você não possui permissão para executar esta ação."
}: PermissionGateProps) {
  const { can, isLoaded } = useSecurity();

  // Enquanto carrega o snapshot inicial, não pisca elementos
  if (!isLoaded) {
    return <>{fallback}</>;
  }

  const hasAccess = can(permission);

  if (hasAccess) {
    return <>{children}</>;
  }

  if (behavior === "disable") {
    return (
      <TooltipProvider>
        <Tooltip>
          <TooltipTrigger asChild>
            <div className="inline-block cursor-not-allowed opacity-50 pointer-events-none">
              {children}
            </div>
          </TooltipTrigger>
          <TooltipContent className="max-w-xs text-xs">
            <p>{disabledTooltip}</p>
          </TooltipContent>
        </Tooltip>
      </TooltipProvider>
    );
  }

  return <>{fallback}</>;
}
