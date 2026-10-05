"use client";

import { AlertTriangle, ShieldCheck } from "lucide-react";
import { PurchaseReceiptData } from "../purchase-receipt-types";

interface Props {
  data: PurchaseReceiptData;
}

export function ReceiptReviewStep({ data }: Props) {
  return (
    <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-6">
      <div>
        <h2 className="text-sm font-bold text-foreground">Revisão e Validação da Entrada</h2>
        <p className="text-muted-foreground text-xs">Examine abaixo os impactos das movimentações de estoques que serão aplicados.</p>
      </div>

      <div className="bg-orange-500/5 border border-orange-500/20 text-orange-600 rounded-xl p-4 flex items-start gap-2.5">
        <AlertTriangle className="h-5 w-5 text-orange-500 shrink-0 mt-0.5" />
        <div>
          <h4 className="font-bold text-xs">Operação Crítica de Estoque</h4>
          <p className="text-[11px] mt-0.5">Esta ação atualizará os saldos físicos, criará movimentações de estoque e atualizará as quantidades recebidas do pedido. Modificações posteriores exigirão estornos (reversão).</p>
        </div>
      </div>

      <div className="space-y-4">
        <h3 className="font-bold text-xs border-b pb-1">Movimentos Previstos</h3>
        {data.items.map((item, idx) => (
          <div key={idx} className="p-3 bg-muted/30 rounded-xl border space-y-2">
            <span className="font-semibold block">{item.description}</span>
            {item.dispositions.map((d, di) => (
              <div key={di} className="flex justify-between text-[11px]">
                <span className="text-muted-foreground">{d.dispositionType} para Depósito: {d.warehouseId || "N/A"}</span>
                <span className="font-bold text-foreground">+{d.quantity * item.conversionFactor} {item.stockUnitOfMeasure}</span>
              </div>
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}
