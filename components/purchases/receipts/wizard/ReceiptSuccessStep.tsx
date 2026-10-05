"use client";

import { CheckCircle2, ChevronRight, FileText } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useRouter } from "next/navigation";
import { PurchaseReceiptData } from "../purchase-receipt-types";

interface Props {
  data: PurchaseReceiptData;
  onReset: () => void;
}

export function ReceiptSuccessStep({ data, onReset }: Props) {
  const router = useRouter();

  return (
    <div className="max-w-md mx-auto text-center space-y-6 py-12 px-4 text-xs">
      <div className="h-16 w-16 bg-emerald-500/10 rounded-full flex items-center justify-center text-emerald-500 mx-auto">
        <CheckCircle2 className="h-8 w-8" />
      </div>

      <div className="space-y-2">
        <h2 className="text-lg font-bold text-foreground">Entrada Concluída!</h2>
        <p className="text-muted-foreground">O recebimento físico e as atualizações de estoque foram processados com sucesso no servidor.</p>
      </div>

      <div className="bg-muted/40 border rounded-2xl p-4 text-left space-y-3">
        <h3 className="font-bold border-b pb-1">Resultados da Conferência</h3>
        <div className="space-y-1.5 text-[11px]">
          <div className="flex justify-between">
            <span className="text-muted-foreground">Pedido de Origem:</span>
            <span className="font-mono">{data.purchaseOrderId || "N/A"}</span>
          </div>
          <div className="flex justify-between">
            <span className="text-muted-foreground">Volumes de Entrada:</span>
            <span>{data.volumesCount} vol</span>
          </div>
        </div>
      </div>

      <div className="flex flex-col gap-2">
        <Button
          onClick={() => router.push("/compras/recebimentos")}
          className="w-full rounded-xl bg-zinc-950 text-white font-semibold"
        >
          Voltar para Listagem
        </Button>
        <Button
          variant="outline"
          onClick={onReset}
          className="w-full rounded-xl"
        >
          Iniciar Novo Recebimento
        </Button>
      </div>
    </div>
  );
}
