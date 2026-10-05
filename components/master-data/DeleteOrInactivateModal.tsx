"use client";

import React from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { AlertTriangle, PowerOff, Trash2 } from "lucide-react";

interface DeleteOrInactivateModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  entityName: string; // Ex: "Marca", "Modelo"
  recordName: string; // Ex: "Ray-Ban"
  isInUse?: boolean;
  onInactivate: () => void | Promise<void>;
  onDelete?: () => void | Promise<void>;
  isProcessing?: boolean;
  canManage?: boolean;
}

export const DeleteOrInactivateModal: React.FC<DeleteOrInactivateModalProps> = ({
  open,
  onOpenChange,
  entityName,
  recordName,
  isInUse = false,
  onInactivate,
  onDelete,
  isProcessing = false,
  canManage = true
}) => {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <div className="flex items-center gap-2 text-amber-600 dark:text-amber-500">
            <AlertTriangle className="h-5 w-5" />
            <DialogTitle className="text-sm font-semibold">
              {isInUse ? `Inativar ${entityName}` : `Excluir ou Inativar ${entityName}`}
            </DialogTitle>
          </div>
          <DialogDescription className="text-xs text-muted-foreground pt-1.5 leading-relaxed">
            {isInUse ? (
              <>
                O cadastro <strong className="text-foreground">&quot;{recordName}&quot;</strong> já está sendo utilizado por produtos do catálogo e não pode ser excluído permanentemente.
                Inative-o para impedir novos usos sem perder o histórico existente.
              </>
            ) : (
              <>
                Deseja inativar ou excluir definitivamente o cadastro <strong className="text-foreground">&quot;{recordName}&quot;</strong>?
                Registros inativados podem ser reativados a qualquer momento.
              </>
            )}
          </DialogDescription>
        </DialogHeader>

        <DialogFooter className="mt-4 flex flex-col sm:flex-row items-center justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => onOpenChange(false)}
            disabled={isProcessing}
            className="h-8 text-xs w-full sm:w-auto"
          >
            Cancelar
          </Button>

          {!isInUse && onDelete && (
            <Button
              type="button"
              variant="destructive"
              size="sm"
              onClick={async () => {
                await onDelete();
                onOpenChange(false);
              }}
              disabled={isProcessing || !canManage}
              className="h-8 text-xs gap-1.5 w-full sm:w-auto"
            >
              <Trash2 className="h-3.5 w-3.5" />
              Excluir Registro
            </Button>
          )}

          <Button
            type="button"
            variant="default"
            size="sm"
            onClick={async () => {
              await onInactivate();
              onOpenChange(false);
            }}
            disabled={isProcessing || !canManage}
            className="h-8 text-xs gap-1.5 w-full sm:w-auto"
          >
            <PowerOff className="h-3.5 w-3.5" />
            Inativar Cadastro
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};
