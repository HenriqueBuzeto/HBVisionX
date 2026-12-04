import { describe, it, expect, vi, beforeEach } from "vitest";
import React from "react";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { InventoryScannerProvider } from "../InventoryScannerContext";
import { InventoryContinuousScanner } from "../InventoryContinuousScanner";

// Mock next/navigation
vi.mock("next/navigation", () => ({
  useRouter: () => ({
    push: vi.fn(),
  }),
}));

// Mock Sonner toast
vi.mock("sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

describe("TSK-03 — Componente de Inventário com Leitura Contínua (Vitest)", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    global.fetch = vi.fn().mockImplementation((url: string, options?: RequestInit) => {
      if (url.includes("/execute")) {
        return Promise.resolve({
          ok: true,
          json: async () => ({
            inventoryId: "11111111-1111-1111-1111-111111111111",
            status: "COUNTING",
            items: [],
          }),
        });
      }
      if (url.includes("/scan")) {
        const body = JSON.parse((options?.body as string) || "{}");
        if (body.barcode === "UNKNOWN_CODE") {
          return Promise.resolve({
            ok: false,
            status: 404,
            json: async () => ({ message: "Código não cadastrado no catálogo." }),
          });
        }
        return Promise.resolve({
          ok: true,
          status: 200,
          json: async () => ({
            success: true,
            inventoryItemId: "item-123",
            productId: "prod-123",
            sku: body.barcode === "7891000" ? "ARM-RAYBAN-5021" : body.barcode,
            barcode: body.barcode,
            productName: "Armação Ray-Ban Clubmaster",
            brandName: "Ray-Ban",
            modelName: "Clubmaster",
            color: "Tartaruga",
            scannedQuantity: 1,
            totalItemCountedQuantity: 1,
            isUnexpectedItem: false,
          }),
        });
      }
      if (url.includes("/correct")) {
        const body = JSON.parse((options?.body as string) || "{}");
        return Promise.resolve({
          ok: true,
          status: 200,
          json: async () => ({
            success: true,
            totalItemCountedQuantity: body.targetQuantity,
          }),
        });
      }
      return Promise.resolve({ ok: true, json: async () => ({}) });
    });
  });

  it("1. Renderiza a interface de inventário com campo focado e KPIs zerados", () => {
    render(
      <InventoryScannerProvider inventoryId="11111111-1111-1111-1111-111111111111" inventoryNumber="INV-001">
        <InventoryContinuousScanner />
      </InventoryScannerProvider>
    );

    expect(screen.getByTestId("inventory-number")).toHaveTextContent("INV-001");
    expect(screen.getByTestId("kpi-total-units")).toHaveTextContent("0");
    expect(screen.getByTestId("kpi-unique-products")).toHaveTextContent("0");

    const input = screen.getByTestId("input-barcode-scanner");
    expect(input).toBeInTheDocument();
  });

  it("2. Realiza leitura de código com Enter e exibe feedback de sucesso e dados do produto", async () => {
    render(
      <InventoryScannerProvider inventoryId="11111111-1111-1111-1111-111111111111" inventoryNumber="INV-001">
        <InventoryContinuousScanner />
      </InventoryScannerProvider>
    );

    const input = screen.getByTestId("input-barcode-scanner");
    fireEvent.change(input, { target: { value: "7891000" } });
    fireEvent.submit(input.closest("form")!);

    await waitFor(() => {
      expect(screen.getByTestId("kpi-total-units")).toHaveTextContent("1");
    });

    expect(screen.getByTestId("last-scanned-card")).toBeInTheDocument();
    expect(screen.getAllByText("Armação Ray-Ban Clubmaster")[0]).toBeInTheDocument();
    expect(screen.getAllByText(/Tartaruga/i)[0]).toBeInTheDocument();
  });

  it("3. Exibe banner de erro para código não cadastrado sem incrementar contadores", async () => {
    render(
      <InventoryScannerProvider inventoryId="11111111-1111-1111-1111-111111111111" inventoryNumber="INV-001">
        <InventoryContinuousScanner />
      </InventoryScannerProvider>
    );

    const input = screen.getByTestId("input-barcode-scanner");
    fireEvent.change(input, { target: { value: "UNKNOWN_CODE" } });
    fireEvent.submit(input.closest("form")!);

    await waitFor(() => {
      expect(screen.getByTestId("scanner-error-banner")).toBeInTheDocument();
      expect(screen.getByTestId("kpi-unrecognized")).toHaveTextContent("1");
      expect(screen.getByTestId("kpi-total-units")).toHaveTextContent("0");
    });
  });

  it("4. Permite alternar modo terminador (Enter / Tab / Ambos) e alternar áudio", async () => {
    render(
      <InventoryScannerProvider inventoryId="11111111-1111-1111-1111-111111111111" inventoryNumber="INV-001">
        <InventoryContinuousScanner />
      </InventoryScannerProvider>
    );

    const termBtn = screen.getByTestId("btn-terminator-mode");
    expect(termBtn).toHaveTextContent("Term: ENTER");

    fireEvent.click(termBtn);
    expect(termBtn).toHaveTextContent("Term: TAB");

    fireEvent.click(termBtn);
    expect(termBtn).toHaveTextContent("Term: BOTH");

    const soundBtn = screen.getByTestId("btn-toggle-sound");
    expect(soundBtn).toHaveTextContent("Som Ativo");

    fireEvent.click(soundBtn);
    expect(soundBtn).toHaveTextContent("Mudo");
  });

  it("5. Abre diálogo de retificação manual e atualiza quantidade contada com auditoria", async () => {
    render(
      <InventoryScannerProvider inventoryId="11111111-1111-1111-1111-111111111111" inventoryNumber="INV-001">
        <InventoryContinuousScanner />
      </InventoryScannerProvider>
    );

    const input = screen.getByTestId("input-barcode-scanner");
    fireEvent.change(input, { target: { value: "7891000" } });
    fireEvent.submit(input.closest("form")!);

    await waitFor(() => {
      expect(screen.getByTestId("btn-correct-last-item")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("btn-correct-last-item"));

    expect(screen.getByText("Corrigir Quantidade Contada")).toBeInTheDocument();
    const qtyInput = screen.getByTestId("input-correction-qty");
    fireEvent.change(qtyInput, { target: { value: "3" } });

    fireEvent.click(screen.getByTestId("btn-confirm-correction"));

    await waitFor(() => {
      expect(screen.getByTestId("last-item-total")).toHaveTextContent("3");
    });
  });
});
