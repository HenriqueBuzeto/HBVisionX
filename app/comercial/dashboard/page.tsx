"use client";

import { useEffect, useState } from "react";
import { formatCurrency } from "@/lib/utils";

interface DashboardData {
  period: {
    from: string;
    to: string;
  };
  summary: {
    totalSales: number;
    totalRevenue: number;
    totalDiscount: number;
    netRevenue: number;
    averageTicket: number;
    totalCommission: number;
    pendingCommission: number;
    paidCommission: number;
  };
  goals: {
    totalGoalAmount: number;
    overallGoalAchievedPercent: number;
  };
  topSellers: Array<{
    sellerProfileId: string;
    salesCount: number;
    totalRevenue: number;
    totalDiscount: number;
    netRevenue: number;
    averageTicket: number;
    sellerName: string;
    sellerEmail: string;
    goalAmount: number;
    goalAchievedPercent: number;
  }>;
}

export default function CommercialDashboard() {
  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    async function fetchDashboard() {
      try {
        const res = await fetch("/api/commercial/dashboard");
        if (!res.ok) throw new Error("Falha ao carregar dashboard");
        const payload = await res.json();
        setData(payload);
      } catch (err) {
        setError(err instanceof Error ? err.message : "Erro desconhecido");
      } finally {
        setLoading(false);
      }
    }

    fetchDashboard();
  }, []);

  if (loading) {
    return (
      <div className="flex h-screen items-center justify-center">
        <div className="text-lg">Carregando dashboard...</div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex h-screen items-center justify-center">
        <div className="text-red-500">{error}</div>
      </div>
    );
  }

  if (!data) {
    return null;
  }

  return (
    <div className="p-6">
      <h1 className="mb-6 text-2xl font-bold">Dashboard Comercial</h1>

      {/* Period Selector */}
      <div className="mb-6 rounded-lg bg-white p-4 shadow-sm">
        <div className="text-sm text-gray-500">
          Período: {new Date(data.period.from).toLocaleDateString("pt-BR")} a{" "}
          {new Date(data.period.to).toLocaleDateString("pt-BR")}
        </div>
      </div>

      {/* Summary Cards */}
      <div className="mb-6 grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        <MetricCard
          label="Vendas"
          value={data.summary.totalSales.toString()}
          accent="text-blue-600"
        />
        <MetricCard
          label="Faturamento Líquido"
          value={formatCurrency(data.summary.netRevenue)}
          accent="text-green-600"
        />
        <MetricCard
          label="Ticket Médio"
          value={formatCurrency(data.summary.averageTicket)}
          accent="text-purple-600"
        />
        <MetricCard
          label="Desconto Concedido"
          value={formatCurrency(data.summary.totalDiscount)}
          accent="text-orange-600"
        />
        <MetricCard
          label="Comissão Prevista"
          value={formatCurrency(data.summary.pendingCommission)}
          accent="text-yellow-600"
        />
        <MetricCard
          label="Comissão Paga"
          value={formatCurrency(data.summary.paidCommission)}
          accent="text-emerald-600"
        />
        <MetricCard
          label="Meta Total"
          value={formatCurrency(data.goals.totalGoalAmount)}
          accent="text-indigo-600"
        />
        <MetricCard
          label="Meta Atingida"
          value={`${data.goals.overallGoalAchievedPercent.toFixed(1)}%`}
          accent={data.goals.overallGoalAchievedPercent >= 100 ? "text-green-600" : "text-red-600"}
        />
      </div>

      {/* Top Sellers */}
      <div className="rounded-lg bg-white p-6 shadow-sm">
        <h2 className="mb-4 text-lg font-semibold">Top Vendedores</h2>
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b">
                <th className="px-4 py-2 text-left">Vendedor</th>
                <th className="px-4 py-2 text-right">Vendas</th>
                <th className="px-4 py-2 text-right">Faturamento</th>
                <th className="px-4 py-2 text-right">Desconto</th>
                <th className="px-4 py-2 text-right">Líquido</th>
                <th className="px-4 py-2 text-right">Ticket Médio</th>
                <th className="px-4 py-2 text-right">Meta</th>
                <th className="px-4 py-2 text-right">% Meta</th>
              </tr>
            </thead>
            <tbody>
              {data.topSellers.map((seller) => (
                <tr key={seller.sellerProfileId} className="border-b">
                  <td className="px-4 py-2">
                    <div>
                      <div className="font-medium">{seller.sellerName}</div>
                      <div className="text-xs text-gray-500">{seller.sellerEmail}</div>
                    </div>
                  </td>
                  <td className="px-4 py-2 text-right">{seller.salesCount}</td>
                  <td className="px-4 py-2 text-right">{formatCurrency(seller.totalRevenue)}</td>
                  <td className="px-4 py-2 text-right text-orange-600">
                    {formatCurrency(seller.totalDiscount)}
                  </td>
                  <td className="px-4 py-2 text-right font-medium">
                    {formatCurrency(seller.netRevenue)}
                  </td>
                  <td className="px-4 py-2 text-right">{formatCurrency(seller.averageTicket)}</td>
                  <td className="px-4 py-2 text-right">{formatCurrency(seller.goalAmount)}</td>
                  <td className="px-4 py-2 text-right">
                    <span
                      className={
                        seller.goalAchievedPercent >= 100
                          ? "text-green-600"
                          : "text-red-600"
                      }
                    >
                      {seller.goalAchievedPercent.toFixed(1)}%
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

function MetricCard({ label, value, accent }: { label: string; value: string; accent: string }) {
  return (
    <div className="rounded-lg bg-white p-4 shadow-sm">
      <div className="text-xs font-medium uppercase tracking-wide text-gray-500">
        {label}
      </div>
      <div className={`mt-2 text-2xl font-bold ${accent}`}>{value}</div>
    </div>
  );
}
