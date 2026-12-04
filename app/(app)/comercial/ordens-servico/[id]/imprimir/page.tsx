"use client";

import React, { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { Button } from "@/components/ui/button";
import { Printer, ArrowLeft, FileText, Wrench } from "lucide-react";
import Link from "next/link";
import { OSEnvelopePrint } from "@/components/optical/print/OSEnvelopePrint";
import { OSWorkbenchPrint } from "@/components/optical/print/OSWorkbenchPrint";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

export default function OpticalServiceOrderPrintPage({
  params,
  searchParams,
}: {
  params: Promise<{ id: string }>;
  searchParams: Promise<{ modelo?: string; formato?: string }>;
}) {
  const resolvedParams = React.use(params);
  const resolvedSearchParams = React.use(searchParams);
  const { id } = resolvedParams;
  const initialMode = resolvedSearchParams.modelo === "bancada" ? "bancada" : "envelope";
  const initialFormat = resolvedSearchParams.formato === "termico";

  const [mode, setMode] = useState<"envelope" | "bancada">(initialMode);
  const [compact, setCompact] = useState<boolean>(initialFormat);

  const branchId = "00000000-0000-0000-0000-000000000000";

  const { data: os, isLoading } = useQuery<OpticalServiceOrderDetail>({
    queryKey: ["optical-os-detail", branchId, id],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail>(
        `/api/v1/branches/${branchId}/optical-service-orders/${id}`
      );
    },
  });

  if (isLoading) {
    return (
      <div className="p-12 text-center text-muted-foreground font-medium">
        Carregando dados da Ordem de Serviço para impressão...
      </div>
    );
  }

  if (!os) {
    return (
      <div className="p-12 text-center text-red-600 font-bold">
        Ordem de Serviço não encontrada.
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-zinc-100 dark:bg-zinc-950 text-foreground print:bg-white print:text-black">
      {/* BARRA SUPERIOR DE AÇÕES (OCULTA NA IMPRESSÃO) */}
      <header className="bg-background border-b border-border sticky top-0 z-50 p-4 print:hidden shadow-sm">
        <div className="max-w-5xl mx-auto flex flex-col sm:flex-row items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <Link href={`/comercial/ordens-servico/${id}`}>
              <Button variant="ghost" size="sm">
                <ArrowLeft className="mr-1.5 h-4 w-4" /> Voltar à OS
              </Button>
            </Link>
            <div>
              <h1 className="text-lg font-bold">
                Impressão de OS #{os.orderNumber}
              </h1>
              <p className="text-xs text-muted-foreground">
                {os.customer.name}
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <div className="flex rounded-md border border-input p-0.5 bg-muted">
              <button
                type="button"
                onClick={() => setMode("envelope")}
                className={`px-3 py-1 text-xs font-semibold rounded-sm transition-all flex items-center gap-1.5 ${
                  mode === "envelope"
                    ? "bg-background text-foreground shadow-sm"
                    : "text-muted-foreground hover:text-foreground"
                }`}
              >
                <FileText className="h-3.5 w-3.5" /> Envelope de Lab
              </button>
              <button
                type="button"
                onClick={() => setMode("bancada")}
                className={`px-3 py-1 text-xs font-semibold rounded-sm transition-all flex items-center gap-1.5 ${
                  mode === "bancada"
                    ? "bg-background text-foreground shadow-sm"
                    : "text-muted-foreground hover:text-foreground"
                }`}
              >
                <Wrench className="h-3.5 w-3.5" /> Ficha de Bancada
              </button>
            </div>

            <Button
              variant={compact ? "default" : "outline"}
              size="sm"
              onClick={() => setCompact(!compact)}
              className="text-xs"
            >
              {compact ? "Formato: Térmico (80mm)" : "Formato: A4"}
            </Button>

            <Button
              size="sm"
              onClick={() => window.print()}
              className="bg-primary text-primary-foreground font-bold gap-1.5 shadow-sm"
            >
              <Printer className="h-4 w-4" /> Imprimir
            </Button>
          </div>
        </div>
      </header>

      {/* ÁREA DE PRÉ-VISUALIZAÇÃO / FOLHA IMPRESSA */}
      <main className="p-4 sm:p-8 flex justify-center print:p-0">
        <div className="bg-white shadow-xl print:shadow-none border border-zinc-200 print:border-none">
          {mode === "envelope" ? (
            <OSEnvelopePrint os={os} compact={compact} />
          ) : (
            <OSWorkbenchPrint os={os} compact={compact} />
          )}
        </div>
      </main>
    </div>
  );
}
