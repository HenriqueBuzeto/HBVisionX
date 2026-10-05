import React, { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  addBarcodeSchema,
  type AddBarcodeFormValues
} from "@/features/registry/entities/produtos/sectionalSchemas";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Plus, Trash, Barcode as BarcodeIcon, Loader2, Star } from "lucide-react";
import type { ProdutoBarcodeItem } from "@/features/registry/entities/produtos/types";

interface SectionalBarcodesPanelProps {
  productId: string;
  barcodes?: ProdutoBarcodeItem[];
  onAddBarcode: (dto: { barcode: string; type?: string; isPrimary: boolean }) => Promise<void>;
  onDeleteBarcode: (barcodeId: string) => Promise<void>;
  canEdit: boolean;
}

export const SectionalBarcodesPanel: React.FC<SectionalBarcodesPanelProps> = ({
  productId,
  barcodes = [],
  onAddBarcode,
  onDeleteBarcode,
  canEdit
}) => {
  const [showAddDialog, setShowAddDialog] = useState(false);
  const [barcodeToDelete, setBarcodeToDelete] = useState<ProdutoBarcodeItem | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  const {
    register,
    handleSubmit,
    setValue,
    watch,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<AddBarcodeFormValues>({
    resolver: zodResolver(addBarcodeSchema),
    defaultValues: {
      barcode: "",
      type: "gtin_13",
      isPrimary: barcodes.length === 0
    }
  });

  const handleCreate = async (values: AddBarcodeFormValues) => {
    await onAddBarcode({
      barcode: values.barcode.trim(),
      type: values.type,
      isPrimary: values.isPrimary
    });
    reset();
    setShowAddDialog(false);
  };

  const handleConfirmDelete = async () => {
    if (!barcodeToDelete?.id) return;
    setIsDeleting(true);
    try {
      await onDeleteBarcode(barcodeToDelete.id);
      setBarcodeToDelete(null);
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <div className="space-y-4" data-testid="section-barcodes">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2">
          <BarcodeIcon className="h-4 w-4 text-orange-600" />
          <h3 className="text-xs font-bold uppercase tracking-wider text-slate-600">
            Códigos de Barras Vinculados ({barcodes.length})
          </h3>
        </div>
        {canEdit && (
          <Button
            type="button"
            size="sm"
            variant="outline"
            className="h-8 gap-1.5 text-xs font-semibold rounded-xl border-slate-200 hover:bg-slate-50"
            onClick={() => {
              reset({
                barcode: "",
                type: "gtin_13",
                isPrimary: barcodes.length === 0
              });
              setShowAddDialog(true);
            }}
          >
            <Plus className="h-3.5 w-3.5" />
            Adicionar Código de Barras
          </Button>
        )}
      </div>

      <div className="rounded-xl border border-slate-200 bg-white overflow-hidden">
        {barcodes.length > 0 ? (
          <div className="overflow-x-auto">
            <table className="w-full text-xs">
              <thead>
                <tr className="border-b border-slate-100 bg-slate-50/80 text-[10px] font-bold uppercase tracking-wider text-slate-500 text-left">
                  <th className="py-2.5 px-4">Código (GTIN/EAN)</th>
                  <th className="py-2.5 px-4">Tipo Padrão</th>
                  <th className="py-2.5 px-4 text-center">Primário</th>
                  {canEdit && <th className="py-2.5 px-4 text-right">Ações</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {barcodes.map((b, idx) => (
                  <tr key={b.id || idx} className="hover:bg-slate-50/60 transition-colors">
                    <td className="py-2.5 px-4 font-mono font-bold text-slate-900">
                      {b.barcode}
                    </td>
                    <td className="py-2.5 px-4 uppercase text-[11px] text-slate-500">
                      {b.type || "GTIN-13"}
                    </td>
                    <td className="py-2.5 px-4 text-center">
                      {b.isPrimary ? (
                        <span className="inline-flex items-center gap-1 rounded-md bg-amber-50 px-2 py-0.5 text-[10px] font-bold text-amber-700 border border-amber-200">
                          <Star className="h-3 w-3 fill-amber-500 text-amber-500" />
                          Primário
                        </span>
                      ) : (
                        <span className="text-[11px] text-slate-400">—</span>
                      )}
                    </td>
                    {canEdit && (
                      <td className="py-2.5 px-4 text-right">
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          className="h-7 w-7 p-0 text-slate-400 hover:text-rose-600 rounded-lg"
                          onClick={() => setBarcodeToDelete(b)}
                          title="Excluir código de barras"
                          disabled={!b.id}
                        >
                          <Trash className="h-3.5 w-3.5" />
                        </Button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="py-8 px-4 text-center text-xs text-slate-400">
            Nenhum código de barras cadastrado.
          </div>
        )}
      </div>

      {/* Dialog Adicionar Barcode com Validação GS1 */}
      <Dialog open={showAddDialog} onOpenChange={setShowAddDialog}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle>Adicionar Código de Barras</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1">
              Cadastre um código GTIN/EAN com dígito verificador GS1 válido.
            </DialogDescription>
          </DialogHeader>

          <form onSubmit={handleSubmit(handleCreate)} className="space-y-4 pt-2">
            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Código de Barras (GTIN-8, 12, 13 ou 14) <span className="text-destructive">*</span>
              </label>
              <Input
                {...register("barcode")}
                placeholder="Ex: 7891234567890"
                className="h-8 text-xs font-mono"
                disabled={isSubmitting}
              />
              {errors.barcode && (
                <span className="text-[11px] text-destructive mt-1 block">
                  {errors.barcode.message}
                </span>
              )}
            </div>

            <div className="flex items-center gap-2 pt-1">
              <input
                type="checkbox"
                id="isPrimary"
                {...register("isPrimary")}
                className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                disabled={isSubmitting}
              />
              <label htmlFor="isPrimary" className="text-xs font-medium text-foreground cursor-pointer">
                Definir como código de barras primário do produto
              </label>
            </div>

            <DialogFooter className="mt-4 flex items-center justify-end gap-2">
              <Button
                type="button"
                variant="outline"
                disabled={isSubmitting}
                onClick={() => setShowAddDialog(false)}
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? (
                  <>
                    <Loader2 className="h-3.5 w-3.5 animate-spin mr-1.5" />
                    Salvando...
                  </>
                ) : (
                  "Adicionar Código"
                )}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* Dialog Confirmar Exclusão de Barcode */}
      <Dialog
        open={Boolean(barcodeToDelete)}
        onOpenChange={(open) => {
          if (!open && !isDeleting) setBarcodeToDelete(null);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-destructive font-semibold">Excluir Código de Barras</DialogTitle>
            <DialogDescription className="text-sm text-muted-foreground pt-2">
              Deseja remover o código de barras <strong className="text-foreground font-mono">{barcodeToDelete?.barcode}</strong> deste produto?
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              disabled={isDeleting}
              onClick={() => setBarcodeToDelete(null)}
            >
              Cancelar
            </Button>
            <Button
              type="button"
              variant="destructive"
              disabled={isDeleting}
              onClick={handleConfirmDelete}
            >
              {isDeleting ? "Excluindo..." : "Sim, excluir"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
};
