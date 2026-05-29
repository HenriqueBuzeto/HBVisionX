"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

import type { CrmWalletItem } from "@/features/crm/types";

export default function CrmHistoricoClienteIndexPage() {
  const router = useRouter();
  const [q, setQ] = useState("");
  const [loading, setLoading] = useState(false);
  const [wallet, setWallet] = useState<CrmWalletItem[]>([]);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const res = await fetch(new URL("/api/crm/wallet", window.location.origin).toString());
        if (!res.ok) throw new Error("Falha ao carregar carteira");
        const payload = (await res.json()) as { items?: CrmWalletItem[]; Items?: CrmWalletItem[] };
        const items = (payload as any).items ?? (payload as any).Items ?? [];
        if (!cancelled) setWallet(items);
      } catch {
        if (!cancelled) setWallet([]);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, []);

  const items = useMemo(() => {
    const qn = q.trim().toLowerCase();
    return wallet.filter((i) => {
      if (!qn) return true;
      const hay = `${i.customerName} ${i.customerCode ?? ""}`.toLowerCase();
      return hay.includes(qn);
    });
  }, [q, wallet]);

  const columns = useMemo(
    () => [
      {
        key: "cliente",
        header: "Cliente",
        render: (row: CrmWalletItem) => (
          <div className="min-w-0">
            <div className="font-semibold text-foreground truncate">{row.customerName}</div>
            <div className="text-xs text-muted-foreground">{row.customerCode ?? row.customerId}</div>
          </div>
        )
      },
      {
        key: "ultima",
        header: "Última compra",
        render: (row: CrmWalletItem) => (row.lastPurchase ? new Date(row.lastPurchase).toLocaleDateString("pt-BR") : "—")
      },
      {
        key: "dias",
        header: "Dias",
        render: (row: CrmWalletItem) => (row.daysSinceLastPurchase != null ? String(row.daysSinceLastPurchase) : "—")
      }
    ],
    []
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Histórico do cliente"
          subtitle="Acesso rápido ao Cliente 360° para vender melhor e fazer pós-venda com contexto."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Histórico do cliente" }
          ]}
        />
      }
    >
      <div className="space-y-4">
        {loading ? <Skeleton className="h-10 rounded-xl" /> : null}
        <RegistryFiltersBar>
          <div className="flex flex-wrap items-center gap-3">
            <Input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Buscar cliente por nome ou código" />
            <Button variant="outline" onClick={() => setQ("")}>Limpar</Button>
          </div>
        </RegistryFiltersBar>

        <RegistryListTable
          columns={columns as any}
          data={items as any}
          rowKey={(r) => (r as CrmWalletItem).customerId}
          isLoading={false}
          onRowClick={(row) => router.push(`/crm/clientes/${(row as CrmWalletItem).customerId}`)}
        />
      </div>
    </RegistryPageLayout>
  );
}
