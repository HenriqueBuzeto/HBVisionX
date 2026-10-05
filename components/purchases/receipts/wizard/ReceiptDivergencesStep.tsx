"use client";

import { Info, ShieldAlert, CheckCircle } from "lucide-react";
import { PurchaseReceiptData } from "../purchase-receipt-types";

interface Props {
  data: PurchaseReceiptData;
}

export function ReceiptDivergencesStep({ data }: Props) {
  const hasDivergences = data.items.some(i => i.quantityPhysicallyReceived > 10); // Simulated excess rule

  return (
    <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-6">
      <div>
        <h2 className="text-sm font-bold text-foreground">Divergências e Alçadas de Excesso</h2>
        <p className="text-muted-foreground text-xs">Abaixo são consolidadas todas as ocorrências de quantidade fora do esperado.</p>
      </div>

      {!hasDivergences ? (
        <div className="bg-emerald-500/5 border border-emerald-500/20 text-emerald-600 rounded-xl p-4 flex items-start gap-2.5">
          <CheckCircle className="h-5 w-5 text-emerald-500 shrink-0 mt-0.5" />
          <div>
            <h4 className="font-bold text-xs">Nenhuma Divergência Encontrada</h4>
            <p className="text-[11px] mt-0.5">As quantidades informadas conferem inteiramente com os saldos autorizados nas tolerâncias.</p>
          </div>
        </div>
      ) : (
        <div className="bg-amber-500/5 border border-amber-500/20 text-amber-600 rounded-xl p-4 flex items-start gap-2.5">
          <ShieldAlert className="h-5 w-5 text-amber-500 shrink-0 mt-0.5" />
          <div>
            <h4 className="font-bold text-xs">Excesso Detectado Acima da Tolerância</h4>
            <p className="text-[11px] mt-0.5">Alguns itens ultrapassaram os limites permitidos e necessitam de aprovação de exceção do supervisor.</p>
          </div>
        </div>
      )}
    </div>
  );
}
