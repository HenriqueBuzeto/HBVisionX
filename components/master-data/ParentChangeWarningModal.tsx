"use client";

import React, { useState } from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { AlertCircle, ArrowRight, Trash2 } from "lucide-react";

interface ParentChangeWarningModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  parentLabel: string; // Ex: "Marca"
  childLabel: string; // Ex: "Modelo"
  currentParentName: string; // Ex: "Ray-Ban"
  newParentName: string; // Ex: "Oakley"
  currentChildName: string; // Ex: "RB3300"
  onConfirmChangeAndClearChild: () => void;
  onCancel: () => void;
}

export const ParentChangeWarningModal: React.FC<ParentChangeWarningModalProps> = ({
  open,
  onOpenChange,
  parentLabel,
  childLabel,
  currentParentName,
  newParentName,
  currentChildName,
  onConfirmChangeAndClearChild,
  onCancel
}) => {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <div className="flex items-center gap-2 text-amber-600 dark:text-amber-500">
            <AlertCircle className="h-5 w-5" />
            <DialogTitle className="text-sm font-semibold">
              Incompatibilidade de {childLabel}
            </DialogTitle>
          </div>
          <DialogDescription className="text-xs text-muted-foreground pt-1.5 leading-relaxed">
            O {childLabel.toLowerCase()} <strong className="text-foreground">&quot;{currentChildName}&quot;</strong> pertence à {parentLabel.toLowerCase()} <strong className="text-foreground">&quot;{currentParentName}&quot;</strong>.
            Ao alterar a {parentLabel.toLowerCase()} para <strong className="text-foreground">&quot;{newParentName}&quot;</strong>, o {childLabel.toLowerCase()} atual não será mais compatível.
          </DialogDescription>
        </DialogHeader>

        <div className="rounded-md border border-amber-200 dark:border-amber-900/60 bg-amber-50/70 dark:bg-amber-950/20 p-3 text-xs text-amber-900 dark:text-amber-200 space-y-1">
          <p className="font-medium">O que você deseja fazer?</p>
          <p className="text-[11px] text-muted-foreground">
            Para manter a integridade do catálogo, você deve escolher um novo {childLabel.toLowerCase()} ou remover o vínculo existente.
          </p>
        </div>

        <DialogFooter className="mt-4 flex flex-col sm:flex-row gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              onCancel();
              onOpenChange(false);
            }}
            className="h-8 text-xs"
          >
            Manter {parentLabel} Anterior
          </Button>
          <Button
            type="button"
            variant="default"
            size="sm"
            onClick={() => {
              onConfirmChangeAndClearChild();
              onOpenChange(false);
            }}
            className="h-8 text-xs gap-1.5"
          >
            <ArrowRight className="h-3.5 w-3.5" />
            Alterar e Selecionar Novo {childLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};
