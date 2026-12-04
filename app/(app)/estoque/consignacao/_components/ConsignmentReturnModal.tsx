"use client";

import { useState, useEffect } from "react";
import { toast } from "sonner";
import { ArrowDownLeft, CheckCircle2, ShieldCheck } from "lucide-react";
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
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useConsignmentAgreements, ConsignmentAgreementDetail } from "@/hooks/useConsignmentAgreements";

interface ReturnModalProps {
  agreement: ConsignmentAgreementDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

interface ItemReturnState {
  itemId: string;
  productName: string;
  availableQuantity: number;
  quantityReturned: number;
}

export function ConsignmentReturnModal({ agreement, isOpen, onClose, onSuccess }: ReturnModalProps) {
  const { recordReturn } = useConsignmentAgreements();
  const [itemsState, setItemsState] = useState<ItemReturnState[]>([]);

  useEffect(() => {
    if (agreement) {
      setItemsState(
        agreement.items
          .filter(it => it.availableQuantity > 0)
          .map(it => ({
            itemId: it.id,
            productName: it.productName,
            availableQuantity: it.availableQuantity,
            quantityReturned: 0
          }))
      );
    }
  }, [agreement]);

  if (!agreement) return null;

  const handleUpdate = (itemId: string, qty: number) => {
    setItemsState(prev =>
      prev.map(it => {
        if (it.itemId !== itemId) return it;
        const valid = Math.max(0, Math.min(it.availableQuantity, qty));
        return { ...it, quantityReturned: valid };
      })
    );
  };

  const totalUnitsReturned = itemsState.reduce((acc, it) => acc + it.quantityReturned, 0);

  const handleConfirm = async () => {
    const itemsToProcess = itemsState.filter(it => it.quantityReturned > 0);
    if (itemsToProcess.length === 0) {
      toast.error("Informe a quantidade a devolver de pelo menos um produto.");
      return;
    }

    try {
      await recordReturn.mutateAsync({
        id: agreement.id,
        items: itemsToProcess.map(it => ({
          itemId: it.itemId,
          quantityReturned: it.quantityReturned
        }))
      });

      toast.success(
        agreement.modality === "INBOUND_CONSIGNMENT"
          ? "Devolução ao fornecedor registrada com sucesso (CFOP 5.918 / 6.918)!"
          : "Retorno físico de mercadoria própria recebido e reintegrado ao estoque disponível!"
      );
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao registrar devolução consignada.");
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ArrowDownLeft className="h-5 w-5 text-orange-600" />
            Devolução Física de Mercadoria Consignada
          </DialogTitle>
          <DialogDescription>
            Contrato {agreement.agreementNumber} • {agreement.modality === "INBOUND_CONSIGNMENT" ? "Retorno ao Fornecedor" : "Retorno do Parceiro"}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-orange-500/10 border border-orange-500/20 text-orange-900 dark:text-orange-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <ShieldCheck className="h-4 w-4" />
              Movimentação Física e Fiscal
            </div>
            <p className="text-[11px] leading-relaxed">
              {agreement.modality === "INBOUND_CONSIGNMENT" ? (
                <>
                  As mercadorias sairão do depósito <em>{agreement.warehouseName}</em> extinguindo a responsabilidade de custódia
                  (CFOP 5.918 / 6.918).
                </>
              ) : (
                <>
                  As mercadorias retornam ao depósito <em>{agreement.warehouseName}</em> e voltam a compor o saldo livre para venda
                  (CFOP 1.918 / 2.918).
                </>
              )}
            </p>
          </div>

          <div className="border rounded-lg overflow-hidden">
            <Table>
              <TableHeader>
                <TableRow className="text-xs">
                  <TableHead>Produto</TableHead>
                  <TableHead className="text-center w-24">Saldo Custódia</TableHead>
                  <TableHead className="text-center w-28">Qtd a Devolver</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {itemsState.map(it => (
                  <TableRow key={it.itemId} className="text-xs">
                    <TableCell className="font-semibold">{it.productName}</TableCell>
                    <TableCell className="text-center font-bold text-muted-foreground">
                      {it.availableQuantity}
                    </TableCell>
                    <TableCell className="text-center">
                      <Input
                        type="number"
                        min={0}
                        max={it.availableQuantity}
                        className="h-8 text-xs text-center font-bold text-orange-600"
                        value={it.quantityReturned}
                        onChange={e => handleUpdate(it.itemId, parseInt(e.target.value) || 0)}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>

          <div className="flex justify-between items-center p-3 bg-muted/30 border rounded-lg">
            <span className="font-semibold text-foreground">Total de Peças a Devolver:</span>
            <span className="text-base font-bold text-orange-600">{totalUnitsReturned} un</span>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-orange-600 hover:bg-orange-700"
            disabled={recordReturn.isPending || totalUnitsReturned === 0}
            onClick={handleConfirm}
          >
            {recordReturn.isPending ? "Processando..." : "Confirmar Devolução"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
