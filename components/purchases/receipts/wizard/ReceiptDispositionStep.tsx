"use client";

import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Plus, Trash2 } from "lucide-react";
import { ReceiptItem, ReceiptDisposition } from "../purchase-receipt-types";

interface Props {
  items: ReceiptItem[];
  onChange: (items: ReceiptItem[]) => void;
}

export function ReceiptDispositionStep({ items, onChange }: Props) {
  const addDisposition = (itemIndex: number) => {
    const updated = [...items];
    updated[itemIndex].dispositions.push({
      dispositionType: "ACCEPTED",
      quantity: 0,
      warehouseId: ""
    });
    onChange(updated);
  };

  const removeDisposition = (itemIndex: number, dispIndex: number) => {
    const updated = [...items];
    updated[itemIndex].dispositions.splice(dispIndex, 1);
    onChange(updated);
  };

  const updateDisposition = (itemIndex: number, dispIndex: number, field: keyof ReceiptDisposition, value: any) => {
    const updated = [...items];
    updated[itemIndex].dispositions[dispIndex] = {
      ...updated[itemIndex].dispositions[dispIndex],
      [field]: value
    };
    onChange(updated);
  };

  return (
    <div className="space-y-6">
      <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-2">
        <h2 className="text-sm font-bold text-foreground">Destinação de Depósitos</h2>
        <p className="text-muted-foreground text-xs">Atribua depósitos físicos de destino para os volumes aceitos, recusados ou retidos em quarentena.</p>
      </div>

      <div className="space-y-4">
        {items.map((item, itemIndex) => {
          const sum = item.dispositions.reduce((acc, d) => acc + d.quantity, 0);
          const isBalanced = sum === item.quantityPhysicallyReceived;

          return (
            <div key={itemIndex} className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-4">
              <div className="flex justify-between items-center">
                <span className="font-bold text-[13px]">{item.description}</span>
                <span className="text-muted-foreground">Físico Recebido: <strong>{item.quantityPhysicallyReceived} {item.purchaseUnitOfMeasure}</strong></span>
              </div>

              {/* Disposition Rows */}
              <div className="space-y-3">
                {item.dispositions.map((disp, dispIndex) => (
                  <div key={dispIndex} className="grid grid-cols-1 md:grid-cols-4 gap-3 items-end bg-muted/20 p-3 rounded-xl border border-dashed">
                    <div>
                      <label className="text-[10px] text-muted-foreground block mb-1">Destinação</label>
                      <select
                        value={disp.dispositionType}
                        onChange={(e) => updateDisposition(itemIndex, dispIndex, "dispositionType", e.target.value)}
                        className="h-8 w-full border rounded-lg px-2 bg-transparent text-xs"
                      >
                        <option value="ACCEPTED">Aceito (Livre Utilização)</option>
                        <option value="QUARANTINED">Retido em Quarentena</option>
                        <option value="REFUSED_AT_DOCK">Recusado na Doca</option>
                      </select>
                    </div>

                    <div>
                      <label className="text-[10px] text-muted-foreground block mb-1">Quantidade</label>
                      <Input
                        type="number"
                        value={disp.quantity}
                        onChange={(e) => updateDisposition(itemIndex, dispIndex, "quantity", parseFloat(e.target.value) || 0)}
                        className="h-8 rounded-lg text-xs"
                      />
                    </div>

                    <div>
                      <label className="text-[10px] text-muted-foreground block mb-1">Depósito (ID)</label>
                      <Input
                        value={disp.warehouseId || ""}
                        onChange={(e) => updateDisposition(itemIndex, dispIndex, "warehouseId", e.target.value)}
                        placeholder="Depósito..."
                        className="h-8 rounded-lg text-xs"
                      />
                    </div>

                    <div className="flex justify-end">
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => removeDisposition(itemIndex, dispIndex)}
                        className="h-8 w-8 text-rose-500 rounded-lg p-0"
                      >
                        <Trash2 className="h-4 w-4" />
                      </Button>
                    </div>
                  </div>
                ))}
              </div>

              <div className="flex justify-between items-center pt-2">
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => addDisposition(itemIndex)}
                  className="rounded-lg h-8 gap-1 text-[11px]"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Dividir Destinação
                </Button>

                <div className={`text-[11px] font-bold ${isBalanced ? "text-emerald-500" : "text-amber-500"}`}>
                  Destinado: {sum} / {item.quantityPhysicallyReceived} {isBalanced ? "✓ Equilibrado" : "⚠️ Divergente"}
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
