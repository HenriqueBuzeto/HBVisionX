"use client";

import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  LabelList,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { ChartCard } from "@/features/dashboard/components/ChartCard";
import type { DashboardPayload } from "@/features/dashboard/types";
import type { ReactNode } from "react";

const nfPercent = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 2 });
const nfInt = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 0 });
const nfCurrency = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL", maximumFractionDigits: 2 });
const nfCurrencyCompact = new Intl.NumberFormat("pt-BR", {
  style: "currency",
  currency: "BRL",
  notation: "compact",
  maximumFractionDigits: 1
});

function fmtPercent(v: unknown) {
  if (typeof v !== "number" || Number.isNaN(v)) return "";
  return `${nfPercent.format(v)}%`;
}

function fmtInt(v: unknown) {
  if (typeof v !== "number" || Number.isNaN(v)) return "";
  return nfInt.format(v);
}

function fmtMoney(v: unknown) {
  if (typeof v !== "number" || Number.isNaN(v)) return "";
  return nfCurrency.format(v);
}

function fmtMoneyCompact(v: unknown) {
  if (typeof v !== "number" || Number.isNaN(v)) return "";
  return nfCurrencyCompact.format(v);
}

function SalesEvolutionActiveDot(props: any) {
  const { cx, cy, value, stroke } = props ?? {};
  if (typeof cx !== "number" || typeof cy !== "number") return null;
  if (typeof value !== "number" || Number.isNaN(value)) return null;

  const label = fmtMoneyCompact(value);
  const textX = cx;
  const textY = cy - 12;

  return (
    <g>
      <circle cx={cx} cy={cy} r={5} fill={stroke ?? "currentColor"} stroke="white" strokeWidth={2} />
      <text
        x={textX}
        y={textY}
        textAnchor="middle"
        dominantBaseline="central"
        fontSize={11}
        fontWeight={700}
        fill={stroke ?? "currentColor"}
      >
        {label}
      </text>
    </g>
  );
}

export function DashboardChartsSection({
  data,
  chartColors,
  isDark,
  sideCard
}: {
  data: DashboardPayload;
  chartColors: string[];
  isDark: boolean;
  sideCard?: ReactNode;
}) {
  const tooltipContentStyle = {
    borderRadius: "12px",
    border: isDark ? "1px solid rgb(255 255 255 / 0.08)" : "1px solid rgb(0 0 0 / 0.06)",
    boxShadow: isDark ? "0 12px 30px -10px rgba(0,0,0,0.5)" : "0 10px 30px -10px rgba(0,0,0,0.1)",
    padding: "12px 16px",
    fontSize: "13px",
    backgroundColor: isDark ? "hsl(216, 20%, 12%)" : "white",
    color: isDark ? "hsl(216, 33%, 97%)" : "inherit"
  } as const;

  return (
    <section className="grid gap-5 lg:grid-cols-3">
      <ChartCard title="Mix de pagamento" subtitle="Distribuição percentual" index={0}>
        <div className="h-56 w-full flex-1">
          <ResponsiveContainer width="100%" height="100%">
            <PieChart>
              <Pie data={data.paymentMix ?? []} dataKey="value" nameKey="label" innerRadius={48} outerRadius={72}>
                {(data.paymentMix ?? []).map((_, idx) => (
                  <Cell key={idx} fill={chartColors[idx % chartColors.length]} />
                ))}
              </Pie>
              <Tooltip
                formatter={(v) => fmtPercent(v)}
                contentStyle={tooltipContentStyle}
              />
              <Legend
                formatter={(value, entry: any) => {
                  const pct = entry?.payload?.value;
                  return typeof pct === "number" ? `${value} (${fmtPercent(pct)})` : String(value);
                }}
              />
            </PieChart>
          </ResponsiveContainer>
        </div>
      </ChartCard>

      <ChartCard title="Top categorias" subtitle="Vendas por categoria" index={1}>
        <div className="h-56 w-full flex-1">
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={data.topCategories ?? []}>
              <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
              <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
              <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} tickFormatter={(v) => fmtInt(v)} />
              <Tooltip
                formatter={(v) => fmtInt(v)}
                contentStyle={tooltipContentStyle}
              />
              <Bar dataKey="value" radius={[8, 8, 0, 0]} fill={chartColors[0]}>
                <LabelList dataKey="value" position="top" formatter={(v: any) => fmtInt(v)} fontSize={11} />
              </Bar>
            </BarChart>
          </ResponsiveContainer>
        </div>
      </ChartCard>

      <ChartCard title="Evolução de vendas" subtitle={data.greeting ?? ''} index={2}>
        <div className="h-56 w-full flex-1">
          <ResponsiveContainer width="100%" height="100%">
            <AreaChart data={data.salesEvolution ?? []}>
              <defs>
                <linearGradient id="salesGradient" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor={chartColors[0]} stopOpacity={isDark ? 0.4 : 0.35} />
                  <stop offset="95%" stopColor={chartColors[0]} stopOpacity={0} />
                </linearGradient>
              </defs>
              <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
              <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
              <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} tickFormatter={(v) => fmtMoneyCompact(v)} />
              <Tooltip
                formatter={(v) => fmtMoney(v)}
                labelFormatter={(label) => `Dia ${label}`}
                contentStyle={tooltipContentStyle}
              />
              <Area
                type="monotone"
                dataKey="value"
                stroke={chartColors[0]}
                fill="url(#salesGradient)"
                strokeWidth={2.5}
              />
              <Line
                type="monotone"
                dataKey="value"
                stroke={chartColors[0]}
                strokeWidth={2}
                dot={{ r: 3, strokeWidth: 0 }}
                activeDot={<SalesEvolutionActiveDot />}
              />
            </AreaChart>
          </ResponsiveContainer>
        </div>
      </ChartCard>

      <div className="lg:col-span-1">
        <ChartCard title="Comparativo mensal" subtitle="Atual vs período anterior" index={3}>
          <div className="min-h-[224px] flex-1">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={data.monthlyComparison ?? []}>
                <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
                <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} tickFormatter={(v) => fmtMoneyCompact(v)} />
                <Tooltip
                  formatter={(v) => fmtMoney(v)}
                  contentStyle={tooltipContentStyle}
                />
                <Legend />
                <Line
                  type="monotone"
                  dataKey="value"
                  name="Atual"
                  stroke={chartColors[0]}
                  strokeWidth={2}
                  dot={{ r: 3, strokeWidth: 0 }}
                  activeDot={{ r: 5 }}
                >
                  <LabelList dataKey="value" position="top" formatter={(v: any) => fmtMoneyCompact(v)} fontSize={11} />
                </Line>
                <Line
                  type="monotone"
                  dataKey="value2"
                  name="Anterior"
                  stroke={isDark ? "#94a3b8" : "#94a3b8"}
                  strokeWidth={1.5}
                  strokeDasharray="4 4"
                  dot={false}
                />
              </LineChart>
            </ResponsiveContainer>
          </div>
        </ChartCard>
      </div>

      {sideCard ? <div className="lg:col-span-2">{sideCard}</div> : null}
    </section>
  );
}
