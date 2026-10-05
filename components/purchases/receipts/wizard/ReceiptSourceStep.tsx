"use client";

import { FileText, Plus, Landmark, AlertCircle } from "lucide-react";
import { cn } from "@/lib/utils";

interface Props {
  sourceType: "PURCHASE_ORDER" | "MANUAL_AUTHORIZED";
  onChange: (source: "PURCHASE_ORDER" | "MANUAL_AUTHORIZED") => void;
}

export function ReceiptSourceStep({ sourceType, onChange }: Props) {
  return (
    <div className="space-y-6">
      <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-2">
        <h2 className="text-sm font-bold text-foreground">Como deseja iniciar o recebimento?</h2>
        <p className="text-muted-foreground text-xs">Selecione uma das opções abaixo para guiar o fluxo operacional de conferência.</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        {/* Pedido de Compra */}
        <div
          onClick={() => onChange("PURCHASE_ORDER")}
          className={cn(
            "border rounded-2xl p-5 cursor-pointer transition-all hover:border-orange-500 hover:shadow-md space-y-3",
            sourceType === "PURCHASE_ORDER" ? "border-orange-500 bg-orange-500/5 ring-1 ring-orange-500" : "bg-card"
          )}
        >
          <div className="h-10 w-10 rounded-xl bg-orange-500/10 flex items-center justify-center text-orange-600">
            <FileText className="h-5 w-5" />
          </div>
          <div>
            <h3 className="font-bold text-sm text-foreground">Pedido de Compra</h3>
            <p className="text-muted-foreground text-[11px] mt-1">Conclua o recebimento de itens comprados acompanhando saldos e quantidades pendentes.</p>
          </div>
        </div>

        {/* XML da Nota Fiscal (Desativado) */}
        <div className="border rounded-2xl p-5 bg-muted/40 cursor-not-allowed space-y-3 opacity-60 relative overflow-hidden">
          <div className="absolute top-2 right-2 bg-zinc-950 text-white text-[9px] px-1.5 py-0.5 rounded-full font-bold">
            TELA 3
          </div>
          <div className="h-10 w-10 rounded-xl bg-zinc-500/10 flex items-center justify-center text-zinc-500">
            <Landmark className="h-5 w-5" />
          </div>
          <div>
            <h3 className="font-bold text-sm text-foreground">Importar XML NF-e</h3>
            <p className="text-muted-foreground text-[11px] mt-1">Disponível no próximo release do módulo. Leitura e processamento automático de notas fiscais.</p>
          </div>
        </div>

        {/* Entrada Manual */}
        <div
          onClick={() => onChange("MANUAL_AUTHORIZED")}
          className={cn(
            "border rounded-2xl p-5 cursor-pointer transition-all hover:border-orange-500 hover:shadow-md space-y-3",
            sourceType === "MANUAL_AUTHORIZED" ? "border-orange-500 bg-orange-500/5 ring-1 ring-orange-500" : "bg-card"
          )}
        >
          <div className="h-10 w-10 rounded-xl bg-orange-500/10 flex items-center justify-center text-orange-600">
            <Plus className="h-5 w-5" />
          </div>
          <div>
            <h3 className="font-bold text-sm text-foreground">Entrada Manual</h3>
            <p className="text-muted-foreground text-[11px] mt-1">Lançamento emergencial de saldo físico sem pedido prévio (requer justificativa do supervisor).</p>
          </div>
        </div>
      </div>
    </div>
  );
}
