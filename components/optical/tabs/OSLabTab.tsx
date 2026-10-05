"use client";

import React from "react";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { SupplierSelect } from "../selectors/SupplierSelect";

export default function OSLabTab() {
  // In a real implementation, we would use the OS data context to determine status
  const [supplier, setSupplier] = React.useState<string | null>(null);
  const isSentToLab = false;
  const isReceived = false;

  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-4xl mx-auto">
      <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
        <div className="space-y-6 border rounded-lg p-6 bg-card">
          <h3 className="font-bold border-b pb-2">Informações do Laboratório</h3>
          
          <div className="space-y-4 text-sm">
            <div className="flex justify-between items-center py-2 border-b border-dashed">
              <span className="text-muted-foreground">Fornecedor (Lab)</span>
              <span className="font-medium">Lab Lombardi</span>
            </div>
            <div className="flex justify-between items-center py-2 border-b border-dashed">
              <span className="text-muted-foreground">Previsão do Lab</span>
              <span className="font-medium">25/08/2026</span>
            </div>
            <div className="flex justify-between items-center py-2 border-b border-dashed">
              <span className="text-muted-foreground">Enviado em</span>
              <span className="font-medium">-</span>
            </div>
            <div className="flex justify-between items-center py-2 border-b border-dashed">
              <span className="text-muted-foreground">Recebido em</span>
              <span className="font-medium">-</span>
            </div>
            <div className="flex justify-between items-center py-2 border-b border-dashed">
              <span className="text-muted-foreground">Número Pedido Externo</span>
              <span className="font-medium">-</span>
            </div>
          </div>
        </div>

        <div className="space-y-6 border rounded-lg p-6 bg-card flex flex-col justify-center items-center text-center">
          <h3 className="font-bold mb-4">Ações de Laboratório</h3>
          
          {!isSentToLab ? (
            <div className="space-y-4">
              <p className="text-muted-foreground text-sm">A ordem de serviço ainda não foi enviada para o laboratório.</p>
              
              <div className="text-left mb-6">
                <Label className="mb-2 block">Selecionar Laboratório</Label>
                <SupplierSelect value={supplier} onChange={setSupplier} />
              </div>

              <Button size="lg" className="w-full" disabled={!supplier}>
                Enviar para Laboratório
              </Button>
            </div>
          ) : !isReceived ? (
            <div className="space-y-4">
              <p className="text-muted-foreground text-sm">Aguardando retorno do laboratório.</p>
              <Button size="lg" variant="default" className="w-full">
                Registrar Retorno
              </Button>
            </div>
          ) : (
            <div className="space-y-4">
              <div className="bg-green-100 text-green-800 p-3 rounded-md text-sm font-medium">
                Retorno do laboratório registrado com sucesso.
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
