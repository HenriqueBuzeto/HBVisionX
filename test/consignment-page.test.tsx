import { describe, it, expect, vi } from "vitest";
import { render, screen, fireEvent } from "@testing-library/react";
import React from "react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import EstoqueConsignacaoPage from "@/app/(app)/estoque/consignacao/page";

// Mocks essenciais para isolamento dos testes de UI
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), prefetch: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
  usePathname: () => "/estoque/consignacao",
}));

vi.mock("@/hooks/usePermissions", () => ({
  usePermissions: () => ({
    can: () => true,
    effectiveAccess: "ADMIN",
  }),
}));

const mockConsignments = [
  {
    id: "cs-1",
    agreementNumber: "CS-2026-0001",
    modality: "INBOUND_CONSIGNMENT",
    branchId: "br-1",
    branchName: "Matriz Central",
    partnerName: "Fornecedor Luxottica Brasil",
    status: "ACTIVE",
    fiscalStatus: "AUTHORIZED",
    startDate: "2026-10-01T00:00:00Z",
    totalProducts: 3,
    totalQuantity: 30,
    totalSoldQuantity: 10,
    totalReturnedQuantity: 5,
    totalAgreedValue: 4500.0,
    createdAt: "2026-10-01T10:00:00Z",
  },
  {
    id: "cs-2",
    agreementNumber: "CS-2026-0002",
    modality: "OUTBOUND_CONSIGNMENT",
    branchId: "br-1",
    branchName: "Matriz Central",
    partnerName: "Ótica Parceira Express",
    status: "DRAFT",
    fiscalStatus: "PENDING",
    startDate: "2026-10-05T00:00:00Z",
    totalProducts: 2,
    totalQuantity: 20,
    totalSoldQuantity: 0,
    totalReturnedQuantity: 0,
    totalAgreedValue: 3200.0,
    createdAt: "2026-10-05T14:30:00Z",
  },
];

vi.mock("@/hooks/useConsignmentAgreements", () => ({
  useConsignmentAgreements: () => ({
    data: mockConsignments,
    isLoading: false,
    refetch: vi.fn(),
    createConsignment: { mutateAsync: vi.fn(), isPending: false },
    activateConsignment: { mutateAsync: vi.fn(), isPending: false },
    recordSale: { mutateAsync: vi.fn(), isPending: false },
    recordReturn: { mutateAsync: vi.fn(), isPending: false },
    settleConsignment: { mutateAsync: vi.fn(), isPending: false },
    cancelConsignment: { mutateAsync: vi.fn(), isPending: false },
  }),
  useConsignmentDetail: () => ({
    data: null,
    isLoading: false,
  }),
}));

describe("ETAPA 2.5 — Consignação Mercantil Frontend", () => {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  const renderPage = () =>
    render(
      <QueryClientProvider client={queryClient}>
        <EstoqueConsignacaoPage />
      </QueryClientProvider>
    );

  it("1. Renderiza cabeçalho, KPIs reais de custódia e botão de Nova Consignação", () => {
    renderPage();

    expect(screen.getByText("Consignação Mercantil")).toBeInTheDocument();
    expect(screen.getByText("Nova Consignação")).toBeInTheDocument();

    // KPIs calculados
    expect(screen.getByText("Contratos Ativos")).toBeInTheDocument();
    expect(screen.getByText("De Terceiros em Nossa Posse")).toBeInTheDocument();
    expect(screen.getByText("Próprias em Poder de Parceiros")).toBeInTheDocument();
  });

  it("2. Renderiza abas de navegação do contrato com integridade", () => {
    renderPage();

    expect(screen.getByRole("tab", { name: /Todas/i })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: /Recebidas/i })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: /Enviadas/i })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: /Aguardando Ativação/i })).toBeInTheDocument();
  });

  it("3. Renderiza contratos na tabela com número, modalidade e formatação monetária", () => {
    renderPage();

    expect(screen.getByText("CS-2026-0001")).toBeInTheDocument();
    expect(screen.getByText("Fornecedor Luxottica Brasil")).toBeInTheDocument();
    expect(screen.getByText("Recebida (Inbound)")).toBeInTheDocument();
    expect(screen.getByText("R$ 4.500,00")).toBeInTheDocument();

    expect(screen.getByText("CS-2026-0002")).toBeInTheDocument();
    expect(screen.getByText("Ótica Parceira Express")).toBeInTheDocument();
    expect(screen.getByText("Enviada (Outbound)")).toBeInTheDocument();
    expect(screen.getByText("R$ 3.200,00")).toBeInTheDocument();
  });

  it("4. Abre o modal do Wizard ao clicar em Nova Consignação", () => {
    renderPage();

    const newBtn = screen.getByText("Nova Consignação");
    fireEvent.click(newBtn);

    expect(screen.getByText("Novo Contrato de Consignação Mercantil")).toBeInTheDocument();
    expect(screen.getByText("Modalidade & Parceiro")).toBeInTheDocument();
    expect(screen.getByText("Consignação Recebida (Inbound)")).toBeInTheDocument();
    expect(screen.getByText("Consignação Enviada (Outbound)")).toBeInTheDocument();
  });
});
