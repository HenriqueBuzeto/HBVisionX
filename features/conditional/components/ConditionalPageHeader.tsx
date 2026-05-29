"use client";

import { Button } from "@/components/ui/button";
import {
  Plus,
  PackageCheck,
  RotateCcw,
  ShoppingCart,
  Download,
  RefreshCw,
} from "lucide-react";

type ConditionalPageHeaderProps = {
  onNewConditional: () => void;
  onReceive: () => void;
  onRegisterReturn: () => void;
  onConvertToSale: () => void;
  onExport: () => void;
  onRefresh: () => void;
};

export function ConditionalPageHeader({
  onNewConditional,
  onReceive,
  onRegisterReturn,
  onConvertToSale,
  onExport,
  onRefresh,
}: ConditionalPageHeaderProps) {
  return (
    <div className="space-y-2">
      <h1 className="text-2xl font-semibold tracking-tight text-foreground">
        Condicional entre Filiais
      </h1>
      <p className="text-sm text-muted-foreground max-w-2xl">
        Controle de custódia temporária entre filiais. Itens enviados em condicional permanecem
        rastreáveis até devolução, venda ou transferência definitiva. Mantenha o estoque consistente
        e o acerto interfilial em dia.
      </p>
      <div className="flex flex-wrap items-center gap-2 pt-2">
        <Button
          onClick={onNewConditional}
          className="bg-primary text-primary-foreground hover:bg-primary/90"
        >
          <Plus className="mr-2 h-4 w-4" />
          Novo Condicional
        </Button>
        <Button variant="outline" onClick={onReceive}>
          <PackageCheck className="mr-2 h-4 w-4" />
          Receber Condicional
        </Button>
        <Button variant="outline" onClick={onRegisterReturn}>
          <RotateCcw className="mr-2 h-4 w-4" />
          Registrar Retorno
        </Button>
        <Button variant="outline" onClick={onConvertToSale}>
          <ShoppingCart className="mr-2 h-4 w-4" />
          Converter em Venda
        </Button>
        <Button variant="outline" onClick={onExport}>
          <Download className="mr-2 h-4 w-4" />
          Exportar
        </Button>
        <Button variant="ghost" size="icon" onClick={onRefresh} aria-label="Atualizar">
          <RefreshCw className="h-4 w-4" />
        </Button>
      </div>
    </div>
  );
}
