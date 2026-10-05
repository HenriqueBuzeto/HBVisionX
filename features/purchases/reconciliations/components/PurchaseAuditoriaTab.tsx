import React from "react";
import { PurchaseReconciliation } from "../types/purchase-reconciliation";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import { Check, Edit, Calculator, ShieldAlert, ArrowRightCircle, RefreshCcw, ChevronDown } from "lucide-react";

interface PurchaseAuditoriaTabProps {
  reconciliation: PurchaseReconciliation;
}

export function PurchaseAuditoriaTab({ reconciliation }: PurchaseAuditoriaTabProps) {
  // Simulando histórico de eventos. Em produção, isso viria da API
  const auditEvents = [
    { id: "e1", type: "COMPOSITION_CONFIRMED", user: "João Silva", role: "Gerente", date: new Date(Date.now() - 1000 * 60 * 60 * 2), description: "Confirmou composição de custos", version: 3 },
    { id: "e2", type: "FREIGHT_ADJUSTED", user: "Maria Oliveira", role: "Fiscal", date: new Date(Date.now() - 1000 * 60 * 60 * 24), description: "Ajustou frete reconhecido de R$ 150 para R$ 200", version: 2 },
    { id: "e3", type: "DIVERGENCES_RECALCULATED", user: "Sistema", role: "System", date: new Date(Date.now() - 1000 * 60 * 60 * 48), description: "Recalculou divergências", version: 1 }
  ];

  const getIcon = (type: string) => {
    switch(type) {
      case "COMPOSITION_CONFIRMED": return <Check className="h-4 w-4 text-emerald-500" />;
      case "FREIGHT_ADJUSTED": return <Edit className="h-4 w-4 text-amber-500" />;
      case "DIVERGENCES_RECALCULATED": return <Calculator className="h-4 w-4 text-blue-500" />;
      default: return <ArrowRightCircle className="h-4 w-4 text-muted-foreground" />;
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-lg font-medium">Histórico e Auditoria</h2>
        <p className="text-sm text-muted-foreground">Trilha de eventos inalteráveis desta conciliação.</p>
      </div>

      <div className="border rounded-md bg-white dark:bg-card divide-y">
        {auditEvents.map((event, idx) => (
          <details key={event.id} className="group">
            <summary className="px-4 py-3 hover:bg-muted/30 cursor-pointer list-none flex items-center justify-between">
              <div className="flex items-center gap-4 text-sm flex-1">
                <span className="text-xs text-muted-foreground font-mono w-14 shrink-0">
                  {format(event.date, "HH:mm")}
                </span>
                <div className="bg-muted p-1.5 rounded-full shrink-0">
                  {getIcon(event.type)}
                </div>
                <div className="flex-1 text-left">
                  <span className="font-semibold mr-1">{event.user}</span>
                  <span className="text-muted-foreground font-normal">{event.description}</span>
                </div>
                <span className="text-xs text-muted-foreground font-mono mr-4 hidden sm:inline-block">
                  {format(event.date, "dd MMM", { locale: ptBR })}
                </span>
              </div>
              <ChevronDown className="h-4 w-4 text-muted-foreground transition-transform group-open:rotate-180" />
            </summary>
            <div className="px-4 pb-4 pt-1 bg-muted/10 border-t">
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4 text-xs mt-3">
                <div>
                  <span className="block text-muted-foreground mb-1">Versão</span>
                  <span className="font-mono bg-muted px-1.5 py-0.5 rounded">v{event.version}</span>
                </div>
                <div>
                  <span className="block text-muted-foreground mb-1">Usuário</span>
                  <span className="font-medium">{event.user} ({event.role})</span>
                </div>
                <div>
                  <span className="block text-muted-foreground mb-1">Data Completa</span>
                  <span className="font-mono">{format(event.date, "dd/MM/yyyy HH:mm:ss")}</span>
                </div>
                <div>
                  <span className="block text-muted-foreground mb-1">Correlation ID</span>
                  <span className="font-mono text-[10px] text-muted-foreground">req_{Math.random().toString(36).substr(2, 9)}</span>
                </div>
              </div>
            </div>
          </details>
        ))}
      </div>
    </div>
  );
}
