"use client";

import { Input } from "@/components/ui/input";
import { PurchaseReceiptData } from "../purchase-receipt-types";

interface Props {
  data: PurchaseReceiptData;
  onChange: (updated: Partial<PurchaseReceiptData>) => void;
}

export function ReceiptDocumentStep({ data, onChange }: Props) {
  return (
    <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-6">
      <div>
        <h2 className="text-sm font-bold text-foreground">Identificação e Cabeçalho</h2>
        <p className="text-muted-foreground text-xs">Insira os dados identificadores do documento fiscal ou comercial de origem.</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {data.sourceType === "PURCHASE_ORDER" ? (
          <div>
            <label className="text-muted-foreground block mb-1">Pedido de Compra (ID ou Número) *</label>
            <Input
              value={data.purchaseOrderId || ""}
              onChange={(e) => {
                const poId = e.target.value;
                onChange({
                  purchaseOrderId: poId,
                  // Auto-populate some sample items for simulation/conferência step
                  items: poId ? [
                    {
                      productId: "11111111-1111-1111-1111-111111111111",
                      description: "Lente Zeiss Single Vision 1.6 Duravision",
                      purchaseUnitOfMeasure: "CX",
                      stockUnitOfMeasure: "UN",
                      conversionFactor: 12,
                      quantityPhysicallyReceived: 0,
                      quantityInStockUnit: 0,
                      expectedUnitCost: 145.00,
                      dispositions: []
                    },
                    {
                      productId: "22222222-2222-2222-2222-222222222222",
                      description: "Armação Ray-Ban Clubmaster RX5154",
                      purchaseUnitOfMeasure: "UN",
                      stockUnitOfMeasure: "UN",
                      conversionFactor: 1,
                      quantityPhysicallyReceived: 0,
                      quantityInStockUnit: 0,
                      expectedUnitCost: 450.00,
                      dispositions: []
                    }
                  ] : []
                });
              }}
              placeholder="Digite o código ou selecione o pedido..."
              className="h-9 rounded-xl"
            />
          </div>
        ) : (
          <div>
            <label className="text-muted-foreground block mb-1">Justificativa da Entrada Manual *</label>
            <textarea
              value={data.notes || ""}
              onChange={(e) => onChange({ notes: e.target.value })}
              placeholder="Descreva o motivo excepcional da entrada sem pedido..."
              className="w-full h-24 border rounded-xl p-3 bg-transparent text-xs"
            />
          </div>
        )}

        <div>
          <label className="text-muted-foreground block mb-1">Quantidade de Volumes (VolumesCount)</label>
          <Input
            type="number"
            value={data.volumesCount}
            onChange={(e) => onChange({ volumesCount: parseInt(e.target.value) || 1 })}
            className="h-9 rounded-xl"
          />
        </div>
      </div>
    </div>
  );
}
