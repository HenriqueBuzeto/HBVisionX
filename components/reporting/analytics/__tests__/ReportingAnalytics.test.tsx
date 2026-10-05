import { describe, it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import React from "react";
import { KpiCard, KpiGrid } from "../KpiCard";
import { HorizontalBarRanking } from "../AnalyticsPanel";

describe("Reporting Design System — Executive BI & Analytics", () => {
  it("renders KpiCard with formatted value and delta indicator", () => {
    render(
      <KpiCard
        label="Faturamento Bruto"
        value="R$ 482.350,00"
        deltaPercent={12.4}
        deltaLabel="vs período ant."
        deltaDirection="positive"
        tooltip="Soma das vendas com status concluído"
      />
    );

    expect(screen.getByText("Faturamento Bruto")).toBeDefined();
    expect(screen.getByText("R$ 482.350,00")).toBeDefined();
    expect(screen.getByText("12.4%")).toBeDefined();
    expect(screen.getByText("vs período ant.")).toBeDefined();
  });

  it("masks sensitive metrics if canViewSensitive is false (RBAC)", () => {
    render(
      <KpiCard
        label="Margem Bruta"
        value="48.3%"
        isSensitive={true}
        canViewSensitive={false}
        tooltip="Requer permissão de custo"
      />
    );

    expect(screen.getByText("Margem Bruta")).toBeDefined();
    expect(screen.getByText("Sigiloso")).toBeDefined();
    expect(screen.queryByText("48.3%")).toBeNull();
  });

  it("inverts delta color for metrics where increase is negative (e.g. Cancelamentos/Inadimplência)", () => {
    const { container } = render(
      <KpiCard
        label="Cancelamentos"
        value="R$ 15.000,00"
        deltaPercent={8.5}
        deltaDirection="invert"
      />
    );

    const deltaEl = container.querySelector(".text-rose-600");
    expect(deltaEl).not.toBeNull();
  });

  it("renders HorizontalBarRanking with items and calculated shares for branches", () => {
    const items = [
      { key: "filial-centro", label: "Filial Centro", value: 300000, share: 60 },
      { key: "filial-shopping", label: "Filial Shopping", value: 200000, share: 40 }
    ];

    render(
      <HorizontalBarRanking
        items={items}
        maxRevenue={300000}
        formatCurrency={(v) => `R$ ${v.toLocaleString("pt-BR")}`}
      />
    );

    expect(screen.getByText("Filial Centro")).toBeDefined();
    expect(screen.getByText("Filial Shopping")).toBeDefined();
    expect(screen.getByText("60.0%")).toBeDefined();
    expect(screen.getByText("40.0%")).toBeDefined();
  });

  it("renders KpiGrid with 6 columns layout for executive cockpits", () => {
    const { container } = render(
      <KpiGrid columns={6}>
        <KpiCard label="Kpi 1" value="10" />
        <KpiCard label="Kpi 2" value="20" />
        <KpiCard label="Kpi 3" value="30" />
        <KpiCard label="Kpi 4" value="40" />
        <KpiCard label="Kpi 5" value="50" />
        <KpiCard label="Kpi 6" value="60" />
      </KpiGrid>
    );

    const gridEl = container.firstChild as HTMLElement;
    expect(gridEl.className).toContain("lg:grid-cols-6");
  });

  it("renders OS & Laboratory operational KPIs with negative delta for overdues", () => {
    const { container } = render(
      <KpiCard
        label="OS Atrasadas"
        value="12"
        deltaPercent={15}
        deltaDirection="invert"
        contextText="Prazo previsto excedido"
      />
    );

    expect(screen.getByText("OS Atrasadas")).toBeDefined();
    expect(screen.getByText("12")).toBeDefined();
    const deltaEl = container.querySelector(".text-rose-600");
    expect(deltaEl).not.toBeNull();
  });
});


