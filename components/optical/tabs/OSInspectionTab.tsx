"use client";

import React, { useState } from "react";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { CheckCircle2, AlertTriangle, RefreshCcw } from "lucide-react";

export default function OSInspectionTab() {
  const [outcome, setOutcome] = useState<string | null>(null);

  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-5xl mx-auto">
      <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
        
        {/* Lado Esquerdo: Comparativo */}
        <div className="space-y-6">
          <h3 className="font-bold border-b pb-2">Prescrito vs. Conferido</h3>
          <div className="bg-muted/10 p-4 rounded-md border space-y-4 font-mono text-sm">
            <div className="grid grid-cols-3 gap-2 pb-2 border-b text-muted-foreground font-semibold">
              <div>OD</div>
              <div className="text-right">PRESCRITO</div>
              <div className="text-right">CONFERIDO</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>ESF</div>
              <div className="text-right">-2.00</div>
              <div className="text-right bg-background border px-2 py-1 rounded">-2.00</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>CIL</div>
              <div className="text-right">-0.75</div>
              <div className="text-right bg-background border px-2 py-1 rounded">-0.75</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>EIXO</div>
              <div className="text-right">180</div>
              <div className="text-right bg-background border px-2 py-1 rounded">180</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>DNP</div>
              <div className="text-right">31.5</div>
              <div className="text-right bg-background border px-2 py-1 rounded">31.5</div>
            </div>
            
            <div className="grid grid-cols-3 gap-2 pt-4 pb-2 border-b text-muted-foreground font-semibold mt-4">
              <div>OE</div>
              <div className="text-right">PRESCRITO</div>
              <div className="text-right">CONFERIDO</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>ESF</div>
              <div className="text-right">-1.50</div>
              <div className="text-right bg-background border px-2 py-1 rounded">-1.50</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>CIL</div>
              <div className="text-right">-0.50</div>
              <div className="text-right bg-background border px-2 py-1 rounded">-0.50</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>EIXO</div>
              <div className="text-right">175</div>
              <div className="text-right bg-background border px-2 py-1 rounded">175</div>
            </div>
            <div className="grid grid-cols-3 gap-2 items-center">
              <div>DNP</div>
              <div className="text-right">32.0</div>
              <div className="text-right bg-background border px-2 py-1 rounded">32.0</div>
            </div>
          </div>
        </div>

        {/* Lado Direito: Ações */}
        <div className="space-y-6">
          <h3 className="font-bold border-b pb-2">Resultado da Conferência</h3>
          
          <div className="space-y-4">
            <Button 
              variant={outcome === "APPROVED" ? "default" : "outline"} 
              className={`w-full justify-start h-14 ${outcome === "APPROVED" ? "bg-green-600 hover:bg-green-700" : ""}`}
              onClick={() => setOutcome("APPROVED")}
            >
              <CheckCircle2 className="w-5 h-5 mr-3" />
              Aprovada (Pronta para Entrega)
            </Button>
            
            <Button 
              variant={outcome === "ISSUE_FOUND" ? "default" : "outline"} 
              className={`w-full justify-start h-14 ${outcome === "ISSUE_FOUND" ? "bg-amber-600 hover:bg-amber-700" : ""}`}
              onClick={() => setOutcome("ISSUE_FOUND")}
            >
              <AlertTriangle className="w-5 h-5 mr-3" />
              Encontrado Problema
            </Button>
            
            <Button 
              variant={outcome === "REMAKE_REQUIRED" ? "default" : "outline"} 
              className={`w-full justify-start h-14 ${outcome === "REMAKE_REQUIRED" ? "bg-destructive hover:bg-destructive" : ""}`}
              onClick={() => setOutcome("REMAKE_REQUIRED")}
            >
              <RefreshCcw className="w-5 h-5 mr-3" />
              Necessita Refação
            </Button>
          </div>

          {(outcome === "ISSUE_FOUND" || outcome === "REMAKE_REQUIRED") && (
            <div className="space-y-4 p-4 border rounded-md bg-muted/20 mt-6 animate-in fade-in slide-in-from-top-4">
              <div className="space-y-2">
                <Label>Notas / Observações</Label>
                <Textarea placeholder="Ex: Eixo 180 ao invés de 175..." />
              </div>
              
              {outcome === "REMAKE_REQUIRED" && (
                <Button variant="destructive" className="w-full">
                  Confirmar e Iniciar Refação
                </Button>
              )}
              {outcome === "ISSUE_FOUND" && (
                <Button className="w-full">
                  Registrar Pendência
                </Button>
              )}
            </div>
          )}

          {outcome === "APPROVED" && (
            <div className="space-y-4 p-4 border rounded-md bg-green-50 mt-6 animate-in fade-in slide-in-from-top-4">
              <p className="text-sm text-green-800">
                A OS será movida para &quot;Pronta para Entrega&quot;. Você poderá entregá-la ao cliente.
              </p>
              <Button className="w-full bg-green-600 hover:bg-green-700 text-white">
                Confirmar Aprovação
              </Button>
            </div>
          )}
        </div>
      </div>
      
      {/* Histórico de Conferências */}
      <div className="border-t pt-8 mt-8">
        <h3 className="font-bold border-b pb-2 mb-4">Histórico de Conferências</h3>
        <p className="text-muted-foreground text-sm">Nenhuma conferência anterior registrada.</p>
      </div>
    </div>
  );
}
