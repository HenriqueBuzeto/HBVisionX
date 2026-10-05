"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";

// Icons & Primitives
import { Button } from "@/components/ui/button";
import { RefreshCcw, TrendingUp } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend } from "recharts";

type PriceHistoryItem = {
  id: string;
  sku: string;
  productName: string;
  supplierName: string;
  lastPrice: number;
  minPrice12m: number;
  maxPrice12m: number;
  fluctuation: number; // e.g. -4.5 or +2.3
};

export default function HistoricoPrecosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [historyItems, setHistoryItems] = useState<PriceHistoryItem[]>([
    {
      id: "1",
      sku: "ARM-RAYBAN-5021",
      productName: "Armação Ray-Ban Clubmaster 5021",
      supplierName: "Luxottica Brasil",
      lastPrice: 420.00,
      minPrice12m: 395.00,
      maxPrice12m: 440.00,
      fluctuation: -2.3
    },
    {
      id: "2",
      sku: "ARM-OAKLEY-9011",
      productName: "Armação Oakley Holbrook 9011",
      supplierName: "Luxottica Brasil",
      lastPrice: 380.00,
      minPrice12m: 370.00,
      maxPrice12m: 390.00,
      fluctuation: 1.5
    },
    {
      id: "3",
      sku: "LEN-VARILUX-TRANS",
      productName: "Lente Varilux Liberty Orma Transitions",
      supplierName: "Essilor da Amazônia",
      lastPrice: 650.00,
      minPrice12m: 620.00,
      maxPrice12m: 680.00,
      fluctuation: -4.5
    }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const chartData = [
    { name: "Jan", "Ray-Ban": 400, "Oakley": 370 },
    { name: "Mar", "Ray-Ban": 410, "Oakley": 375 },
    { name: "Mai", "Ray-Ban": 430, "Oakley": 390 },
    { name: "Jul", "Ray-Ban": 420, "Oakley": 380 }
  ];

  const filteredItems = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return historyItems.filter(i => {
      if (q) {
        return i.productName.toLowerCase().includes(q) || i.sku.toLowerCase().includes(q);
      }
      return true;
    });
  }, [historyItems, filterState.searchQuery]);

  // Columns definition
  const columns: PurchaseColumnDef<PriceHistoryItem>[] = [
    {
      id: "sku",
      header: "Código/SKU",
      cell: (row) => <span className="font-mono text-sm">{row.sku}</span>,
      enableSorting: true,
      sortingKey: "sku"
    },
    {
      id: "productName",
      header: "Produto",
      cell: (row) => <span className="font-medium text-foreground">{row.productName}</span>,
      enableSorting: true,
      sortingKey: "productName"
    },
    {
      id: "supplierName",
      header: "Fornecedor",
      cell: (row) => row.supplierName,
      enableSorting: true,
      sortingKey: "supplierName"
    },
    {
      id: "lastPrice",
      header: "Último Custo",
      cell: (row) => <span className="font-medium">{formatBRL(row.lastPrice)}</span>,
      enableSorting: true,
      sortingKey: "lastPrice"
    },
    {
      id: "range",
      header: "Mín/Máx (12m)",
      cell: (row) => (
        <div className="flex items-center gap-1 text-sm text-muted-foreground">
          <span>{formatBRL(row.minPrice12m)}</span>
          <span>-</span>
          <span>{formatBRL(row.maxPrice12m)}</span>
        </div>
      ),
    },
    {
      id: "fluctuation",
      header: "Variação",
      cell: (row) => {
        const isUp = row.fluctuation > 0;
        const isDown = row.fluctuation < 0;
        
        return (
          <div className={cn(
            "flex items-center gap-1 font-medium",
            isUp ? "text-rose-600 dark:text-rose-400" : isDown ? "text-emerald-600 dark:text-emerald-400" : "text-muted-foreground"
          )}>
            {isUp && <TrendingUp className="w-3 h-3" />}
            {isDown && <TrendingUp className="w-3 h-3 rotate-180" />}
            <span>{row.fluctuation > 0 ? "+" : ""}{row.fluctuation}%</span>
          </div>
        );
      },
      enableSorting: true,
      sortingKey: "fluctuation"
    }
  ];

  return (
    <PurchasePageLayout>
      <PurchasePageHeader
        title="Histórico de Preços de Compra"
        description="Acompanhe a variação de custo dos produtos no tempo e compare fornecedores."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Compras", href: "/compras/dashboard" },
          { label: "Histórico de Preços" }
        ]}
        actions={
          <Button variant="outline" className="gap-2" onClick={() => loadData()}>
            <RefreshCcw className="w-4 h-4" />
            Atualizar
          </Button>
        }
      />

      <PurchaseFilters
        onChange={setFilterState}
      />

      <div className="rounded-lg border bg-card p-6 mb-6">
        <h3 className="text-lg font-semibold mb-4">Evolução Histórica por SKU</h3>
        <ResponsiveContainer width="100%" height={260}>
          <LineChart data={chartData} margin={{ top: 10, right: 10, left: 10, bottom: 0 }}>
            <CartesianGrid strokeDasharray="3 3" vertical={false} strokeOpacity={0.1} />
            <XAxis dataKey="name" strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <YAxis tickFormatter={(v) => `R$ ${v}`} strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <RechartsTooltip formatter={(v: any) => [formatBRL(v), ""]} />
            <Legend verticalAlign="top" height={36} iconType="circle" />
            <Line type="monotone" dataKey="Ray-Ban" stroke="#06b6d4" strokeWidth={2} dot={true} />
            <Line type="monotone" dataKey="Oakley" stroke="#10b981" strokeWidth={2} dot={true} />
          </LineChart>
        </ResponsiveContainer>
      </div>

      <PurchaseDataTable
        data={filteredItems}
        columns={columns}
        loading={loading}
      />
    </PurchasePageLayout>
  );
}
