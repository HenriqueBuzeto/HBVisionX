"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Primitives & Icons
import { Button } from "@/components/ui/button";
import { RefreshCcw } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend } from "recharts";

export default function EstoqueDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      {
        id: "valor_estoque_val",
        title: "Valor total em estoque",
        value: 184500.00,
        format: "currency",
        iconName: "piggy",
        changePercent: 4.2,
        changeLabel: "vs mês anterior",
        sparklineData: [168000, 175000, 184500]
      },
      {
        id: "giro_estoque",
        title: "Giro de Estoque",
        value: 2.4,
        format: "number",
        iconName: "trend",
        changeLabel: "Vezes ao ano"
      },
      {
        id: "rupturas_count",
        title: "Itens c/ Ruptura",
        value: 4,
        format: "number",
        iconName: "warning",
        changeLabel: "Sem saldo físico"
      },
      {
        id: "estoque_negativo",
        title: "Negativos Impedidos",
        value: 18,
        format: "number",
        iconName: "warning",
        changeLabel: "Tentativas auditadas e bloqueadas"
      }
    ];
  }, []);

  const insights: FinancialInsight[] = useMemo(() => {
    return [
      {
        id: "critical_stock",
        type: "error",
        message: "Atenção: 5 produtos de alta curva (Classe A) estão abaixo do estoque mínimo de segurança."
      },
      {
        id: "negative_attempt",
        type: "warning",
        message: "Auditoria: Bloqueada tentativa de venda sem estoque do item ARM-RAYBAN-5021 no PDV Filial Matriz (IP: 192.168.1.15)."
      }
    ];
  }, []);

  const chartData = [
    { name: "Classe A", Qtd: 35, Valor: 120000 },
    { name: "Classe B", Qtd: 80, Valor: 45000 },
    { name: "Classe C", Qtd: 150, Valor: 19500 }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Painel do Estoque"
        description="Gestão de inventário, giro, cobertura de compras e controle absoluto de saldos de produtos."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Estoque", href: "/estoque/dashboard" },
          { label: "Painel" }
        ]}
        pageKey="estoque-dashboard"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={loadData}
            className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
          >
            <RefreshCcw className="h-4 w-4" />
          </Button>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      <FinancialInsightPanel insights={insights} />

      <FinancialChartCard title="Análise da Curva ABC de Estoque" description="Distribuição física de valor patrimonial acumulado por classe de mercadoria.">
        <ResponsiveContainer width="100%" height={260}>
          <BarChart data={chartData} margin={{ top: 10, right: 10, left: 10, bottom: 0 }}>
            <CartesianGrid strokeDasharray="3 3" vertical={false} strokeOpacity={0.1} />
            <XAxis dataKey="name" strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <YAxis tickFormatter={(v) => `R$ ${v}`} strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <RechartsTooltip formatter={(v: any) => [formatBRL(v * 100), ""]} />
            <Legend verticalAlign="top" height={36} iconType="circle" />
            <Bar dataKey="Valor" fill="#06b6d4" radius={[6, 6, 0, 0]} maxBarSize={45} />
          </BarChart>
        </ResponsiveContainer>
      </FinancialChartCard>

      <FinancialFilters onChange={setFilterState} />
    </FinancialPageLayout>
  );
}
