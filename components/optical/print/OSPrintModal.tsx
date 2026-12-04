import React, { useState } from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger as TabsTab } from "@/components/ui/tabs";
import { Printer, FileText, Wrench } from "lucide-react";
import { OSEnvelopePrint } from "./OSEnvelopePrint";
import { OSWorkbenchPrint } from "./OSWorkbenchPrint";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

export interface OSPrintModalProps {
  os: OpticalServiceOrderDetail;
  triggerButton?: React.ReactNode;
  defaultMode?: "envelope" | "bancada";
}

export const OSPrintModal: React.FC<OSPrintModalProps> = ({
  os,
  triggerButton,
  defaultMode = "envelope",
}) => {
  const [open, setOpen] = useState(false);
  const [mode, setMode] = useState<"envelope" | "bancada">(defaultMode);
  const [compact, setCompact] = useState(false);

  const handlePrint = () => {
    window.print();
  };

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        {triggerButton || (
          <Button variant="outline" size="sm" className="gap-2 font-medium">
            <Printer className="h-4 w-4" />
            Imprimir OS
          </Button>
        )}
      </DialogTrigger>

      <DialogContent className="max-w-4xl max-h-[90vh] overflow-y-auto p-0 border border-border">
        {/* BARRA SUPERIOR NÃO IMPRESSA */}
        <div className="p-4 bg-muted/40 border-b flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 print:hidden">
          <div>
            <DialogTitle className="text-lg font-bold flex items-center gap-2">
              <Printer className="h-5 w-5 text-primary" />
              Impressão da Ordem de Serviço #{os.orderNumber}
            </DialogTitle>
            <p className="text-xs text-muted-foreground mt-0.5">
              Selecione o modelo operacional e envie para a impressora A4 ou Térmica 80mm.
            </p>
          </div>

          <div className="flex items-center gap-2">
            <Button
              variant={compact ? "default" : "outline"}
              size="sm"
              onClick={() => setCompact(!compact)}
              className="text-xs"
            >
              {compact ? "Formato: Térmico (80mm)" : "Formato: A4 Padrão"}
            </Button>
            <Button size="sm" onClick={handlePrint} className="bg-primary text-primary-foreground gap-1.5 font-bold">
              <Printer className="h-4 w-4" />
              Imprimir Agora
            </Button>
          </div>
        </div>

        {/* SELETOR DE MODELOS (ENVELOPE vs BANCADA) */}
        <div className="p-4 pt-2 print:hidden">
          <Tabs value={mode} onValueChange={(v) => setMode(v as any)} className="w-full">
            <TabsList className="grid w-full grid-cols-2">
              <TabsTab value="envelope" className="gap-2">
                <FileText className="h-4 w-4" />
                Envelope de Laboratório
              </TabsTab>
              <TabsTab value="bancada" className="gap-2">
                <Wrench className="h-4 w-4" />
                Ficha Técnica de Bancada
              </TabsTab>
            </TabsList>
          </Tabs>
        </div>

        {/* ÁREA DE PRÉ-VISUALIZAÇÃO & IMPRESSÃO */}
        <div className="p-4 bg-zinc-100 dark:bg-zinc-950 flex justify-center print:p-0 print:bg-transparent">
          <div className="bg-white shadow-lg print:shadow-none border print:border-none">
            {mode === "envelope" ? (
              <OSEnvelopePrint os={os} compact={compact} />
            ) : (
              <OSWorkbenchPrint os={os} compact={compact} />
            )}
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};
