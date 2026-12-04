"use client";

import React, { use } from "react";
import { InventoryScannerProvider } from "@/components/inventory/scanner/InventoryScannerContext";
import { InventoryContinuousScanner } from "@/components/inventory/scanner/InventoryContinuousScanner";

export default function InventoryExecutionPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const resolvedParams = use(params);
  const { id } = resolvedParams;

  return (
    <InventoryScannerProvider inventoryId={id} inventoryNumber={`INV-${id.substring(0, 8)}`}>
      <InventoryContinuousScanner />
    </InventoryScannerProvider>
  );
}
