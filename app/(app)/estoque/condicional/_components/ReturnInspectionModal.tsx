"use client";

import { useState, useEffect } from "react";
import { toast } from "sonner";
import { ArrowDownLeft, AlertTriangle, ShieldCheck, CheckCircle2 } from "lucide-react";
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
import { Textarea } from "@/components/ui/textarea";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useOpticalConditionals, OpticalConditionalDetail } from "@/hooks/useOpticalConditionals";

interface ReturnModalProps {
  conditional: OpticalConditionalDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

interface ItemReturnState {
  itemId: string;
  productName: string;
  pendingQuantity: number;
  returnedQuantity: number;
  damagedQuantity: number;
  inspectionNotes: string;
}

export function ReturnInspectionModal({ conditional, isOpen, onClose, onSuccess }: ReturnModalProps) {
  const { returnConditional } = useOpticalConditionals();
  const [itemsState, setItemsState] = useState<ItemReturnState[]>([]);

  useEffect(() => {
    if (conditional) {
      setItemsState(
        conditional.items
          .filter(it => it.pendingQuantity > 0)
          .map(it => ({
            itemId: it.id,
            productName: it.productName,
            pendingQuantity: it.pendingQuantity,
            returnedQuantity: it.pendingQuantity,
            damagedQuantity: 0,
            inspectionNotes: ""
          }))
      );
    }
  }, [conditional]);

  const handleUpdate = (itemId: string, field: "returned" | "damaged" | "notes", value: any) => {
    setItemsState(prev =>
      prev.map(it => {
        if (it.itemId !== itemId) return it;
        if (field === "notes") return { ...it, inspectionNotes: value };

        const pending = it.pendingQuantity;
        let returned = field === "returned" ? Math.max(0, parseInt(value) || 0) : it.returnedQuantity;
        let damaged = field === "damaged" ? Math.max(0, parseInt(value) || 0) : it.damagedQuantity;

        if (returned + damaged > pending) {
          if (field === "returned") damaged = Math.max(0, pending - returned);
          else returned = Math.max(0, pending - damaged);
        }

        return { ...it, returnedQuantity: returned, damagedQuantity: damaged };
      })
    );
  };

  const handleConfirm = async () => {
    if (!conditional) return;

    const itemsToProcess = itemsState.filter(it => it.returnedQuantity > 0 || it.damagedQuantity > 0);
    if (itemsToProcess.length === 0) {
      toast.error("Informe a quantidade a devolver ou avariada.");
      return;
    }

    try {
      await returnConditional.mutateAsync({
        id: conditional.id,
        items: itemsToProcess.map(it => ({
          itemId: it.itemId,
          returnedQuantity: it.returnedQuantity,
          damagedQuantity: it.damagedQuantity,
          inspectionNotes: it.inspectionNotes
        }))
      });

      toast.success("Devolução e conferência registradas com sucesso no estoque!");
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao registrar devolução.");
    }
  };

  if (!conditional) return null;

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ArrowDownLeft className="h-5 w-5 text-orange-600" />
            Conferência e Devolução de Mercadorias
          </DialogTitle>
          <DialogDescription>
            Condicional {conditional.conditionalNumber} - Depósito: {conditional.warehouseName}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-muted/40 border rounded-lg flex items-start gap-2">
            <ShieldCheck className="h-4 w-4 text-primary shrink-0 mt-0.5" />
            <div className="leading-relaxed">
              <strong>Regra de Saldo:</strong> Armações <em>íntegras</em> retornam diretamente ao saldo disponível.
              Armações <em>avariadas</em> são registradas e direcionadas para saldo bloqueado/avarias.
            </div>
          </div>

          <div className="border rounded-lg overflow-hidden">
            <Table>
              <TableHeader>
                <TableRow className="text-xs">
                  <TableHead>Armação</TableHead>
                  <TableHead className="text-center w-20">Pendente</TableHead>
                  <TableHead className="text-center w-28">Íntegras</TableHead>
                  <TableHead className="text-center w-28">Avariadas</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {itemsState.map(it => (
                  <TableRow key={it.itemId} className="text-xs">
                    <TableCell>
                      <div className="font-semibold">{it.productName}</div>
                      <Input
                        placeholder="Observações da inspeção física..."
                        className="h-7 text-[11px] mt-1"
                        value={it.inspectionNotes}
                        onChange={e => handleUpdate(it.itemId, "notes", e.target.value)}
                      />
                    </TableCell>
                    <TableCell className="text-center font-bold">{it.pendingQuantity}</TableCell>
                    <TableCell className="text-center">
                      <Input
                        type="number"
                        min={0}
                        max={it.pendingQuantity}
                        className="h-8 text-xs text-center font-semibold text-emerald-600"
                        value={it.returnedQuantity}
                        onChange={e => handleUpdate(it.itemId, "returned", e.target.value)}
                      />
                    </TableCell>
                    <TableCell className="text-center">
                      <Input
                        type="number"
                        min={0}
                        max={it.pendingQuantity}
                        className="h-8 text-xs text-center font-semibold text-red-600"
                        value={it.damagedQuantity}
                        onChange={e => handleUpdate(it.itemId, "damaged", e.target.value)}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-orange-600 hover:bg-orange-700"
            disabled={returnConditional.isPending}
            onClick={handleConfirm}
          >
            {returnConditional.isPending ? "Processando..." : "Confirmar Inspeção e Retorno"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
