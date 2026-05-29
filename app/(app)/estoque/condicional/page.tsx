"use client";

import { useState, useCallback } from "react";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { ConditionalProvider, useConditional } from "@/features/conditional/ConditionalContext";
import {
  ConditionalPageHeader,
  ConditionalFilters,
  ConditionalSummaryCards,
  ConditionalTable,
  ConditionalDetailPanel,
  NewConditionalModal,
} from "@/features/conditional/components";

function ConditionalPageContent() {
  const { setFilters } = useConditional();
  const [newModalOpen, setNewModalOpen] = useState(false);

  const handleRefresh = useCallback(() => {
    setFilters({});
    // Em produção: refetch dos dados
  }, [setFilters]);

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Estoque", href: "/estoque/geral" },
          { label: "Condicional" },
        ]}
      />

      <ConditionalPageHeader
        onNewConditional={() => setNewModalOpen(true)}
        onReceive={() => {}}
        onRegisterReturn={() => {}}
        onConvertToSale={() => {}}
        onExport={() => {}}
        onRefresh={handleRefresh}
      />

      <ConditionalFilters />

      <ConditionalSummaryCards />

      <div className="relative min-h-[400px]">
        <ConditionalTable />
      </div>

      <ConditionalDetailPanel />

      <NewConditionalModal open={newModalOpen} onOpenChange={setNewModalOpen} />
    </div>
  );
}

export default function ConditionalPage() {
  return (
    <ConditionalProvider>
      <ConditionalPageContent />
    </ConditionalProvider>
  );
}
