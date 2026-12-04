"use client";

import { useState, useEffect } from "react";
import { toast } from "sonner";
import { ShoppingBag, CheckCircle2, AlertCircle } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useOpticalConditionals, OpticalConditionalDetail } from "@/hooks/useOpticalConditionals";

interface ConvertModalProps {
  conditional: OpticalConditionalDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

interface ItemConvertState {
  itemId: string;
  productName: string;
  pendingQuantity: number;
  quantityToConvert: number;
  finalSalePrice: number;
}

export function ConvertSaleModal({ conditional, isOpen, onClose, onSuccess }: ConvertModalProps) {
  const { convertToSale } = useOpticalConditionals();
  const [itemsState, setItemsState] = useState<ItemConvertState[]>([]);

  useEffect(() => {
    if (conditional) {
      setItemsState(
        conditional.items
          .filter(it => it.pendingQuantity > 0)
          .map(it => ({
            itemId: it.id,
            productName: it.productName,
            pendingQuantity: it.pendingQuantity,
            quantityToConvert: it.pendingQuantity,
            finalSalePrice: it.referencePrice
          }))
      );
    }
  }, [conditional]);

  const handleUpdate = (itemId: string, field: "qty" | "price", value: any) => {
    setItemsState(prev =>
      prev.map(it => {
        if (it.itemId !== itemId) return it;
        if (field === "qty") {
          const val = Math.max(0, Math.min(it.pendingQuantity, parseInt(value) || 0));
          return { ...it, quantityToConvert: val };
        }
        return { ...it, finalSalePrice: Math.max(0, parseFloat(value) || 0) };
      })
    );
  };

  const totalSale = itemsState.reduce((acc, it) => acc + it.quantityToConvert * it.finalSalePrice, 0);

  const handleConfirm = async () => {
    if (!conditional) return;

    const itemsToProcess = itemsState.filter(it => it.quantityToConvert > 0);
    if (itemsToProcess.length === 0) {
      toast.error("Informe ao menos uma armação para conversão em venda.");
      return;
    }

    try {
      await convertToSale.mutateAsync({
        id: conditional.id,
        items: itemsToProcess.map(it => ({
          itemId: it.itemId,
          quantityToConvert: it.quantityToConvert,
          finalSalePrice: it.finalSalePrice
        }))
      });

      toast.success("Venda comercial efetivada sem duplicidade de baixa física!");
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao converter condicional em venda.");
    }
  };

  if (!conditional) return null;

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ShoppingBag className="h-5 w-5 text-emerald-600" />
            Converter em Venda Definitiva
          </DialogTitle>
          <DialogDescription>
            Condicional {conditional.conditionalNumber} - Cliente: {conditional.customerName}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-emerald-500/10 border border-emerald-500/20 text-emerald-900 dark:text-emerald-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <CheckCircle2 className="h-4 w-4" />
              Invariante de Estoque Garantida
            </div>
            <p className="text-[11px] leading-relaxed">
              As armações selecionadas já tiveram saída física debitada do estoque no momento do despacho.
              Nenhuma segunda dedução física ocorrerá. Apenas a transação comercial será concretizada.
            </p>
          </div>

          <div className="border rounded-lg overflow-hidden">
            <Table>
              <TableHeader>
                <TableRow className="text-xs">
                  <TableHead>Armação</TableHead>
                  <TableHead className="text-center w-20">Pendente</TableHead>
                  <TableHead className="text-center w-24">Comprar</TableHead>
                  <TableHead className="text-right w-28">Preço Final (R$)</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {itemsState.map(it => (
                  <TableRow key={it.itemId} className="text-xs">
                    <TableCell className="font-semibold">{it.productName}</TableCell>
                    <TableCell className="text-center font-bold text-muted-foreground">
                      {it.pendingQuantity}
                    </TableCell>
                    <TableCell className="text-center">
                      <Input
                        type="number"
                        min={0}
                        max={it.pendingQuantity}
                        className="h-8 text-xs text-center font-bold text-emerald-600"
                        value={it.quantityToConvert}
                        onChange={e => handleUpdate(it.itemId, "qty", e.target.value)}
                      />
                    </TableCell>
                    <TableCell className="text-right">
                      <Input
                        type="number"
                        min={0}
                        step={0.01}
                        className="h-8 text-xs text-right font-semibold"
                        value={it.finalSalePrice}
                        onChange={e => handleUpdate(it.itemId, "price", e.target.value)}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>

          <div className="flex justify-between items-center p-3 bg-muted/30 border rounded-lg">
            <span className="font-semibold text-foreground">Valor Total da Venda:</span>
            <span className="text-base font-bold text-emerald-600">R$ {totalSale.toFixed(2)}</span>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-emerald-600 hover:bg-emerald-700"
            disabled={convertToSale.isPending}
            onClick={handleConfirm}
          >
            {convertToSale.isPending ? "Processando..." : "Confirmar Venda Definitiva"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
