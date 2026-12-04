"use client";

import { useState, useEffect } from "react";
import { toast } from "sonner";
import { ShoppingBag, CheckCircle2, ShieldAlert } from "lucide-react";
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

interface SaleModalProps {
  agreement: ConsignmentAgreementDetail | null;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

interface ItemSaleState {
  itemId: string;
  productName: string;
  availableQuantity: number;
  quantitySold: number;
  unitPrice: number;
}

export function ConsignmentSaleModal({ agreement, isOpen, onClose, onSuccess }: SaleModalProps) {
  const { recordSale } = useConsignmentAgreements();
  const [itemsState, setItemsState] = useState<ItemSaleState[]>([]);

  useEffect(() => {
    if (agreement) {
      setItemsState(
        agreement.items
          .filter(it => it.availableQuantity > 0)
          .map(it => ({
            itemId: it.id,
            productName: it.productName,
            availableQuantity: it.availableQuantity,
            quantitySold: 0,
            unitPrice: it.unitAgreedPrice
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
        return { ...it, quantitySold: valid };
      })
    );
  };

  const totalSaleValue = itemsState.reduce((acc, it) => acc + it.quantitySold * it.unitPrice, 0);
  const totalUnitsSold = itemsState.reduce((acc, it) => acc + it.quantitySold, 0);

  const handleConfirm = async () => {
    const itemsToProcess = itemsState.filter(it => it.quantitySold > 0);
    if (itemsToProcess.length === 0) {
      toast.error("Informe a quantidade vendida de pelo menos um produto.");
      return;
    }

    try {
      await recordSale.mutateAsync({
        id: agreement.id,
        items: itemsToProcess.map(it => ({
          itemId: it.itemId,
          quantitySold: it.quantitySold
        }))
      });

      toast.success("Venda de mercadoria consignada registrada com sucesso!");
      onSuccess();
      onClose();
    } catch (err: any) {
      toast.error(err.message || "Erro ao registrar venda consignada.");
    }
  };

  return (
    <Dialog open={isOpen} onOpenChange={open => !open && onClose()}>
      <DialogContent className="max-w-xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ShoppingBag className="h-5 w-5 text-emerald-600" />
            Registrar Venda de Mercadoria Consignada
          </DialogTitle>
          <DialogDescription>
            Contrato {agreement.agreementNumber} • {agreement.modality === "INBOUND_CONSIGNMENT" ? "Mercadoria de Terceiro" : "Mercadoria Enviada"}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2 text-xs">
          <div className="p-3 bg-emerald-500/10 border border-emerald-500/20 text-emerald-900 dark:text-emerald-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <CheckCircle2 className="h-4 w-4" />
              Operação Comercial & Estoque
            </div>
            <p className="text-[11px] leading-relaxed">
              {agreement.modality === "INBOUND_CONSIGNMENT" ? (
                <>
                  Venda da mercadoria ao consumidor final pelo consignatário (<strong>CFOP 5.115 / 6.115</strong>).
                  Gera pendência de devolução simbólica (<strong>CFOP 5.919 / 6.919</strong>) e faturamento pelo fornecedor.
                </>
              ) : (
                <>
                  Registro da venda efetuada pelo parceiro consignatário.
                  Gera faturamento de venda pelo estabelecimento (<strong>CFOP 5.113 / 6.113</strong>) e recebível.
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
                  <TableHead className="text-center w-28">Qtd Vendida</TableHead>
                  <TableHead className="text-right w-28">Subtotal (R$)</TableHead>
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
                        className="h-8 text-xs text-center font-bold text-emerald-600"
                        value={it.quantitySold}
                        onChange={e => handleUpdate(it.itemId, parseInt(e.target.value) || 0)}
                      />
                    </TableCell>
                    <TableCell className="text-right font-medium">
                      R$ {(it.quantitySold * it.unitPrice).toFixed(2)}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>

          <div className="flex justify-between items-center p-3 bg-muted/30 border rounded-lg">
            <div>
              <span className="font-semibold text-foreground">Total de Unidades Vendidas:</span>
              <span className="ml-2 font-bold text-foreground">{totalUnitsSold} un</span>
            </div>
            <span className="text-base font-bold text-emerald-600">R$ {totalSaleValue.toFixed(2)}</span>
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" size="sm" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            size="sm"
            className="bg-emerald-600 hover:bg-emerald-700"
            disabled={recordSale.isPending || totalUnitsSold === 0}
            onClick={handleConfirm}
          >
            {recordSale.isPending ? "Processando..." : "Confirmar Venda"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
