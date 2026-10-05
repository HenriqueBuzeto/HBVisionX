"use client";

import { useState, useRef, useEffect } from "react";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Scan, HelpCircle, Package, ArrowRightLeft } from "lucide-react";
import { ReceiptItem } from "../purchase-receipt-types";
import { toast } from "sonner";

interface Props {
  items: ReceiptItem[];
  onChange: (items: ReceiptItem[]) => void;
}

export function ReceiptConferenceStep({ items, onChange }: Props) {
  const [barcode, setBarcode] = useState("");
  const scannerRef = useRef<HTMLInputElement>(null);

  // Auto focus scanner input
  useEffect(() => {
    scannerRef.current?.focus();
  }, []);

  const handleScan = () => {
    if (!barcode.trim()) return;

    // Simulate EAN or product match
    const cleanBarcode = barcode.trim();
    toast.info(`EAN bipado: ${cleanBarcode}`);

    // Update first matched item or create one
    const updated = [...items];
    if (updated.length > 0) {
      const target = updated[0];
      target.quantityPhysicallyReceived += 1;
      target.quantityInStockUnit = target.quantityPhysicallyReceived * target.conversionFactor;
      onChange(updated);
      toast.success(`Incrementado: ${target.description}`);
    } else {
      toast.error("Nenhum item disponível para associar no momento.");
    }
    setBarcode("");
    scannerRef.current?.focus();
  };

  return (
    <div className="space-y-6">
      {/* Scanner Quick Panel */}
      <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-4">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
          <div>
            <h2 className="text-sm font-bold text-foreground">Conferência Rápida (Bipagem)</h2>
            <p className="text-muted-foreground text-xs">Passe o leitor de código de barras ou bipe diretamente sem cliques.</p>
          </div>
          <div className="flex gap-2 w-full md:w-1/2">
            <Input
              ref={scannerRef}
              value={barcode}
              onChange={(e) => setBarcode(e.target.value)}
              onKeyDown={(e) => e.key === "Enter" && handleScan()}
              placeholder="Foco no leitor (bipar EAN)..."
              className="h-9 rounded-xl font-mono text-xs"
            />
            <Button onClick={handleScan} className="h-9 rounded-xl bg-orange-500 hover:bg-orange-600 text-white font-semibold gap-1.5">
              <Scan className="h-4 w-4" />
              Bipar
            </Button>
          </div>
        </div>
      </div>

      {/* Items list */}
      <div className="space-y-4">
        {items.map((item, index) => {
          const isDone = item.quantityPhysicallyReceived > 0;
          return (
            <div key={index} className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-4">
              <div className="flex justify-between items-start">
                <div className="space-y-1">
                  <h3 className="font-bold text-sm text-foreground">{item.description}</h3>
                  <span className="text-[10px] text-muted-foreground block font-mono">PROD-{item.productId.slice(0, 8)}</span>
                </div>
                <span className={`px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase ${
                  isDone ? "bg-emerald-500/10 text-emerald-500" : "bg-zinc-500/10 text-zinc-500"
                }`}>
                  {isDone ? "Conferido" : "Pendente"}
                </span>
              </div>

              {/* Conversion factor and unit display widget */}
              <div className="bg-muted/30 rounded-xl p-3 flex flex-col md:flex-row items-start md:items-center justify-between gap-4 border text-[11px]">
                <div className="flex items-center gap-2">
                  <Package className="h-4 w-4 text-orange-500" />
                  <span>Unidade de Compra: <strong className="font-bold">{item.purchaseUnitOfMeasure}</strong></span>
                  <ArrowRightLeft className="h-3 w-3 text-muted-foreground" />
                  <span>Estoque: <strong className="font-bold">{item.stockUnitOfMeasure}</strong></span>
                </div>
                <div className="font-medium text-muted-foreground">
                  Fator: 1 {item.purchaseUnitOfMeasure} = {item.conversionFactor} {item.stockUnitOfMeasure}
                </div>
              </div>

              {/* Quantities editor */}
              <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
                <div>
                  <label className="text-muted-foreground block mb-1">Quantidade Física (Compra)</label>
                  <Input
                    type="number"
                    value={item.quantityPhysicallyReceived}
                    onChange={(e) => {
                      const val = parseFloat(e.target.value) || 0;
                      const updated = [...items];
                      updated[index].quantityPhysicallyReceived = val;
                      updated[index].quantityInStockUnit = val * item.conversionFactor;
                      onChange(updated);
                    }}
                    className="h-8 rounded-lg"
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Total Convertido (Estoque)</label>
                  <Input
                    type="number"
                    value={item.quantityInStockUnit}
                    disabled
                    className="h-8 rounded-lg bg-muted"
                  />
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
