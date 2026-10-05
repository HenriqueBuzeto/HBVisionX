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
import { MasterDataEditDrawer } from "@/components/master-data/MasterDataEditDrawer";

interface SectionEditDrawerProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  isDirty?: boolean;
  isSaving?: boolean;
  onSave: () => void | Promise<void>;
  children: React.ReactNode;
  widthClassName?: string;
}

export const SectionEditDrawer: React.FC<SectionEditDrawerProps> = ({
  open,
  onOpenChange,
  title,
  description,
  isDirty = false,
  isSaving = false,
  onSave,
  children,
  widthClassName = "sm:max-w-xl"
}) => {
  const [showDiscardAlert, setShowDiscardAlert] = useState(false);

  const handleRequestClose = (nextOpen: boolean) => {
    if (!nextOpen && isDirty) {
      setShowDiscardAlert(true);
    } else {
      onOpenChange(nextOpen);
    }
  };

  return (
    <>
      <MasterDataEditDrawer
        open={open}
        onOpenChange={handleRequestClose}
        title={title}
        description={description}
        isSaving={isSaving}
        onSave={onSave}
        onCancel={() => handleRequestClose(false)}
        className={widthClassName}
      >
        {children}
      </MasterDataEditDrawer>

      <Dialog open={showDiscardAlert} onOpenChange={setShowDiscardAlert}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-sm font-semibold text-foreground">
              Descartar alterações?
            </DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1.5 leading-relaxed">
              Você possui edições não salvas nesta seção. Se fechar agora, todas as modificações recentes serão perdidas.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              size="sm"
              type="button"
              onClick={() => setShowDiscardAlert(false)}
              className="h-8 text-xs"
            >
              Continuar editando
            </Button>
            <Button
              variant="destructive"
              size="sm"
              type="button"
              onClick={() => {
                setShowDiscardAlert(false);
                onOpenChange(false);
              }}
              className="h-8 text-xs"
            >
              Descartar alterações
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
};
