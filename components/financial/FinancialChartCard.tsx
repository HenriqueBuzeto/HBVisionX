"use client";

import React, { useState } from "react";
import { cn } from "@/lib/utils";
import { Card } from "@/components/ui/card";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";

interface FinancialChartCardProps {
  title: string;
  description?: string;
  children: React.ReactNode | ((activeTab: string) => React.ReactNode);
  tabs?: Array<{ value: string; label: string }>;
  defaultTab?: string;
  actions?: React.ReactNode;
  className?: string;
}

export function FinancialChartCard({
  title,
  description,
  children,
  tabs,
  defaultTab,
  actions,
  className
}: FinancialChartCardProps) {
  const [activeTab, setActiveTab] = useState(defaultTab || (tabs && tabs.length > 0 ? tabs[0].value : ""));

  return (
    <Card className={cn("rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-4 shadow-sm", className)}>
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 border-b border-border/40 dark:border-white/[0.03] pb-3">
        <div className="space-y-0.5">
          <h3 className="text-sm font-bold text-foreground">{title}</h3>
          {description && <p className="text-[11px] text-muted-foreground">{description}</p>}
        </div>

        <div className="flex items-center gap-3 shrink-0 flex-wrap">
          {tabs && tabs.length > 0 && (
            <Tabs value={activeTab} onValueChange={setActiveTab} className="w-auto">
              <TabsList className="h-8 p-1 bg-muted/65 dark:bg-white/[0.02] rounded-lg">
                {tabs.map((tab) => (
                  <TabsTrigger
                    key={tab.value}
                    value={tab.value}
                    className="rounded-md px-3 py-1 text-[11px] font-bold transition-all data-[state=active]:bg-background data-[state=active]:text-foreground data-[state=active]:shadow-sm"
                  >
                    {tab.label}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          )}

          {actions}
        </div>
      </div>

      <div className="w-full min-h-[260px] flex items-center justify-center">
        {typeof children === "function" ? children(activeTab) : children}
      </div>
    </Card>
  );
}
