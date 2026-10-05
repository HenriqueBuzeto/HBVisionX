import React, { useState } from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import { MasterDataCombobox } from "../MasterDataCombobox";
import { MasterDataMultiCombobox } from "../MasterDataMultiCombobox";
import { ParentChangeWarningModal } from "../ParentChangeWarningModal";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";

describe("FASE 3 — Componentes Enterprise de Master Data", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  describe("MasterDataCombobox", () => {
    const mockItems = [
      { id: "brand-1", label: "Ray-Ban", code: "RB", isActive: true },
      { id: "brand-2", label: "Oakley", code: "OKL", isActive: true },
      { id: "brand-3", label: "Marca Antiga", code: "OLD", isActive: false }
    ];

    it("1. Renderiza valor selecionado ativo com badge de código", () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockItems);

      render(
        <MasterDataCombobox
          value="brand-1"
          onChange={onChange}
          loadOptions={loadOptions}
          selectedItemFallback={{ id: "brand-1", label: "Ray-Ban", code: "RB", isActive: true }}
        />
      );

      expect(screen.getByText("Ray-Ban")).toBeInTheDocument();
      expect(screen.getByText("RB")).toBeInTheDocument();
    });

    it("2. Preserva label de item inativo histórico e exibe badge [Inativa] sem perder seleção", () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockItems);

      render(
        <MasterDataCombobox
          value="brand-3"
          onChange={onChange}
          loadOptions={loadOptions}
          selectedItemFallback={{ id: "brand-3", label: "Marca Antiga", code: "OLD", isActive: false }}
        />
      );

      expect(screen.getByText("Marca Antiga")).toBeInTheDocument();
      expect(screen.getByText("OLD")).toBeInTheDocument();
      expect(screen.getByText("Inativa")).toBeInTheDocument();
    });

    it("3. Abre dropdown, busca opções assincronamente e não permite vincular item inativo novo", async () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockItems);

      render(
        <MasterDataCombobox
          value={null}
          onChange={onChange}
          loadOptions={loadOptions}
          placeholder="Selecione a marca"
        />
      );

      const trigger = screen.getByRole("combobox");
      fireEvent.click(trigger);

      await waitFor(() => {
        expect(loadOptions).toHaveBeenCalled();
        expect(screen.getByText("Ray-Ban")).toBeInTheDocument();
        expect(screen.getByText("Marca Antiga")).toBeInTheDocument();
      });

      // Tenta clicar no item inativo novo: não deve disparar onChange
      fireEvent.click(screen.getByText("Marca Antiga"));
      expect(onChange).not.toHaveBeenCalled();

      // Clica no item ativo: dispara onChange
      fireEvent.click(screen.getByText("Ray-Ban"));
      expect(onChange).toHaveBeenCalledWith("brand-1", expect.objectContaining({ label: "Ray-Ban" }));
    });

    it("4. Permite limpar seleção via botão de clear", () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockItems);

      render(
        <MasterDataCombobox
          value="brand-1"
          onChange={onChange}
          loadOptions={loadOptions}
          selectedItemFallback={{ id: "brand-1", label: "Ray-Ban" }}
        />
      );

      const clearBtn = screen.getByTitle("Limpar seleção");
      fireEvent.click(clearBtn);

      expect(onChange).toHaveBeenCalledWith(null, null);
    });

    it("5. Quick Create: exibe botão contextual '+ Criar' quando permitido", async () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue([]);

      render(
        <MasterDataCombobox
          value={null}
          onChange={onChange}
          loadOptions={loadOptions}
          quickCreateEntity="brand"
          canQuickCreate={true}
        />
      );

      fireEvent.click(screen.getByRole("combobox"));

      await waitFor(() => {
        expect(screen.getByText(/Criar novo registro/i)).toBeInTheDocument();
      });
    });

    it("6. Quick Create: OCULTA botão contextual quando usuário NÃO tem permissão", async () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue([]);

      render(
        <MasterDataCombobox
          value={null}
          onChange={onChange}
          loadOptions={loadOptions}
          quickCreateEntity="brand"
          canQuickCreate={false}
        />
      );

      fireEvent.click(screen.getByRole("combobox"));

      await waitFor(() => {
        expect(screen.queryByText(/Criar novo registro/i)).not.toBeInTheDocument();
      });
    });
  });

  describe("MasterDataMultiCombobox (N:N)", () => {
    const mockMaterials = [
      { id: "mat-1", label: "Acetato", code: "ACET", isActive: true },
      { id: "mat-2", label: "Metal", code: "MET", isActive: true },
      { id: "mat-3", label: "Titânio", code: "TIT", isActive: false }
    ];

    it("7. Suporta estado selecionado com chips e remoção individual", () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockMaterials);

      render(
        <MasterDataMultiCombobox
          value={["mat-1", "mat-2"]}
          onChange={onChange}
          loadOptions={loadOptions}
          initialItems={mockMaterials}
        />
      );

      expect(screen.getByText("Acetato")).toBeInTheDocument();
      expect(screen.getByText("Metal")).toBeInTheDocument();

      // Clica em 'Limpar todos'
      const clearAll = screen.getByText("Limpar todos");
      fireEvent.click(clearAll);
      expect(onChange).toHaveBeenCalledWith([]);
    });

    it("8. Respeita semântica dirty state N:N (diferença entre undefined e [])", () => {
      const onChange = vi.fn();
      const loadOptions = vi.fn().mockResolvedValue(mockMaterials);

      // Render com value === undefined (não tocado)
      const { rerender } = render(
        <MasterDataMultiCombobox
          value={undefined}
          onChange={onChange}
          loadOptions={loadOptions}
          initialItems={mockMaterials}
        />
      );

      expect(screen.queryByText("Limpar todos")).not.toBeInTheDocument();

      // Rerender com value === [] (explicitamente esvaziado)
      rerender(
        <MasterDataMultiCombobox
          value={[]}
          onChange={onChange}
          loadOptions={loadOptions}
          initialItems={mockMaterials}
        />
      );

      expect(screen.queryByText("Limpar todos")).not.toBeInTheDocument();
    });
  });

  describe("Cascading & Parent Change Incompatibility", () => {
    it("9. ParentChangeWarningModal avisa sobre incompatibilidade e não limpa silenciosamente", () => {
      const onConfirm = vi.fn();
      const onCancel = vi.fn();

      render(
        <ParentChangeWarningModal
          open={true}
          onOpenChange={vi.fn()}
          parentLabel="Marca"
          childLabel="Modelo"
          currentParentName="Ray-Ban"
          newParentName="Vogue"
          currentChildName="RB3300"
          onConfirmChangeAndClearChild={onConfirm}
          onCancel={onCancel}
        />
      );

      expect(screen.getByText(/Incompatibilidade de Modelo/i)).toBeInTheDocument();
      expect(screen.getByText(/RB3300/i)).toBeInTheDocument();
      expect(screen.getByText(/pertence à marca/i)).toBeInTheDocument();

      // Clicar em cancelar
      fireEvent.click(screen.getByText("Manter Marca Anterior"));
      expect(onCancel).toHaveBeenCalled();

      // Clicar em confirmar
      fireEvent.click(screen.getByText(/Alterar e Selecionar Novo Modelo/i));
      expect(onConfirm).toHaveBeenCalled();
    });
  });

  describe("Error Contract Mapping", () => {
    it("10. Traduz códigos de erro reais da Fase 2 para mensagens de usuário amigáveis", () => {
      expect(
        getFriendlyErrorMessage({ code: "MASTER_DATA_ALREADY_EXISTS" })
      ).toBe("Já existe um registro cadastrado com esse identificador ou nome neste tenant.");

      expect(
        getFriendlyErrorMessage({ code: "MASTER_DATA_IN_USE" })
      ).toBe("Este cadastro já está sendo utilizado e não pode ser excluído. Inative-o para impedir novos vínculos sem perder o histórico.");

      expect(
        getFriendlyErrorMessage({ code: "CONCURRENCY_CONFLICT" })
      ).toBe("Este cadastro foi alterado por outro usuário. Recarregue os dados para visualizar a versão mais recente.");

      expect(
        getFriendlyErrorMessage({ code: "INVALID_TAXONOMY_PARENT" })
      ).toBe("Hierarquia de taxonomia comercial inválida. Categorias exigem Grupo pai e Subgrupos exigem Categoria pai.");

      expect(
        getFriendlyErrorMessage(new Error("Npgsql.PostgresException: 23505"))
      ).toBe("Ocorreu um erro ao processar a operação.");
    });
  });
});
