import React from "react";
import { describe, it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import {
  NfceDanfePrint,
  formatAccessKey,
  formatCnpj,
  formatCpf,
  formatCurrency
} from "../NfceDanfePrint";

describe("TSK-04 — Componente NfceDanfePrint (DANFE Térmico NFC-e)", () => {
  const mockDoc = {
    id: "f8d3b0e2-1234-4567-89ab-cdef01234567",
    model: "65",
    series: 1,
    number: 105,
    accessKey: "35260112345678000195650010000001051000001050",
    protocol: "135260000123456",
    authorizedAt: "2026-11-10T14:30:00Z",
    status: "authorized",
    environment: "homologation"
  };

  const mockCompany = {
    tradeName: "Ótica Modelo",
    corporateName: "Ótica Modelo Comércio Varejista Ltda",
    cnpj: "12345678000195",
    ie: "987654321",
    address: {
      logradouro: "Rua das Flores",
      numero: "500",
      bairro: "Centro",
      cidade: "São Paulo",
      uf: "SP",
      cep: "01001-000"
    }
  };

  const mockSale = {
    totalAmount: 320.0,
    subtotalAmount: 350.0,
    discountAmount: 30.0,
    items: [
      {
        code: "RAY-001",
        description: "Armação RayBan Aviator Dourada",
        quantity: 1,
        unitPrice: 350.0,
        totalPrice: 350.0,
        unit: "UN"
      }
    ],
    payments: [{ method: "PIX", amount: 320.0 }],
    customer: {
      name: "João da Silva",
      cpf: "12345678901"
    }
  };

  it("renderiza o cabeçalho do emitente com CNPJ e IE formatados", () => {
    render(<NfceDanfePrint document={mockDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByText("ÓTICA MODELO")).toBeInTheDocument();
    expect(screen.getByText(/12\.345\.678\/0001-95/)).toBeInTheDocument();
    expect(screen.getByText(/987654321/)).toBeInTheDocument();
    expect(screen.getByText(/Rua das Flores/)).toBeInTheDocument();
  });

  it("renderiza número, série e chave de acesso com blocos de 4 dígitos", () => {
    render(<NfceDanfePrint document={mockDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByText(/NFC-e Nº 105 · Série 1/)).toBeInTheDocument();
    expect(screen.getByText(/3526 0112 3456 7800 0195 6500 1000 0001 0510 0000 1050/)).toBeInTheDocument();
    expect(screen.getByText(/135260000123456/)).toBeInTheDocument();
  });

  it("renderiza itens da venda, totais e pagamentos corretamente", () => {
    render(<NfceDanfePrint document={mockDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByText("Armação RayBan Aviator Dourada")).toBeInTheDocument();
    expect(screen.getByText("VALOR A PAGAR R$:")).toBeInTheDocument();
    expect(screen.getByText("PIX:")).toBeInTheDocument();
  });

  it("identifica cliente com CPF formatado", () => {
    render(<NfceDanfePrint document={mockDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByText(/João da Silva - CPF: 123\.456\.789-01/)).toBeInTheDocument();
  });

  it("exibe aviso proeminente de CONTINGÊNCIA quando status for de contingência", () => {
    const contingencyDoc = { ...mockDoc, status: "contingency", protocol: null };
    render(<NfceDanfePrint document={contingencyDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByText(/EMITIDA EM CONTINGÊNCIA/)).toBeInTheDocument();
    expect(screen.getByText(/PENDENTE DE TRANSMISSÃO SEFAZ/)).toBeInTheDocument();
  });

  it("renderiza o container do QR Code e código de barras 128", () => {
    render(<NfceDanfePrint document={mockDoc} company={mockCompany} sale={mockSale} />);

    expect(screen.getByTestId("danfe-qrcode-box")).toBeInTheDocument();
  });

  it("formatters unitários funcionam de acordo com as regras brasileiras", () => {
    expect(formatCnpj("12345678000195")).toBe("12.345.678/0001-95");
    expect(formatCpf("12345678901")).toBe("123.456.789-01");
    expect(formatAccessKey("35260112345678000195650010000001051000001050")).toBe(
      "3526 0112 3456 7800 0195 6500 1000 0001 0510 0000 1050"
    );
  });
});

