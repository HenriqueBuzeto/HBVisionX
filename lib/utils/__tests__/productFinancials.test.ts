import { describe, it, expect } from "vitest";
import {
  calculateProductFinancials,
  formatBrlCurrency,
  formatOrigemMercadoria,
  ORIGEM_MERCADORIA_MAP
} from "../productFinancials";

describe("Product Financials & Canonical Rules", () => {
  describe("1.1 Precificação Canônica - Cenários Obrigatórios", () => {
    it("CENÁRIO A: cost = null, price = 450 -> costLabel='Não informado', profit=null, margin=null, markup=null", () => {
      const result = calculateProductFinancials({ price: 450, cost: null });

      expect(result.costLabel).toBe("Não informado");
      expect(result.costFormatted).toBe("Não informado");
      expect(result.profit).toBeNull();
      expect(result.profitFormatted).toBe("—");
      expect(result.margin).toBeNull();
      expect(result.marginFormatted).toBe("—");
      expect(result.markup).toBeNull();
      expect(result.markupFormatted).toBe("—");
    });

    it("CENÁRIO A (undefined): cost = undefined, price = 450 -> treated same as null", () => {
      const result = calculateProductFinancials({ price: 450, cost: undefined });

      expect(result.costLabel).toBe("Não informado");
      expect(result.profit).toBeNull();
      expect(result.margin).toBeNull();
      expect(result.markup).toBeNull();
    });

    it("CENÁRIO B: cost = 0, price = 450 -> cost is real 0, formatted R$ 0,00, profit=450, margin=100%, markup=null (div by 0 safe)", () => {
      const result = calculateProductFinancials({ price: 450, cost: 0 });

      expect(result.costLabel).not.toBe("Não informado");
      expect(result.cost).toBe(0);
      expect(result.costFormatted).toMatch(/R\$\s*0,00/);
      expect(result.profit).toBe(450);
      expect(result.margin).toBe(100);
      expect(result.marginFormatted).toBe("100,0%");
      expect(result.markup).toBeNull();
      expect(result.markupFormatted).toBe("—");
    });

    it("CENÁRIO C: cost = 300, price = 450 -> profit = 150, margin = 33.333...%, markup = 50%", () => {
      const result = calculateProductFinancials({ price: 450, cost: 300 });

      expect(result.cost).toBe(300);
      expect(result.price).toBe(450);
      expect(result.profit).toBe(150);
      expect(result.profitFormatted).toMatch(/R\$\s*150,00/);
      
      // Margin = (150 / 450) * 100 = 33.333333333333336
      expect(result.margin).toBeCloseTo(33.3333, 3);
      expect(result.marginFormatted).toBe("33,3%");

      // Markup = (150 / 300) * 100 = 50
      expect(result.markup).toBe(50);
      expect(result.markupFormatted).toBe("50,0%");
    });
  });

  describe("1.4 Origem da Mercadoria Canônica", () => {
    it("Mapeia corretamente o código 0 para '0 - Nacional'", () => {
      expect(formatOrigemMercadoria("0")).toBe("0 — Nacional");
      expect(formatOrigemMercadoria(0)).toBe("0 — Nacional");
    });

    it("Mapeia corretamente código 1 para '1 - Estrangeira - Importação direta'", () => {
      expect(formatOrigemMercadoria(1)).toBe("1 — Estrangeira - Importação direta");
    });

    it("Retorna 'Não informada' se null ou undefined", () => {
      expect(formatOrigemMercadoria(null)).toBe("Não informada");
      expect(formatOrigemMercadoria(undefined)).toBe("Não informada");
    });

    it("Retorna fallback seguro para código desconhecido", () => {
      expect(formatOrigemMercadoria("99")).toBe("99 — Origem 99");
    });
  });

  describe("1.6 Segurança de Custos e Permissões", () => {
    it("Mascaramento seguro quando permissão canViewCost for false", () => {
      const result = calculateProductFinancials({ price: 450, cost: 300, canViewCost: false });

      expect(result.costFormatted).toBe("Sem permissão");
      expect(result.profitFormatted).toBe("Sem permissão");
      expect(result.marginFormatted).toBe("Sem permissão");
      expect(result.markupFormatted).toBe("Sem permissão");
      expect(result.profit).toBeNull();
      expect(result.margin).toBeNull();
      expect(result.markup).toBeNull();
    });
  });
});
