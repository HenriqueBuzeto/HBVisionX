"use client";

import React from "react";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle
} from "@/components/ui/sheet";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Badge } from "@/components/ui/badge";

interface DrillDownTab {
  id: string;
  label: string;
  content: React.ReactNode;
}

interface DrillDownDrawerProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
  subtitle?: string;
  badge?: string;
  tabs?: DrillDownTab[];
  children?: React.ReactNode;
}

export function DrillDownDrawer({
  isOpen,
  onClose,
  title,
  subtitle,
  badge,
  tabs,
  children
}: DrillDownDrawerProps) {
  return (
    <Sheet open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <SheetContent side="right" className="w-[90vw] sm:max-w-xl md:max-w-2xl lg:max-w-3xl overflow-y-auto p-6 flex flex-col gap-5">
        <SheetHeader className="border-b border-border/70 pb-3 text-left">
          <div className="flex items-center justify-between gap-3">
            <SheetTitle className="text-lg font-bold text-foreground">
              {title}
            </SheetTitle>
            {badge && (
              <Badge variant="outline" className="border-orange-500/40 text-orange-600 bg-orange-500/5">
                {badge}
              </Badge>
            )}
          </div>
          {subtitle && (
            <p className="text-xs text-muted-foreground mt-0.5">{subtitle}</p>
          )}
        </SheetHeader>

        {tabs && tabs.length > 0 ? (
          <Tabs defaultValue={tabs[0].id} className="w-full flex-1 flex flex-col">
            <TabsList className="bg-muted/60 p-1 rounded-lg self-start h-8">
              {tabs.map((tab) => (
                <TabsTrigger
                  key={tab.id}
                  value={tab.id}
                  className="text-xs font-semibold px-3 py-1 data-[state=active]:bg-background data-[state=active]:text-foreground"
                >
                  {tab.label}
                </TabsTrigger>
              ))}
            </TabsList>

            <div className="mt-4 flex-1">
              {tabs.map((tab) => (
                <TabsContent key={tab.id} value={tab.id} className="mt-0 focus-visible:outline-none">
                  {tab.content}
                </TabsContent>
              ))}
            </div>
          </Tabs>
        ) : (
          <div className="flex-1">{children}</div>
        )}
      </SheetContent>
    </Sheet>
  );
}
