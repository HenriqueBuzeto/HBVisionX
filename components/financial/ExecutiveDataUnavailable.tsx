"use client";

import Link from "next/link";
import { AlertTriangle } from "lucide-react";
import { FinancialPageLayout } from "./FinancialPageLayout";
import { FinancialHeader } from "./FinancialHeader";

export function ExecutiveDataUnavailable({ title, pageKey }: { title: string; pageKey: string }) {
  return (
    <FinancialPageLayout>
      <FinancialHeader title={title} pageKey={pageKey} breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Executivo" },
        { label: title }
      ]} />
      <section role="status" className="rounded-2xl border border-border bg-card p-6 space-y-3">
        <AlertTriangle className="h-5 w-5 text-amber-600" aria-hidden="true" />
        <h2 className="font-semibold">Indicadores indisponíveis</h2>
        <p className="text-sm text-muted-foreground">A integração com a fonte oficial ainda não foi homologada. Nenhum valor ou indicador simulado será apresentado como dado operacional.</p>
        <Link href="/dashboard" className="inline-flex text-sm font-medium underline">Voltar ao dashboard</Link>
      </section>
    </FinancialPageLayout>
  );
}
