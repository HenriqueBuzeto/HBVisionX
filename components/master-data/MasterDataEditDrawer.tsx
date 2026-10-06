"use client";

import React, { ReactNode } from "react";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle
} from "@/components/ui/sheet";
import { Button } from "@/components/ui/button";
import { Loader2 } from "lucide-react";
import { cn } from "@/lib/utils";

interface MasterDataEditDrawerProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  children: ReactNode;
  onSave: () => void | Promise<void>;
  onCancel?: () => void;
  isSaving?: boolean;
  saveLabel?: string;
  cancelLabel?: string;
  canSave?: boolean;
  className?: string;
}

export const MasterDataEditDrawer: React.FC<MasterDataEditDrawerProps> = ({
  open,
  onOpenChange,
  title,
  description,
  children,
  onSave,
  onCancel,
  isSaving = false,
  saveLabel = "Salvar alterações",
  cancelLabel = "Cancelar",
  canSave = true,
  className
}) => {
  const handleCancel = () => {
    if (onCancel) {
      onCancel();
    }
    onOpenChange(false);
  };

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        side="right"
        className={cn(
          "flex flex-col w-full sm:max-w-md p-0 shadow-2xl border-l bg-background",
          className
        )}
      >
        {/* Header */}
        <SheetHeader className="p-5 border-b border-slate-100 shrink-0 bg-slate-50/50">
          <SheetTitle className="text-base font-bold text-slate-900 tracking-tight">{title}</SheetTitle>
          {description && (
            <SheetDescription className="text-xs text-slate-500 mt-1">
              {description}
            </SheetDescription>
          )}
        </SheetHeader>

        {/* Scrollable Body */}
        <div className="flex-1 overflow-y-auto p-5 space-y-4 text-xs">
          {children}
        </div>

        {/* Sticky Footer */}
        <SheetFooter className="p-4 border-t border-slate-100 bg-slate-50/70 shrink-0 flex flex-row items-center justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={handleCancel}
            disabled={isSaving}
            className="h-9 px-3.5 text-xs text-slate-700 border-slate-300 hover:bg-slate-50"
          >
            {cancelLabel}
          </Button>
          <Button
            type="button"
            size="sm"
            onClick={onSave}
            disabled={isSaving || !canSave}
            className="h-9 px-4 text-xs font-semibold gap-1.5 shadow-sm"
          >
            {isSaving && <Loader2 className="h-3.5 w-3.5 animate-spin" />}
            {saveLabel}
          </Button>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
};
