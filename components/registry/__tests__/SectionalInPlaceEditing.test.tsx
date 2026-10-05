import { describe, it, expect, vi } from "vitest";
import React from "react";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { SectionalGeneralPanel } from "../SectionalGeneralPanel";
import { SectionalOpticalPanel } from "../SectionalOpticalPanel";
import { SectionalCommercialPanel } from "../SectionalCommercialPanel";
import { SectionalFiscalPanel } from "../SectionalFiscalPanel";
import { SectionalBarcodesPanel } from "../SectionalBarcodesPanel";
import { ConcurrencyConflictDialog } from "../ConcurrencyConflictDialog";
import { validateGtin } from "@/lib/utils/gtinValidator";

describe("ETAPA 5 — Sectional In-Place Editing & Contract Isolation", () => {
  const baseProductData: any = {
    nome: "Armação Ray-Ban Aviator",
    codigoInterno: "RB-3025",
    sku: "RB-3025-001",
    codigoBarras: "7891234567890",
    descricao: "Modelo clássico aviador em metal dourado.",
    categoria: "Armações",
    categoriaId: "11111111-1111-1111-1111-111111111111",
    marca: "Ray-Ban",
    marcaId: "22222222-2222-2222-2222-222222222222",
    modelo: "RB3025",
    colecao: "Icons",
    colecaoId: "33333333-3333-3333-3333-333333333333",
    tipo: "produto",
    status: "active",
    categoriaOptica: "armacao",
    fiscal: {
      ncm: "90031100",
      cest: "2805900",
      cfopPadrao: "5.102",
      cfopSaidaInterna: "5.102",
      origemProduto: "0",
      originCode: 0,
      taxUnit: "UN"
    },
    precoCustos: {
      custo: 250,
      precoVenda: 600,
      precoPorFilial: []
    },
    estoque: {
      controlaEstoque: true,
      branchName: "Matriz",
      estoqueAtual: 15,
      reservado: 2,
      emCondicional: 0,
      emTransito: 0,
      disponivel: 13
    },
    opticoArmacao: {
      frontal: "58",
      ponte: "14",
      haste: "135",
      medidaB: null,
      ed: "62",
      material: "Metal",
      cor: "Dourado",
      formato: "Aviador",
      genero: "Unissex",
      codigoFabricante: "RB3025-L0205"
    },
    barcodes: [
      { id: "bar-1", barcode: "7891234567890", type: "gtin_13", isPrimary: true }
    ],
    variacoes: [],
    fornecedores: [],
    midia: { galeriaUrls: [], arquivosTecnicos: [] }
  };

  it("1. General Section: renders read mode by default and triggers edit on demand", async () => {
    const onStartEdit = vi.fn();
    const onCancelEdit = vi.fn();
    const onSave = vi.fn().mockResolvedValue(undefined);

    const { rerender } = render(
      <SectionalGeneralPanel
        productId="prod-1"
        version={3}
        data={baseProductData}
        status="active"
        isEditing={false}
        onStartEdit={onStartEdit}
        onCancelEdit={onCancelEdit}
        onSave={onSave}
        canEdit={true}
      />
    );

    expect(screen.getByTestId("section-general-read")).toBeDefined();
    expect(screen.getByText("Armação Ray-Ban Aviator")).toBeDefined();

    const editBtn = screen.getByRole("button", { name: /Editar Geral/i });
    fireEvent.click(editBtn);
    expect(onStartEdit).toHaveBeenCalledTimes(1);

    // Rerender in edit mode
    rerender(
      <SectionalGeneralPanel
        productId="prod-1"
        version={3}
        data={baseProductData}
        status="active"
        isEditing={true}
        onStartEdit={onStartEdit}
        onCancelEdit={onCancelEdit}
        onSave={onSave}
        canEdit={true}
      />
    );

    expect(screen.getByTestId("form-general-editing")).toBeDefined();
    const nameInput = screen.getByPlaceholderText(/Ex: Armação Ray-Ban Aviator/i);
    expect((nameInput as HTMLInputElement).value).toBe("Armação Ray-Ban Aviator");

    // Click cancel
    const cancelBtn = screen.getByRole("button", { name: /Cancelar/i });
    fireEvent.click(cancelBtn);
    expect(onCancelEdit).toHaveBeenCalled();
  });

  it("2. Contract Isolation: editing General sends ONLY general fields and Version", async () => {
    const onSave = vi.fn().mockResolvedValue(undefined);

    render(
      <SectionalGeneralPanel
        productId="prod-1"
        version={4}
        data={baseProductData}
        status="active"
        isEditing={true}
        onStartEdit={vi.fn()}
        onCancelEdit={vi.fn()}
        onSave={onSave}
        canEdit={true}
      />
    );

    const saveBtn = screen.getByRole("button", { name: /Salvar Seção/i });
    fireEvent.click(saveBtn);

    await waitFor(() => {
      expect(onSave).toHaveBeenCalledWith({
        name: "Armação Ray-Ban Aviator",
        sku: "RB-3025-001",
        description: "Modelo clássico aviador em metal dourado.",
        brandId: "22222222-2222-2222-2222-222222222222",
        categoryId: "11111111-1111-1111-1111-111111111111",
        collectionId: "33333333-3333-3333-3333-333333333333",
        status: "active",
        stockControl: true,
        productType: "frame",
        version: 4
      });
    });

    const payload = onSave.mock.calls[0][0];
    expect(payload.ncm).toBeUndefined();
    expect(payload.price).toBeUndefined();
    expect(payload.bridge).toBeUndefined();
    expect(payload.barcodes).toBeUndefined();
  });

  it("3. Contract Isolation: editing Fiscal sends ONLY fiscal fields and Version", async () => {
    const onSave = vi.fn().mockResolvedValue(undefined);

    render(
      <SectionalFiscalPanel
        productId="prod-1"
        version={5}
        fiscalData={baseProductData.fiscal}
        isEditing={true}
        onStartEdit={vi.fn()}
        onCancelEdit={vi.fn()}
        onSave={onSave}
        canEdit={true}
      />
    );

    const saveBtn = screen.getByRole("button", { name: /Salvar Fiscal/i });
    fireEvent.click(saveBtn);

    await waitFor(() => {
      expect(onSave).toHaveBeenCalledWith({
        ncm: "90031100",
        cest: "2805900",
        originCode: 0,
        taxUnit: "UN",
        cfopSaidaInterna: "5.102",
        version: 5
      });
    });

    const payload = onSave.mock.calls[0][0];
    expect(payload.name).toBeUndefined();
    expect(payload.price).toBeUndefined();
    expect(payload.cost).toBeUndefined();
    expect(payload.productType).toBeUndefined();
  });

  it("4. Contract Isolation & Nullability: editing Optical preserves null values without converting to 0", async () => {
    const onSave = vi.fn().mockResolvedValue(undefined);

    render(
      <SectionalOpticalPanel
        productId="prod-1"
        version={2}
        data={baseProductData}
        isEditing={true}
        onStartEdit={vi.fn()}
        onCancelEdit={vi.fn()}
        onSave={onSave}
        canEdit={true}
      />
    );

    const saveBtn = screen.getByRole("button", { name: /Salvar Óptico/i });
    fireEvent.click(saveBtn);

    await waitFor(() => {
      expect(onSave).toHaveBeenCalled();
    });

    const payload = onSave.mock.calls[0][0];
    expect(payload.productType).toBe("frame");
    expect(payload.version).toBe(2);
    expect(payload.frame).toBeDefined();
    expect(payload.frame.eyeSize).toBe(58);
    expect(payload.frame.bridge).toBe(14);
    expect(payload.frame.measureB).toBeNull(); // Preserves null, NOT 0
    expect(payload.name).toBeUndefined();
    expect(payload.ncm).toBeUndefined();
    expect(payload.price).toBeUndefined();
  });

  it("5. Contract Isolation & RBAC: Commercial editing hides cost when canViewCost is false", async () => {
    const onSave = vi.fn().mockResolvedValue(undefined);

    render(
      <SectionalCommercialPanel
        productId="prod-1"
        version={7}
        pricingData={baseProductData.precoCustos}
        isEditing={true}
        onStartEdit={vi.fn()}
        onCancelEdit={vi.fn()}
        onSave={onSave}
        canManagePricing={true}
        canViewCost={false}
      />
    );

    expect(screen.queryByPlaceholderText(/Deixe em branco se não informado/i)).toBeNull();
    expect(screen.getByText(/Custo de aquisição protegido por permissão de acesso comercial/i)).toBeDefined();

    const saveBtn = screen.getByRole("button", { name: /Salvar Comercial/i });
    fireEvent.click(saveBtn);

    await waitFor(() => {
      expect(onSave).toHaveBeenCalledWith({
        price: 600,
        version: 7
      });
    });

    const payload = onSave.mock.calls[0][0];
    expect(payload.cost).toBeUndefined();
  });

  it("6. OCC 409 Concurrency Conflict Dialog: renders correct message and triggers reload", async () => {
    const onReload = vi.fn().mockResolvedValue(undefined);
    const onOpenChange = vi.fn();

    render(
      <ConcurrencyConflictDialog
        open={true}
        onOpenChange={onOpenChange}
        onReload={onReload}
        message="O produto foi modificado por outro usuário."
      />
    );

    expect(screen.getByText(/Conflito de Edição Concorrente \(HTTP 409\)/i)).toBeDefined();
    expect(screen.getByText("O produto foi modificado por outro usuário.")).toBeDefined();

    const reloadBtn = screen.getByRole("button", { name: /Recarregar dados mais recentes/i });
    fireEvent.click(reloadBtn);

    await waitFor(() => {
      expect(onReload).toHaveBeenCalledTimes(1);
    });
  });

  it("7. Barcodes validation with GS1 GTIN verification", () => {
    // Valid GTIN-13: 7891000315507
    const valid13 = validateGtin("7891000315507");
    expect(valid13.isValid).toBe(true);
    expect(valid13.type).toBe("gtin_13");

    // Invalid Check Digit
    const invalidCheck = validateGtin("7891000315500");
    expect(invalidCheck.isValid).toBe(false);
    expect(invalidCheck.error).toContain("Dígito verificador");

    // Valid GTIN-12: 012345678905
    const valid12 = validateGtin("012345678905");
    expect(valid12.isValid).toBe(true);
    expect(valid12.type).toBe("gtin_12");

    // Valid GTIN-8: 12345670
    const valid8 = validateGtin("12345670");
    expect(valid8.isValid).toBe(true);
    expect(valid8.type).toBe("gtin_8");

    // Non-numeric
    const nonNumeric = validateGtin("789100031550A");
    expect(nonNumeric.isValid).toBe(false);

    // Invalid Length
    const invalidLen = validateGtin("12345");
    expect(invalidLen.isValid).toBe(false);
  });
});
