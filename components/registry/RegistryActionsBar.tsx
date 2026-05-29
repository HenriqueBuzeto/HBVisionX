"use client";

import type { RegistryActionsBarProps } from "./registryTypes";
import { Button } from "@/components/ui/button";
import {
  ArrowLeft,
  Copy,
  Trash2,
  Save,
  Plus,
} from "lucide-react";

export function RegistryActionsBar({
  onNew,
  onSave,
  onSaveAndContinue,
  onToggleActive,
  onDelete,
  onDuplicate,
  onBack,
  isSaving,
  isDeleting
}: RegistryActionsBarProps) {
  return (
    <div className="flex flex-wrap items-center gap-2 justify-end">
      {onBack ? (
        <Button variant="ghost" size="icon" onClick={onBack} aria-label="Voltar">
          <ArrowLeft className="h-4 w-4" />
        </Button>
      ) : null}

      {onNew ? (
        <Button
          onClick={onNew}
          className="relative overflow-hidden bg-gradient-to-b from-[#fb923c] to-[#f97316] text-white shadow-[0_10px_28px_rgba(249,115,22,0.24)] hover:-translate-y-[1px] hover:shadow-[0_14px_34px_rgba(249,115,22,0.28)] active:translate-y-[0.5px] active:scale-[0.995] before:absolute before:inset-0 before:bg-[radial-gradient(closest-side,rgba(255,255,255,0.42),transparent_70%)] before:opacity-0 hover:before:opacity-100 before:transition-opacity before:duration-200"
        >
          <Plus className="mr-2 h-4 w-4" />
          Novo
        </Button>
      ) : null}

      {onSave ? (
        <Button
          onClick={onSave}
          disabled={isSaving}
          className="relative overflow-hidden bg-gradient-to-b from-[#fb923c] to-[#f97316] text-white shadow-[0_10px_28px_rgba(249,115,22,0.24)] hover:-translate-y-[1px] hover:shadow-[0_14px_34px_rgba(249,115,22,0.28)] active:translate-y-[0.5px] active:scale-[0.995] before:absolute before:inset-0 before:bg-[radial-gradient(closest-side,rgba(255,255,255,0.42),transparent_70%)] before:opacity-0 hover:before:opacity-100 before:transition-opacity before:duration-200"
        >
          <Save className="mr-2 h-4 w-4" />
          {isSaving ? "Salvando..." : "Salvar"}
        </Button>
      ) : null}

      {onSaveAndContinue ? (
        <Button
          variant="outline"
          onClick={onSaveAndContinue}
          disabled={isSaving}
          className="border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
        >
          Salvar e continuar
        </Button>
      ) : null}

      {onToggleActive ? (
        <Button
          variant="outline"
          onClick={onToggleActive}
          className="border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
        >
          Inativar/Ativar
        </Button>
      ) : null}

      {onDuplicate ? (
        <Button
          variant="outline"
          onClick={() => onDuplicate()}
          className="border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
        >
          <Copy className="mr-2 h-4 w-4" />
          Duplicar
        </Button>
      ) : null}

      {onDelete ? (
        <Button
          variant="destructive"
          onClick={() => onDelete()}
          disabled={isDeleting}
          className="gap-2 active:translate-y-[0.5px] active:scale-[0.995]"
        >
          <Trash2 className="h-4 w-4" />
          {isDeleting ? "Excluindo..." : "Excluir"}
        </Button>
      ) : null}
    </div>
  );
}

