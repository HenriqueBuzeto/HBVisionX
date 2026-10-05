"use client";

import React from "react";
import { format } from "date-fns";
import { CheckCircle2, Clock, Truck, Factory, Search, Wrench, XCircle } from "lucide-react";

export default function OSHistoryTab() {
  const events = [
    { type: "CREATED", date: "2026-08-20T10:00:00Z", detail: "OS criada pelo vendedor João" },
    { type: "UPDATED", date: "2026-08-20T10:05:00Z", detail: "Dados da receita atualizados" },
    { type: "SENT_TO_LAB", date: "2026-08-20T10:15:00Z", detail: "Enviada para o laboratório (Lab Lombardi)" },
    { type: "RECEIVED_FROM_LAB", date: "2026-08-25T14:30:00Z", detail: "Retornou do laboratório" },
    { type: "INSPECTION_STARTED", date: "2026-08-25T15:00:00Z", detail: "Conferência iniciada" },
  ];

  const getIcon = (type: string) => {
    switch (type) {
      case "CREATED": return <CheckCircle2 className="w-4 h-4 text-green-500" />;
      case "UPDATED": return <Clock className="w-4 h-4 text-blue-500" />;
      case "SENT_TO_LAB": return <Factory className="w-4 h-4 text-orange-500" />;
      case "RECEIVED_FROM_LAB": return <Truck className="w-4 h-4 text-primary" />;
      case "INSPECTION_STARTED": return <Search className="w-4 h-4 text-purple-500" />;
      case "REMAKE_STARTED": return <Wrench className="w-4 h-4 text-destructive" />;
      case "CANCELED": return <XCircle className="w-4 h-4 text-muted-foreground" />;
      default: return <Clock className="w-4 h-4 text-muted-foreground" />;
    }
  };

  return (
    <div className="space-y-8 animate-in fade-in-50 max-w-4xl mx-auto">
      <div className="space-y-6 border rounded-lg p-6 bg-card">
        <h3 className="font-bold border-b pb-2">Linha do Tempo (EventLog)</h3>
        
        <div className="relative border-l ml-3 space-y-8 py-2">
          {events.map((event, i) => (
            <div key={i} className="pl-6 relative">
              <div className="absolute w-8 h-8 rounded-full bg-background border flex items-center justify-center -left-4 top-0">
                {getIcon(event.type)}
              </div>
              <div>
                <p className="font-medium text-sm">{event.detail}</p>
                <p className="text-xs text-muted-foreground mt-1">
                  {format(new Date(event.date), "dd/MM/yyyy HH:mm")}
                </p>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
