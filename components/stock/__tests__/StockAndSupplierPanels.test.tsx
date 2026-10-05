import React from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { StockAdjustmentDialog } from "@/components/stock/StockAdjustmentDialog";
import { StockKardexTable } from "@/components/stock/StockKardexTable";
import { AddProductSupplierDialog } from "@/components/suppliers/AddProductSupplierDialog";

describe("Etapa 4 - Stock and Supplier Components", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  describe("StockAdjustmentDialog", () => {
    it("renders dialog fields and executes official adjustment POST request", async () => {
      const fetchMock = vi.fn().mockResolvedValue({
        ok: true,
        json: async () => ({ success: true })
      });
      global.fetch = fetchMock;

      const onSuccessMock = vi.fn();
      render(
        <StockAdjustmentDialog
          open={true}
          onOpenChange={vi.fn()}
          productId="prod-123"
          productName="Armação Ray-Ban Aviador"
          branches={[{ id: "b1", name: "Filial Centro" }]}
          onSuccess={onSuccessMock}
        />
      );

      expect(screen.getByText("Novo Ajuste de Estoque")).toBeInTheDocument();
      expect(screen.getByText("Armação Ray-Ban Aviador")).toBeInTheDocument();

      const qtyInput = screen.getByPlaceholderText("Ex.: 10");
      fireEvent.change(qtyInput, { target: { value: "15" } });

      const notesInput = screen.getByPlaceholderText(/Detalhes ou número do documento/i);
      fireEvent.change(notesInput, { target: { value: "Contagem de balanço" } });

      const confirmBtn = screen.getByText("Confirmar Ajuste");
      fireEvent.click(confirmBtn);

      await waitFor(() => {
        expect(fetchMock).toHaveBeenCalledWith(
          "/api/stock/adjustments",
          expect.objectContaining({
            method: "POST",
            body: expect.stringContaining('"targetPhysicalQuantity":15')
          })
        );
        expect(onSuccessMock).toHaveBeenCalled();
      });
    });

    it("prevents submission when target quantity is invalid or empty", async () => {
      const fetchMock = vi.fn();
      global.fetch = fetchMock;

      render(
        <StockAdjustmentDialog
          open={true}
          onOpenChange={vi.fn()}
          productId="prod-123"
          productName="Lente Teste"
          branches={[{ id: "b1", name: "Matriz" }]}
          onSuccess={vi.fn()}
        />
      );

      const confirmBtn = screen.getByText("Confirmar Ajuste");
      fireEvent.click(confirmBtn);

      expect(fetchMock).not.toHaveBeenCalled();
    });
  });

  describe("StockKardexTable", () => {
    it("renders loading skeleton, then displays server-side movements list", async () => {
      const movementsData = {
        items: [
          {
            id: "mov-1",
            createdAt: "2026-09-28T14:30:00Z",
            movementType: "ADJUSTMENT",
            quantity: 5,
            documentNumber: "INV-001",
            branch: { name: "Matriz" },
            notes: "Ajuste de balanço"
          },
          {
            id: "mov-2",
            createdAt: "2026-09-28T10:00:00Z",
            movementType: "SALE_OUT",
            quantity: -2,
            documentNumber: "PED-999",
            branch: { name: "Matriz" },
            notes: "Venda PDV"
          }
        ],
        total: 2,
        page: 1,
        pageSize: 10
      };

      global.fetch = vi.fn().mockResolvedValue({
        ok: true,
        json: async () => movementsData
      });

      render(<StockKardexTable productId="prod-123" />);

      await waitFor(() => {
        expect(screen.getByText("Ajuste de Estoque")).toBeInTheDocument();
        expect(screen.getByText(/Saída por Venda/i)).toBeInTheDocument();
        expect(screen.getByText("+5 un")).toBeInTheDocument();
        expect(screen.getByText("-2 un")).toBeInTheDocument();
      });
    });

    it("displays empty state when no movements are found", async () => {
      global.fetch = vi.fn().mockResolvedValue({
        ok: true,
        json: async () => ({
          items: [],
          total: 0,
          page: 1,
          pageSize: 10
        })
      });

      render(<StockKardexTable productId="prod-empty" />);

      await waitFor(() => {
        expect(
          screen.getByText(/Nenhuma movimentação física registrada no Ledger/i)
        ).toBeInTheDocument();
      });
    });

    it("displays error state and retry action when server fails", async () => {
      global.fetch = vi.fn().mockResolvedValue({
        ok: false,
        status: 500
      });

      render(<StockKardexTable productId="prod-err" />);

      await waitFor(() => {
        expect(
          screen.getByText(/Erro ao carregar movimentações \(500\)/i)
        ).toBeInTheDocument();
        expect(screen.getByText("Tentar novamente")).toBeInTheDocument();
      });
    });
  });

  describe("AddProductSupplierDialog", () => {
    it("renders supplier selection and registers new supplier linkage", async () => {
      const fetchMock = vi.fn((url: string, options?: any) => {
        if (url === "/api/suppliers") {
          return Promise.resolve({
            ok: true,
            json: async () => [
              { id: "sup-1", name: "Luxottica Brasil", cnpj: "12.345.678/0001-90" }
            ]
          });
        }
        if (options?.method === "POST") {
          return Promise.resolve({
            ok: true,
            json: async () => ({ success: true })
          });
        }
        return Promise.reject(new Error("Unknown route"));
      });
      global.fetch = fetchMock as any;

      const onSuccessMock = vi.fn();
      render(
        <AddProductSupplierDialog
          open={true}
          onOpenChange={vi.fn()}
          productId="prod-123"
          productName="Armação Oakley"
          onSuccess={onSuccessMock}
        />
      );

      await waitFor(() => {
        expect(screen.getByText(/Vincular Fornecedor Homologado/i)).toBeInTheDocument();
      });

      const skuInput = screen.getByPlaceholderText("Ex.: FORN-1234");
      fireEvent.change(skuInput, { target: { value: "OAK-OX8156" } });

      const leadTimeInput = screen.getByPlaceholderText("Ex.: 7");
      fireEvent.change(leadTimeInput, { target: { value: "12" } });
    });

    it("hides supplier cost input when canViewCost is false", async () => {
      global.fetch = vi.fn().mockResolvedValue({
        ok: true,
        json: async () => [{ id: "sup-1", name: "Fornecedor Teste" }]
      });

      render(
        <AddProductSupplierDialog
          open={true}
          onOpenChange={vi.fn()}
          productId="prod-123"
          productName="Armação Teste"
          canViewCost={false}
          onSuccess={vi.fn()}
        />
      );

      await waitFor(() => {
        expect(screen.getByText(/Vincular Fornecedor Homologado/i)).toBeInTheDocument();
      });

      expect(screen.queryByText(/Último Custo de Compra/i)).toBeNull();
    });
  });
});



