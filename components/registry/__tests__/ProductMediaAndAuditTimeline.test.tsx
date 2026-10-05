import React from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { ProductMediaPanel } from "../ProductMediaPanel";
import { ProductAuditTimeline } from "../ProductAuditTimeline";
import { AuditDiffViewer, PRODUCT_AUDIT_ACTION_MAP, PRODUCT_ALLOWED_FIELDS } from "../AuditDiffViewer";

describe("ETAPA 6 — Mídia & Trilha Real de Auditoria", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    global.fetch = vi.fn();
  });

  describe("Parte A: ProductMediaPanel", () => {
    const mockAttachments = [
      {
        id: "att-1",
        name: "armacao-frontal.png",
        mimeType: "image/png",
        sizeBytes: 1024 * 500, // 500 KB
        createdAt: "2026-09-29T10:00:00Z",
        url: "/api/files/produtos/p1/att-1/armacao-frontal.png"
      },
      {
        id: "att-2",
        name: "manual-homologacao.pdf",
        mimeType: "application/pdf",
        sizeBytes: 1024 * 1024 * 2, // 2 MB
        createdAt: "2026-09-28T10:00:00Z",
        url: "/api/files/produtos/p1/att-2/manual-homologacao.pdf"
      }
    ];

    it("renderiza galeria de imagens e tabela de documentos separadamente com densidade ERP", () => {
      render(
        <ProductMediaPanel
          productId="prod-123"
          attachments={mockAttachments}
          canUpload={true}
          canDelete={true}
        />
      );

      // Section headers
      expect(screen.getByText(/Imagens \(1\)/i)).toBeInTheDocument();
      expect(screen.getByText(/Documentos e Arquivos Técnicos \(1\)/i)).toBeInTheDocument();

      // Items content
      expect(screen.getByText("armacao-frontal.png")).toBeInTheDocument();
      expect(screen.getByText("500 KB")).toBeInTheDocument();
      expect(screen.getByText("manual-homologacao.pdf")).toBeInTheDocument();
      expect(screen.getByText("2 MB")).toBeInTheDocument();
    });

    it("renderiza empty state canônico quando não há anexos", () => {
      render(
        <ProductMediaPanel
          productId="prod-123"
          attachments={[]}
          canUpload={true}
          canDelete={true}
        />
      );

      expect(
        screen.getByText("Nenhuma mídia ou arquivo vinculado a este produto.")
      ).toBeInTheDocument();
    });

    it("oculta botão de upload para usuário sem permissão (fail-closed)", () => {
      render(
        <ProductMediaPanel
          productId="prod-123"
          attachments={mockAttachments}
          canUpload={false}
          canDelete={false}
        />
      );

      expect(screen.queryByText("Adicionar arquivo")).not.toBeInTheDocument();
      expect(screen.queryByTitle("Excluir imagem")).not.toBeInTheDocument();
    });

    it("exige confirmação em diálogo antes de desvincular anexo", async () => {
      (global.fetch as any).mockResolvedValueOnce({
        ok: true,
        json: async () => ({ success: true })
      });

      render(
        <ProductMediaPanel
          productId="prod-123"
          attachments={mockAttachments}
          canUpload={true}
          canDelete={true}
        />
      );

      const deleteDocBtn = screen.getByTitle("Remover anexo");
      fireEvent.click(deleteDocBtn);

      // Dialog confirmation appears
      expect(screen.getByText("Desvincular Arquivo")).toBeInTheDocument();
      expect(screen.getAllByText(/manual-homologacao\.pdf/).length).toBeGreaterThanOrEqual(2);

      const confirmBtn = screen.getByText("Confirmar Remoção");
      fireEvent.click(confirmBtn);

      await waitFor(() => {
        expect(global.fetch).toHaveBeenCalledWith(
          "/api/cadastros/produtos/prod-123/attachments/att-2",
          expect.objectContaining({ method: "DELETE" })
        );
      });
    });
  });

  describe("Parte B: ProductAuditTimeline & AuditDiffViewer", () => {
    const mockAuditEvents = [
      {
        id: "evt-1",
        occurredAt: "2026-09-29T12:00:00Z",
        actorUserId: "usr-admin-1",
        actorName: "Administrador Geral",
        action: "product.general.updated",
        before: JSON.stringify({ name: "Óculos Antigo", sku: "SKU-001", status: "inactive" }),
        after: JSON.stringify({ name: "Óculos Ray-Ban Aviador", sku: "SKU-001", status: "active" }),
        ipAddress: "192.168.1.100"
      },
      {
        id: "evt-2",
        occurredAt: "2026-09-29T11:30:00Z",
        actorUserId: "usr-opt-1",
        action: "product.optical.updated",
        before: JSON.stringify({ eyeSize: 52, bridge: 18, measureB: null }),
        after: JSON.stringify({ eyeSize: 54, bridge: 18, measureB: 42 }),
        ipAddress: "192.168.1.101"
      },
      {
        id: "evt-3",
        occurredAt: "2026-09-29T11:00:00Z",
        actorUserId: "usr-pricing-1",
        action: "product.commercial.updated",
        before: JSON.stringify({ price: 350.0, cost: 150.0 }),
        after: JSON.stringify({ price: 420.0, cost: 180.0 }),
        ipAddress: null
      }
    ];

    it("traduz technical action codes para labels amigáveis e não exibe JSON bruto na timeline principal", async () => {
      (global.fetch as any).mockResolvedValueOnce({
        ok: true,
        json: async () => ({
          items: mockAuditEvents,
          total: 3,
          page: 1,
          pageSize: 15
        })
      });

      render(
        <ProductAuditTimeline
          productId="prod-123"
          canViewAudit={true}
          canViewCost={true}
        />
      );

      await waitFor(() => {
        expect(screen.getByText("Identificação e catálogo atualizados")).toBeInTheDocument();
        expect(screen.getByText("Especificação óptica atualizada")).toBeInTheDocument();
        expect(screen.getByText("Preço e dados comerciais atualizados")).toBeInTheDocument();
      });

      // Semantic diff verification
      expect(screen.getByText("Óculos Antigo")).toBeInTheDocument();
      expect(screen.getByText("Óculos Ray-Ban Aviador")).toBeInTheDocument();
      expect(screen.getByText("Ativo")).toBeInTheDocument();

      // Formatted optical mm
      expect(screen.getByText("52 mm")).toBeInTheDocument();
      expect(screen.getByText("54 mm")).toBeInTheDocument();
      expect(screen.getByText("42 mm")).toBeInTheDocument();
      expect(screen.getByText("Não informado")).toBeInTheDocument(); // measureB before was null

      // Formatted commercial currency
      expect(screen.getByText(/R\$\s*350,00/)).toBeInTheDocument();
      expect(screen.getByText(/R\$\s*420,00/)).toBeInTheDocument();
    });

    it("bloqueia renderização irrestrita de campos sensíveis de segurança (security allowlist test)", () => {
      const maliciousPayloadBefore = {
        name: "Produto Teste",
        passwordHash: "$2a$12$secretpasswordhash",
        apiToken: "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9",
        connectionString: "Server=tcp:db.internal;User Id=sa;Password=secret"
      };

      const maliciousPayloadAfter = {
        name: "Produto Teste Atualizado",
        passwordHash: "$2a$12$newpasswordhash",
        apiToken: "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9_NEW",
        connectionString: "Server=tcp:db.internal;User Id=sa;Password=newsecret"
      };

      render(
        <AuditDiffViewer
          before={maliciousPayloadBefore}
          after={maliciousPayloadAfter}
          canViewCost={true}
        />
      );

      // Name should be displayed semantically
      expect(screen.getByText("Nome do Produto")).toBeInTheDocument();
      expect(screen.getByText("Produto Teste")).toBeInTheDocument();
      expect(screen.getByText("Produto Teste Atualizado")).toBeInTheDocument();

      // Sensitive fields must NEVER be rendered
      expect(screen.queryByText(/secretpasswordhash/)).not.toBeInTheDocument();
      expect(screen.queryByText(/newpasswordhash/)).not.toBeInTheDocument();
      expect(screen.queryByText(/eyJhbGci/)).not.toBeInTheDocument();
      expect(screen.queryByText(/Server=tcp:db\.internal/)).not.toBeInTheDocument();
    });

    it("aplica fail-closed para visualização de custo se canViewCost for false", () => {
      const commercialDiff = {
        price: 200,
        cost: 80
      };

      render(
        <AuditDiffViewer
          before={commercialDiff}
          after={{ price: 250, cost: 95 }}
          canViewCost={false}
        />
      );

      expect(screen.getByText("Preço de Venda")).toBeInTheDocument();
      expect(screen.getAllByText("Sem permissão").length).toBeGreaterThanOrEqual(1);
      expect(screen.queryByText(/R\$\s*80,00/)).not.toBeInTheDocument();
      expect(screen.queryByText(/R\$\s*95,00/)).not.toBeInTheDocument();
    });

    it("exibe restrição de acesso quando usuário não possui admin.audit.view", () => {
      render(
        <ProductAuditTimeline
          productId="prod-123"
          canViewAudit={false}
          canViewCost={false}
        />
      );

      expect(screen.getByText("Acesso Restrito")).toBeInTheDocument();
      expect(screen.getByText(/admin\.audit\.view/)).toBeInTheDocument();
    });
  });
});
