import { describe, it, expect } from "vitest";
import React from "react";
import { render, screen } from "@testing-library/react";
import { OSEnvelopePrint, formatDiopter, formatAxis, formatAddition, formatMeasure } from "../OSEnvelopePrint";
import { OSWorkbenchPrint } from "../OSWorkbenchPrint";
import { Code128Barcode } from "../Code128Barcode";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

describe("TSK-02 — Formatação Óptica e Utilitários de Dioptria", () => {
  it("deve formatar corretamente dioptrias positivas com sinal explícito '+'", () => {
    expect(formatDiopter(2.5)).toBe("+2.50");
    expect(formatDiopter(0.75)).toBe("+0.75");
  });

  it("deve formatar corretamente dioptrias negativas com sinal explícito '-'", () => {
    expect(formatDiopter(-1.25)).toBe("-1.25");
    expect(formatDiopter(-0.5)).toBe("-0.50");
  });

  it("deve formatar zero ou nulo como neutro 0.00", () => {
    expect(formatDiopter(0)).toBe("0.00");
    expect(formatDiopter(null)).toBe("0.00");
    expect(formatDiopter(undefined)).toBe("0.00");
  });

  it("deve formatar eixos angulares em graus (°)", () => {
    expect(formatAxis(180)).toBe("180°");
    expect(formatAxis(90)).toBe("90°");
    expect(formatAxis(null)).toBe("—");
  });

  it("deve formatar adições com sinal explícito '+' e omitir quando zero", () => {
    expect(formatAddition(2.0)).toBe("+2.00");
    expect(formatAddition(0)).toBe("—");
    expect(formatAddition(null)).toBe("—");
  });

  it("deve formatar medidas de montagem (DNP e altura) com unidade milimétrica (mm)", () => {
    expect(formatMeasure(31.5)).toBe("31.5 mm");
    expect(formatMeasure(null)).toBe("—");
  });
});

describe("TSK-02 — Componente Code 128 Barcode", () => {
  it("deve renderizar o SVG nativo com padrão de barras e sem falhas de carregamento de fontes", () => {
    const { container } = render(<Code128Barcode value="OS-994821" />);
    const svg = container.querySelector("svg");
    expect(svg).toBeInTheDocument();
    expect(container.querySelectorAll("rect").length).toBeGreaterThan(10);
    expect(screen.getByText("OS-994821")).toBeInTheDocument();
  });
});

describe("TSK-02 — Componente OSEnvelopePrint (Envelope de Laboratório)", () => {
  const mockOs: OpticalServiceOrderDetail = {
    id: "a0000000-0000-0000-0000-000000000001",
    branchId: "a0000000-9999-4444-8888-000000000011",
    orderNumber: "OS-882194",
    status: "READY_FOR_LAB",
    operationalGroup: "LABORATORY",
    isOverdue: false,
    hasOpenIssue: false,
    customer: {
      id: "cust-1",
      name: "Carlos Alberto de Nóbrega",
      document: "123.456.789-00",
    },
    seller: {
      id: "sell-1",
      name: "Ana Consultora",
    },
    grossAmount: 1200.0,
    discountAmount: 100.0,
    netAmount: 1100.0,
    commercialSnapshotVersion: 1,
    prescription: {
      prescriberName: "Dr. Roberto Oftalmo",
      prescriberRegistration: "CRM-SP 99887",
      rightEye: {
        sphere: 2.25,
        cylinder: -1.0,
        axis: 95,
        addition: 1.75,
      },
      leftEye: {
        sphere: -0.5,
        cylinder: -0.75,
        axis: 180,
        addition: 1.75,
      },
    },
    measurements: {
      dnpRight: 31.0,
      dnpLeft: 30.5,
      rightHeight: 18.0,
      leftHeight: 18.0,
    },
    frame: {
      source: "CATALOG",
      brand: "Ray-Ban",
      model: "Clubmaster RB5154",
      color: "Tartaruga / Dourado",
      measureA: 51,
      dbl: 21,
      templeLength: 145,
    },
    lenses: [
      {
        eye: "RIGHT",
        manufacturer: "Essilor",
        line: "Varilux",
        design: "Comfort Max",
        treatment: "Crizal Rock",
        refractiveIndex: "1.60",
        photochromic: false,
        polarized: false,
      },
      {
        eye: "LEFT",
        manufacturer: "Essilor",
        line: "Varilux",
        design: "Comfort Max",
        treatment: "Crizal Rock",
        refractiveIndex: "1.60",
        photochromic: false,
        polarized: false,
      },
    ],
    items: [],
    inspections: [],
    remakes: [],
    timeline: [],
    version: 1,
    availableActions: ["SEND_TO_LAB"],
  };

  it("deve renderizar identificação da OS, cliente, médico e grade dióptrica completa sem dados financeiros de margem/custo", () => {
    const { container } = render(<OSEnvelopePrint os={mockOs} />);
    expect(screen.getByText(/ENVELOPE DE LABORATÓRIO/i)).toBeInTheDocument();
    expect(screen.getByText(/OS #OS-882194/i)).toBeInTheDocument();
    expect(screen.getByText("Carlos Alberto de Nóbrega")).toBeInTheDocument();
    expect(screen.getByText(/Dr\. Roberto Oftalmo/i)).toBeInTheDocument();

    // Dioptrias OD
    expect(screen.getByText("+2.25")).toBeInTheDocument();
    expect(screen.getByText("-1.00")).toBeInTheDocument();
    expect(screen.getByText("95°")).toBeInTheDocument();

    // Dioptrias OE
    expect(screen.getByText("-0.50")).toBeInTheDocument();
    expect(screen.getByText("-0.75")).toBeInTheDocument();
    expect(screen.getByText("180°")).toBeInTheDocument();

    // Medidas de centralização
    expect(screen.getByText("31.0 mm")).toBeInTheDocument();
    expect(screen.getByText("30.5 mm")).toBeInTheDocument();

    // NUNCA deve expor valores financeiros na impressão de envelope de laboratório
    expect(container.textContent).not.toContain("R$ 1.100,00");
    expect(container.textContent).not.toContain("R$ 1.200,00");
  });

  it("deve renderizar Ficha Técnica de Bancada com checklist e destaque de conferência", () => {
    const { container } = render(<OSWorkbenchPrint os={mockOs} />);
    expect(screen.getByText(/FICHA TÉCNICA DE BANCADA/i)).toBeInTheDocument();
    expect(screen.getByText(/PARÂMETROS DIÓPTRICOS & CENTRALIZAÇÃO PUPILAR/i)).toBeInTheDocument();
    expect(screen.getByText(/Checklist de Bancada/i)).toBeInTheDocument();
    expect(screen.getByText(/Ray-Ban Clubmaster RB5154/i)).toBeInTheDocument();
  });
});
