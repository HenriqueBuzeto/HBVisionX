"use client";

import React, { useMemo } from "react";
import { cn } from "@/lib/utils";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
  SheetFooter
} from "@/components/ui/sheet";
import { Tabs, TabsList, TabsTrigger, TabsContent } from "@/components/ui/tabs";
import { FinancialEmptyState } from "./FinancialEmptyState";

interface DrawerTab {
  value: string;
  label: string;
  content: React.ReactNode;
}

interface FinancialDrawerProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  tabs: DrawerTab[]; // Overridden or supplemented tabs
  footer?: React.ReactNode;
  className?: string;
}

// Exactly mandated tabs in order
const MANDATED_TAB_KEYS = [
  "resumo",
  "historico",
  "timeline",
  "documentos",
  "relacionamentos",
  "auditoria",
  "logs"
] as const;

const TAB_LABELS: Record<string, string> = {
  resumo: "Resumo",
  historico: "Histórico",
  timeline: "Timeline",
  documentos: "Documentos",
  relacionamentos: "Relacionamentos",
  auditoria: "Auditoria",
  logs: "Logs"
};

export const FinancialDrawer = React.memo(function FinancialDrawer({
  open,
  onOpenChange,
  title,
  description,
  tabs = [],
  footer,
  className
}: FinancialDrawerProps) {
  // Construct the 7 mandated tabs in correct order
  const finalTabs = useMemo(() => {
    return MANDATED_TAB_KEYS.map((key) => {
      const provided = tabs.find((t) => t.value === key);
      return {
        value: key,
        label: TAB_LABELS[key],
        content: provided ? (
          provided.content
        ) : (
          <FinancialEmptyState
            type="empty"
            title={`${TAB_LABELS[key]} vazio`}
            description={`Nenhuma informação registrada para esta aba de ${TAB_LABELS[key].toLowerCase()} no momento.`}
          />
        )
      };
    });
  }, [tabs]);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        side="right"
        className={cn(
          "w-full sm:max-w-md md:max-w-lg border-l border-border bg-card dark:border-white/[0.04] p-0 flex flex-col h-full shadow-2xl transition duration-200 ease-in-out focus-visible:outline-none",
          className
        )}
      >
        {/* Header */}
        <SheetHeader className="p-5 border-b border-border/40 dark:border-white/[0.03] space-y-1 select-none">
          <SheetTitle className="text-base font-bold text-foreground">{title}</SheetTitle>
          {description && (
            <SheetDescription className="text-xs text-muted-foreground leading-normal">
              {description}
            </SheetDescription>
          )}
        </SheetHeader>

        {/* Mandated 7 Tabs Content */}
        <Tabs defaultValue="resumo" className="flex-1 flex flex-col overflow-hidden">
          <div className="px-5 py-2 border-b border-border/40 dark:border-white/[0.03] bg-muted/20 dark:bg-white/[0.01]">
            <TabsList className="w-full h-9 p-1 bg-muted/65 dark:bg-white/[0.02] rounded-lg flex gap-1 justify-start overflow-x-auto select-none no-scrollbar">
              {finalTabs.map((tab) => (
                <TabsTrigger
                  key={tab.value}
                  value={tab.value}
                  className="rounded-md px-3 py-1.5 text-[11px] font-bold transition-all data-[state=active]:bg-background data-[state=active]:text-foreground data-[state=active]:shadow-sm cursor-pointer whitespace-nowrap focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none"
                >
                  {tab.label}
                </TabsTrigger>
              ))}
            </TabsList>
          </div>

          <div className="flex-1 overflow-y-auto p-5">
            {finalTabs.map((tab) => (
              <TabsContent
                key={tab.value}
                value={tab.value}
                className="mt-0 focus-visible:outline-none focus-visible:ring-0 space-y-4"
              >
                {tab.content}
              </TabsContent>
            ))}
          </div>
        </Tabs>

        {/* Footer */}
        {footer && (
          <SheetFooter className="p-4 border-t border-border/40 dark:border-white/[0.03] bg-muted/10 dark:bg-white/[0.01] shrink-0 mt-auto flex items-center justify-end gap-2">
            {footer}
          </SheetFooter>
        )}
      </SheetContent>
    </Sheet>
  );
});
