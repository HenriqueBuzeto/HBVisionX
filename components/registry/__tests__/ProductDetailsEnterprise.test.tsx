import React from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import ProdutoDetalhesPage from "@/app/(app)/cadastros/produtos/[id]/page";
import * as masterDataApi from "@/services/masterDataApi";

// Mock do next/navigation
vi.mock("next/navigation", () => ({
  useParams: () => ({ id: "prod-enterprise-1" }),
  useRouter: () => ({
    push: vi.fn(),
    back: vi.fn()
  })
}));

// Mock do SecurityProvider
vi.mock("@/components/providers/SecurityProvider", () => ({
  useSecurity: () => ({
    isLoaded: true,
    isLoading: false,
    error: null,
    isTenantDirector: true,
    user: { id: "usr-admin", name: "Admin" },
    can: () => true,
    cannot: () => false,
    branches: []
  }),
  usePermissions: () => ({
    can: () => true,
    isLoaded: true,
    isTenantDirector: true
  })
}));

describe("FASE 4 — Product Details Enterprise Integration & Redesign", () => {
  const mockProductData: any = {
    id: "prod-enterprise-1",
    nome: "Ray-Ban RB3300 — Preto — 55",
    sku: "2461",
    status: "active",
    tipo: "produto",
    categoriaOptica: "armacao",
    version: 4,
    marca: "Ray-Ban",
    marcaId: "brand-rb-1",
    modelo: "RB3300",
    categoria: "Solar",
    categoriaId: "cat-solar-1",
    taxonomiaBreadcrumb: "Óculos > Armações > Solar",
    colecao: "Icons 2026",
    colecaoId: "col-1",
    barcodes: [],
    precoCustos: {
      precoVenda: 750,
      custo: null // Custo null deve ser "Não informado", sem virar 0
    },
    fiscal: {
      ncm: "90031100",
      cest: "2805900",
      cfopPadrao: "5.102",
      cfopSaidaInterna: "5.102",
      originCode: 0,
      origemProduto: "0",
      taxUnit: "UN"
    },
    estoque: {
      controlaEstoque: true,
      estoqueAtual: 10,
      reservado: 2,
      disponivel: 8,
      balancesByBranch: [
        {
          branchId: "branch-1",
          branchName: "Matriz Centro",
          physicalQuantity: 10,
          reservedQuantity: 2,
          availableQuantity: 8,
          averageCost: 320
        }
      ]
    },
    opticoArmacao: {
      frontal: "55",
      ponte: "17",
      haste: "140",
      medidaB: "38",
      ed: "58",
      cor: "Preto",
      formato: "Retangular",
      genero: "Unissex",
      codigoFabricante: "RB3300 001/55",
      materials: [
        { id: "mat-1", name: "Acetato", isActive: true },
        { id: "mat-2", name: "Metal", isActive: true }
      ]
    },
    fornecedores: [],
    midia: {
      galeriaUrls: [],
      arquivosTecnicos: []
    }
  };

  beforeEach(() => {
    vi.restoreAllMocks();
    global.fetch = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/api/cadastros/produtos/prod-enterprise-1")) {
        return Promise.resolve({
          ok: true,
          json: async () => ({
            id: "prod-enterprise-1",
            version: 4,
            status: "active",
            createdAt: "2026-09-30T10:00:00Z",
            updatedAt: "2026-09-30T10:00:00Z",
            audit: [],
            attachments: [],
            data: mockProductData
          })
        });
      }
      if (url.includes("/api/cadastros/marcas")) {
        return Promise.resolve({
          ok: true,
          json: async () => [
            { id: "brand-rb-1", name: "Ray-Ban", active: true },
            { id: "brand-vog-2", name: "Vogue", active: true }
          ]
        });
      }
      if (url.includes("/api/cadastros/modelos")) {
        return Promise.resolve({
          ok: true,
          json: async () => [
            { id: "mod-1", name: "RB3300", brandId: "brand-rb-1", active: true }
          ]
        });
      }
      return Promise.resolve({
        ok: true,
        json: async () => ({ success: true, items: [] })
      });
    });
  });

  it("1. SKU ≠ Barcode: quando barcodes = [], exibe SKU '2461' e GTIN 'Nenhum código cadastrado'", async () => {
    render(<ProdutoDetalhesPage />);

    await waitFor(() => {
      expect(screen.getAllByText("Ray-Ban RB3300 — Preto — 55").length).toBeGreaterThanOrEqual(1);
    });

    // Header compacto e Identificadores
    expect(screen.getAllByText("2461").length).toBeGreaterThanOrEqual(1);
    expect(screen.getByText("Nenhum")).toBeInTheDocument();

    // Aba Geral / Identificadores
    expect(screen.getByText("Nenhum código cadastrado")).toBeInTheDocument();
  });

  it("2. Cost Null: custo null exibe 'Não informado' e margem '—' sem converter para 0", async () => {
    render(<ProdutoDetalhesPage />);

    await waitFor(() => {
      expect(screen.getAllByText("Ray-Ban RB3300 — Preto — 55").length).toBeGreaterThanOrEqual(1);
    });

    // Clica na aba Comercial
    const tabComercial = screen.getByRole("tab", { name: /Comercial/i });
    fireEvent.click(tabComercial);

    await waitFor(() => {
      expect(screen.getAllByText("Não informado").length).toBeGreaterThanOrEqual(1);
      // Margem e markup devem ser traços "—"
      expect(screen.getAllByText("—").length).toBeGreaterThanOrEqual(1);
    });
  });

  it("3. SectionEditDrawer: abrir edição geral não desmonta a página e exibe modal dirty state se cancelado com alteração", async () => {
    render(<ProdutoDetalhesPage />);

    await waitFor(() => {
      expect(screen.getAllByText("Ray-Ban RB3300 — Preto — 55").length).toBeGreaterThanOrEqual(1);
    });

    // Botão Editar (abre modo de edição inline nos campos)
    const editBtn = screen.getByRole("button", { name: /^Editar$/i });
    fireEvent.click(editBtn);

    // O modo de edição deve estar ativo
    await waitFor(() => {
      expect(screen.getByText("Modo Edição Ativo")).toBeInTheDocument();
    });

    // Altera o nome do produto via input
    const nameInput = screen.getByDisplayValue("Ray-Ban RB3300 — Preto — 55");
    fireEvent.change(nameInput, { target: { value: "Ray-Ban RB3300 Modificado" } });

    // Clica no botão Descartar
    const discardBtn = screen.getByRole("button", { name: /^Descartar$/i });
    fireEvent.click(discardBtn);

    // Deve exibir modal de dirty state com alterações não salvas detectadas
    await waitFor(() => {
      expect(screen.getByText(/Alterações não salvas detectadas/i)).toBeInTheDocument();
    });

    // Clica em "Continuar editando"
    const continueBtn = screen.getByRole("button", { name: /Continuar editando/i });
    fireEvent.click(continueBtn);

    // Permanece no modo de edição
    expect(screen.getByText("Modo Edição Ativo")).toBeInTheDocument();
  });

  it("4. Frame N:N Materials & Nullability: exibe múltiplos materiais e cotas em mm sem '0 mm'", async () => {
    render(<ProdutoDetalhesPage />);

    await waitFor(() => {
      expect(screen.getAllByText("Ray-Ban RB3300 — Preto — 55").length).toBeGreaterThanOrEqual(1);
    });

    // Visão Geral / Especificação Óptica
    expect(screen.getByText("Acetato · Metal")).toBeInTheDocument();
    expect(screen.getByText("55,0 mm")).toBeInTheDocument();
    expect(screen.getByText("38,0 mm")).toBeInTheDocument();
    expect(screen.queryByText("0 mm")).not.toBeInTheDocument();
  });
});
