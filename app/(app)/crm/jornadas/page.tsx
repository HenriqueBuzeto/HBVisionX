"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";

// Primitives
import { Button } from "@/components/ui/button";

// Icons
import { GitBranch, Settings, Play, Save, Users, Clock, AlertTriangle, ArrowRight, CornerDownRight } from "lucide-react";
import { cn } from "@/lib/utils";

type WorkflowNode = {
  id: string;
  type: "trigger" | "condition" | "wait" | "action" | "exit";
  title: string;
  description: string;
};

export default function JornadasBuilderPage() {
  const [loading, setLoading] = useState(false);
  const [nodes, setNodes] = useState<WorkflowNode[]>([
    { id: "1", type: "trigger", title: "GATILHO: Orçamento Abandonado", description: "Inicia quando orçamento fica inativo por 48 horas" },
    { id: "2", type: "condition", title: "CONDIÇÃO: Possui Consentimento?", description: "Filtra canal whatsapp_marketing = granted" },
    { id: "3", type: "wait", title: "ESPERA: Janela Comercial", description: "Aguardar horário útil das 09:00 às 18:00" },
    { id: "4", type: "action", title: "AÇÃO: Disparar WhatsApp", description: "Envia o template de recuperação comercial" }
  ]);

  const handleSave = () => {
    toast.success("Jornada de automação publicada e versionada com sucesso!");
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Modelador de Jornadas"
        description="Construa réguas de relacionamento com filtros de segmentação, esperas e ações transacionais/marketing."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Modelador de Jornadas" }
        ]}
        pageKey="crm-jornadas-builder"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={handleSave}
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Save className="h-4 w-4" />
              Salvar Versão
            </Button>
          </div>
        }
      />

      {/* Visual Sandbox Node Builder */}
      <div className="rounded-2xl border border-border bg-card p-6 min-h-[400px] flex flex-col items-center justify-start space-y-6 relative overflow-hidden select-none">
        <div className="absolute top-4 left-4 bg-muted/20 dark:bg-white/[0.01] px-3.5 py-1.5 rounded-full text-[10px] font-bold border border-border flex items-center gap-1.5">
          <Settings className="h-3.5 w-3.5 text-primary" />
          <span>Modo de Modelagem Ativo (v2)</span>
        </div>

        <div className="flex flex-col items-center w-full max-w-md pt-8 space-y-6">
          {nodes.map((node, index) => (
            <div key={node.id} className="w-full flex flex-col items-center">
              {/* Node Card */}
              <div className="w-full p-4 rounded-xl border border-border bg-muted/10 dark:bg-white/[0.01] shadow-sm flex items-start gap-3 relative">
                <div className={cn(
                  "rounded-full p-2 text-white shrink-0 mt-0.5",
                  node.type === "trigger" && "bg-sky-500",
                  node.type === "condition" && "bg-amber-500",
                  node.type === "wait" && "bg-blue-500",
                  node.type === "action" && "bg-emerald-500"
                )}>
                  <GitBranch className="h-4 w-4" />
                </div>
                <div>
                  <div className="font-bold text-xs">{node.title}</div>
                  <p className="text-[10px] text-muted-foreground mt-0.5">{node.description}</p>
                </div>
              </div>

              {/* Connecting Arrow */}
              {index < nodes.length - 1 && (
                <ArrowRight className="h-5 w-5 text-muted-foreground/40 rotate-90 my-2 shrink-0" />
              )}
            </div>
          ))}
        </div>
      </div>
    </FinancialPageLayout>
  );
}
