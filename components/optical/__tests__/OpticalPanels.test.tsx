import React from "react";
import { describe, it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import { OpticalFrameTechnicalPanel } from "@/features/registry/entities/produtos/components/OpticalFrameTechnicalPanel";
import { OpticalLensTechnicalPanel } from "../OpticalLensTechnicalPanel";
import type { ProdutoOpticoArmacao, ProdutoOpticoLente } from "@/features/registry/entities/produtos/types";

describe("Optical Technical Panels (Etapa 3 - ISO Boxing & Lens)", () => {
  describe("OpticalFrameTechnicalPanel", () => {
    it("Cenário Frame Completo: renderiza todas as cotas e medidas em mm", () => {
      const fullFrame: ProdutoOpticoArmacao = {
        frontal: "54",
        medidaB: "38",
        ponte: "18",
        ed: "58",
        haste: "140",
        material: "Acetato",
        cor: "Tartaruga / Havana",
        formato: "Retangular",
        genero: "Unissex",
        codigoFabricante: "RB-5154"
      };

      render(<OpticalFrameTechnicalPanel data={fullFrame} />);

      // Labels canônicos
      expect(screen.getByText(/A — Aro \(Largura\)/i)).toBeInTheDocument();
      expect(screen.getByText(/B — Altura/i)).toBeInTheDocument();
      expect(screen.getByText(/DBL — Ponte/i)).toBeInTheDocument();
      expect(screen.getByText(/ED — Diagonal Efetiva/i)).toBeInTheDocument();
      expect(screen.getByText(/^Haste$/i)).toBeInTheDocument();

      // Valores com unidade mm
      expect(screen.getByText("54 mm")).toBeInTheDocument();
      expect(screen.getByText("38 mm")).toBeInTheDocument();
      expect(screen.getByText("18 mm")).toBeInTheDocument();
      expect(screen.getByText("58 mm")).toBeInTheDocument();
      expect(screen.getByText("140 mm")).toBeInTheDocument();

      // SVG com acessibilidade
      const svg = screen.getByRole("img", { name: /Diagrama técnico ilustrativo/i });
      expect(svg).toBeInTheDocument();

      // Atributos complementares
      expect(screen.getAllByText("Acetato").length).toBeGreaterThanOrEqual(1);
      expect(screen.getByText("Tartaruga / Havana")).toBeInTheDocument();
      expect(screen.getAllByText("RB-5154").length).toBeGreaterThanOrEqual(1);
    });

    it("Cenário Frame Parcial: campos nulos exibem 'Não informado' e NUNCA '0 mm'", () => {
      const partialFrame: ProdutoOpticoArmacao = {
        frontal: "52",
        medidaB: undefined,
        ponte: "16",
        ed: undefined,
        haste: "135"
      };

      render(<OpticalFrameTechnicalPanel data={partialFrame} />);

      expect(screen.getByText("52 mm")).toBeInTheDocument();
      expect(screen.getByText("16 mm")).toBeInTheDocument();
      expect(screen.getByText("135 mm")).toBeInTheDocument();

      // Medidas ausentes devem exibir "Não informado"
      const missingLabels = screen.getAllByText("Não informado");
      expect(missingLabels.length).toBeGreaterThanOrEqual(2);

      // Garantir que 0 mm não é inventado
      expect(screen.queryByText("0 mm")).not.toBeInTheDocument();
      expect(screen.queryByText("0mm")).not.toBeInTheDocument();
    });

    it("Cenário Frame Ausente / Null: exibe empty state elegante", () => {
      render(<OpticalFrameTechnicalPanel data={null} />);
      expect(
        screen.getByText(/Especificação técnica de armação não cadastrada/i)
      ).toBeInTheDocument();
    });
  });

  describe("OpticalLensTechnicalPanel", () => {
    it("Renderiza painel próprio de Lente sem elementos do desenho boxing de armação", () => {
      const lensData: ProdutoOpticoLente = {
        fabricante: "Essilor",
        linha: "Varilux Comfort Max",
        tipoLente: "multifocal",
        indice: "1.67",
        material: "Policarbonato",
        antirreflexo: true,
        luzAzul: true,
        fotossensivel: false,
        polarizada: null,
        garantiaMeses: 24,
        laboratorio: "Laboratório Central"
      };

      render(<OpticalLensTechnicalPanel data={lensData} />);

      // Não deve renderizar diagrama SVG de armação
      expect(screen.queryByRole("img", { name: /Diagrama técnico ilustrativo/i })).not.toBeInTheDocument();
      expect(screen.queryByText(/DBL — Ponte/i)).not.toBeInTheDocument();

      // Atributos de Lente
      expect(screen.getByText("Essilor")).toBeInTheDocument();
      expect(screen.getByText("Varilux Comfort Max")).toBeInTheDocument();
      expect(screen.getByText("1.67")).toBeInTheDocument();
      expect(screen.getByText("Policarbonato")).toBeInTheDocument();
      expect(screen.getByText("24 meses")).toBeInTheDocument();

      // Tratamentos
      expect(screen.getAllByText("Sim").length).toBe(2); // AR e Luz Azul
      expect(screen.getByText("Não")).toBeInTheDocument(); // Fotossensível
      expect(screen.getByText("Não informado")).toBeInTheDocument(); // Polarizada (null)
    });
  });
});
