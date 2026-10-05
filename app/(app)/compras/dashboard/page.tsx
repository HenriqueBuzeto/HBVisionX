"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import { useRouter } from "next/navigation";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";

// Icons & Utils
import { RefreshCcw, ArrowRight } from "lucide-react";
import { FinancialInsight, FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend } from "recharts";
import { Button } from "@/components/ui/button";

export default function ComprasDashboardPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const loadData = () => {
    setLoading(true);
    setTimeout(() => {
      setLoading(false);
    }, 500);
  };

  useEffect(() => {
    loadData();
  }, [filterState]);

  // KPIs baseados na especificação 17.4
  const kpis: PurchaseKpi[] = useMemo(() => {
    return [
      {
        id: "valor_comprado",
        title: "Valor Comprado no Período",
        value: 124890.00,
        format: "currency",
        iconName: "dollar-sign",
        trend: "up",
        changeLabel: "+12% vs mês anterior",
        color: "default"
      },
      {
        id: "pedidos_aberto",
        title: "Pedidos em Aberto",
        value: 8,
        format: "number",
        iconName: "file-text",
        changeLabel: "Aguardando fornecedor",
        color: "blue",
        onClick: () => router.push("/compras/pedidos-compra?status=OPEN")
      },
      {
        id: "recebimentos_pendentes",
        title: "Recebimentos Pendentes",
        value: 5,
        format: "number",
        iconName: "package",
        changeLabel: "Carga em trânsito",
        color: "orange",
        onClick: () => router.push("/compras/recebimentos?status=PENDING")
      },
      {
        id: "conferencias_divergencias",
        title: "Com Divergências",
        value: 3,
        format: "number",
        iconName: "alert-triangle",
        changeLabel: "Exigem resolução",
        color: "rose",
        onClick: () => router.push("/compras/conferencias?status=DIVERGENT")
      },
      {
        id: "aguardando_aprovacao",
        title: "Aguardando Aprovação",
        value: 2,
        format: "number",
        iconName: "clock",
        changeLabel: "Alçada bloqueada",
        color: "orange",
        onClick: () => router.push("/compras/conferencias?status=PENDING_APPROVAL")
      },
      {
        id: "prontas_efetivacao",
        title: "Prontas para Efetivação",
        value: 4,
        format: "number",
        iconName: "check-circle-2",
        changeLabel: "Financeiro & Estoque",
        color: "emerald",
        onClick: () => router.push("/compras/conferencias?status=READY_TO_POST")
      },
      {
        id: "notas_conferencia",
        title: "Aguardando Conferência",
        value: 12,
        format: "number",
        iconName: "file-input",
        changeLabel: "Notas sem vínculo físico",
        color: "blue",
        onClick: () => router.push("/compras/importacao-xml")
      },
      {
        id: "custos_pendentes",
        title: "Custos Pendentes",
        value: 4,
        format: "number",
        iconName: "calculator",
        changeLabel: "Composição de custos",
        color: "orange",
        onClick: () => router.push("/compras/conferencias")
      },
      {
        id: "planos_pendentes",
        title: "Planos Financeiros Pendentes",
        value: 2,
        format: "number",
        iconName: "calendar",
        changeLabel: "Aprovação financeira",
        color: "orange",
        onClick: () => router.push("/compras/conferencias")
      }
    ];
  }, [router]);

  // Insights Operacionais
  const insights: FinancialInsight[] = useMemo(() => {
    return [
      {
        id: "divergencia_critica",
        type: "error",
        message: "Existem 3 notas fiscais divergentes aguardando sua resolução há mais de 48h.",
        actionLabel: "Resolver Agora",
        onAction: () => router.push("/compras/conferencias?status=DIVERGENT")
      },
      {
        id: "aprovacoes_pendentes",
        type: "warning",
        message: "2 conferências de alto valor aguardam aprovação final (Fase 4.5).",
        actionLabel: "Ver Aprovações",
        onAction: () => router.push("/compras/conferencias?status=PENDING_APPROVAL")
      }
    ];
  }, [router]);

  // Chart data (Orçamento vs Realizado de Compras)
  const chartData = [
    { name: "Mai", Previsto: 80000, Realizado: 75000 },
    { name: "Jun", Previsto: 85000, Realizado: 92000 },
    { name: "Jul", Previsto: 90000, Realizado: 88500 },
    { name: "Ago", Previsto: 95000, Realizado: 124890 }
  ];

  return (
    <PurchasePageLayout isLoading={loading}>
      <PurchasePageHeader
        title="Dashboard de Compras"
        description="Visão consolidada de pedidos, recebimentos físicos, divergências fiscais e projeção financeira."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Dashboard" }
        ]}
        actions={
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={loadData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button size="sm" onClick={() => router.push("/compras/pedidos-compra/novo")} className="h-9 rounded-full bg-orange-600 hover:bg-orange-700 text-white">
              Novo Pedido de Compra
            </Button>
          </div>
        }
      />

      <div className="space-y-6">
        <PurchaseFilters 
          onChange={setFilterState}
          options={{
            statuses: []
          }}
        />

        <FinancialInsightPanel insights={insights} />

        <div className="mt-6">
          <h3 className="font-medium mb-3">Indicadores Operacionais</h3>
          <PurchaseKpiGrid kpis={kpis} loading={loading} />
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div className="lg:col-span-2">
            <FinancialChartCard 
              title="Volume de Compras (Previsto vs Realizado)" 
              description="Evolução do volume financeiro das compras nos últimos meses."
            >
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={chartData} margin={{ top: 10, right: 10, left: 0, bottom: 0 }}>
                  <defs>
                    <linearGradient id="colorRealizado" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#f97316" stopOpacity={0.3}/>
                      <stop offset="95%" stopColor="#f97316" stopOpacity={0}/>
                    </linearGradient>
                    <linearGradient id="colorPrevisto" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#94a3b8" stopOpacity={0.3}/>
                      <stop offset="95%" stopColor="#94a3b8" stopOpacity={0}/>
                    </linearGradient>
                  </defs>
                  <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="hsl(var(--border))" />
                  <XAxis 
                    dataKey="name" 
                    axisLine={false} 
                    tickLine={false} 
                    tick={{ fill: 'hsl(var(--muted-foreground))', fontSize: 12 }} 
                    dy={10}
                  />
                  <YAxis 
                    axisLine={false} 
                    tickLine={false} 
                    tick={{ fill: 'hsl(var(--muted-foreground))', fontSize: 12 }}
                    tickFormatter={(value) => `R$ ${value / 1000}k`}
                  />
                  <RechartsTooltip 
                    contentStyle={{ borderRadius: '8px', border: '1px solid hsl(var(--border))', backgroundColor: 'hsl(var(--card))', color: 'hsl(var(--foreground))' }}
                    itemStyle={{ color: 'hsl(var(--foreground))' }}
                    formatter={(value: any) => [`R$ ${Number(value).toLocaleString('pt-BR')}`, undefined]}
                  />
                  <Legend iconType="circle" wrapperStyle={{ fontSize: '12px', paddingTop: '20px' }} />
                  <Area type="monotone" dataKey="Previsto" stroke="#94a3b8" strokeWidth={2} fillOpacity={1} fill="url(#colorPrevisto)" />
                  <Area type="monotone" dataKey="Realizado" stroke="#f97316" strokeWidth={2} fillOpacity={1} fill="url(#colorRealizado)" />
                </AreaChart>
              </ResponsiveContainer>
            </FinancialChartCard>
          </div>
          
          <div className="space-y-6">
            {/* Bloco de atalhos rápidos e compras recentes */}
            <div className="bg-card border rounded-2xl p-5 shadow-sm">
              <h3 className="font-bold text-sm mb-4">Acesso Rápido</h3>
              <div className="space-y-2">
                <Button variant="outline" className="w-full justify-between hover:bg-muted" onClick={() => router.push("/compras/importacao-xml")}>
                  <div className="flex items-center gap-2">
                    <LucideIcons.Upload className="w-4 h-4 text-muted-foreground" />
                    <span>Importar XML de NF-e</span>
                  </div>
                  <ArrowRight className="w-4 h-4 text-muted-foreground" />
                </Button>
                <Button variant="outline" className="w-full justify-between hover:bg-muted" onClick={() => router.push("/compras/recebimentos/novo")}>
                  <div className="flex items-center gap-2">
                    <LucideIcons.ScanBarcode className="w-4 h-4 text-muted-foreground" />
                    <span>Novo Recebimento Físico</span>
                  </div>
                  <ArrowRight className="w-4 h-4 text-muted-foreground" />
                </Button>
              </div>
            </div>

            <div className="bg-card border rounded-2xl p-5 shadow-sm">
              <div className="flex items-center justify-between mb-4">
                <h3 className="font-bold text-sm">Fornecedores Frequentes</h3>
                <Button variant="link" size="sm" className="h-auto p-0 text-orange-600" onClick={() => router.push("/compras/fornecedores")}>Ver Todos</Button>
              </div>
              <div className="space-y-4">
                {[
                  { name: "Luxottica Brasil", vol: "R$ 45.2k", perc: "32%" },
                  { name: "Essilor Amazônia", vol: "R$ 28.5k", perc: "20%" },
                  { name: "Safilo Group", vol: "R$ 15.1k", perc: "11%" }
                ].map((f, i) => (
                  <div key={i} className="flex items-center justify-between border-b last:border-0 pb-3 last:pb-0">
                    <div>
                      <p className="font-medium text-sm">{f.name}</p>
                      <p className="text-xs text-muted-foreground">Volume de compras</p>
                    </div>
                    <div className="text-right">
                      <p className="font-bold text-sm">{f.vol}</p>
                      <p className="text-xs text-muted-foreground">{f.perc} do share</p>
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
      </div>
    </PurchasePageLayout>
  );
}
import * as LucideIcons from "lucide-react";
