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
import { AlertTriangle, RefreshCw } from "lucide-react";

interface ConcurrencyConflictDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onReload: () => void | Promise<void>;
  message?: string;
  isReloading?: boolean;
}

export const ConcurrencyConflictDialog: React.FC<ConcurrencyConflictDialogProps> = ({
  open,
  onOpenChange,
  onReload,
  message,
  isReloading = false
}) => {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-md">
        <DialogHeader>
          <div className="flex items-center gap-2 text-amber-600 dark:text-amber-500 font-semibold">
            <AlertTriangle className="h-5 w-5" />
            <DialogTitle>Conflito de Edição Concorrente (HTTP 409)</DialogTitle>
          </div>
          <DialogDescription className="text-sm text-muted-foreground pt-2 leading-relaxed">
            {message || "Este produto foi modificado por outro usuário enquanto você realizava alterações. Para evitar sobrescrita indevida de dados, é necessário recarregar a versão mais recente do servidor."}
          </DialogDescription>
        </DialogHeader>
        <DialogFooter className="mt-4 flex items-center justify-end gap-2">
          <Button
            variant="outline"
            disabled={isReloading}
            onClick={() => onOpenChange(false)}
            type="button"
          >
            Fechar
          </Button>
          <Button
            variant="default"
            disabled={isReloading}
            onClick={async () => {
              await onReload();
              onOpenChange(false);
            }}
            className="gap-1.5"
            type="button"
          >
            <RefreshCw className={`h-4 w-4 ${isReloading ? "animate-spin" : ""}`} />
            {isReloading ? "Recarregando..." : "Recarregar dados mais recentes"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};
