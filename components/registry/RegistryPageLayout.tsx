"use client";

import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";

export function RegistryPageLayout({
  header,
  statusCard,
  actionsBar,
  children,
  footer
}: {
  header: ReactNode;
  statusCard?: ReactNode;
  actionsBar?: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
}) {
  return (
    <div className="space-y-6">
      {header}

      {(statusCard || actionsBar) && (
        <div className={actionsBar ? "grid gap-4 lg:grid-cols-[1fr,auto] lg:items-start" : "grid gap-4"}>
          <div className="min-w-0">
            {statusCard ?? null}
          </div>
          {actionsBar ? (
            <div className="lg:pt-1">{actionsBar}</div>
          ) : null}
        </div>
      )}

      <Card className="card-premium rounded-[20px] p-4 md:p-6 overflow-hidden">{children}</Card>

      {footer ? <footer className="pt-2">{footer}</footer> : null}
    </div>
  );
}

