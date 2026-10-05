"use client";

import { useState, useEffect } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Save, ArrowLeft, ArrowRight, Loader2, Info } from "lucide-react";
import { WizardStep, PurchaseReceiptData, ReceiptItem } from "../purchase-receipt-types";
import { cn } from "@/lib/utils";

// Sub-components
import { ReceiptSourceStep } from "./ReceiptSourceStep";
import { ReceiptDocumentStep } from "./ReceiptDocumentStep";
import { ReceiptConferenceStep } from "./ReceiptConferenceStep";
import { ReceiptDispositionStep } from "./ReceiptDispositionStep";
import { ReceiptDivergencesStep } from "./ReceiptDivergencesStep";
import { ReceiptReviewStep } from "./ReceiptReviewStep";
import { ReceiptSuccessStep } from "./ReceiptSuccessStep";

export function PurchaseReceiptWizard() {
  const router = useRouter();
  const [step, setStep] = useState<WizardStep>("ORIGIN");
  const [saving, setSaving] = useState(false);
  const [loading, setLoading] = useState(false);

  // Core wizard data state
  const [data, setData] = useState<PurchaseReceiptData>({
    branchId: "00000000-0000-0000-0000-000000000000",
    sourceType: "PURCHASE_ORDER",
    volumesCount: 1,
    items: []
  });

  const stepsList: { step: WizardStep; label: string }[] = [
    { step: "ORIGIN", label: "Origem" },
    { step: "DOCUMENT", label: "Pedido / Doc" },
    { step: "PRODUCTS", label: "Conferência" },
    { step: "DIVERGENCES", label: "Divergências" },
    { step: "DISPOSITION", label: "Destinação" },
    { step: "REVIEW", label: "Revisão" }
  ];

  const currentStepIndex = stepsList.findIndex((s) => s.step === step);

  // Autosave rascunho simulation with debounce
  useEffect(() => {
    if (step === "ORIGIN" || step === "SUCCESS") return;
    const handler = setTimeout(async () => {
      setSaving(true);
      // Simulate autosave PUT /api/purchase-receipts/{id}
      await new Promise((resolve) => setTimeout(resolve, 800));
      setSaving(false);
    }, 1500);
    return () => clearTimeout(handler);
  }, [data, step]);

  const handleNext = () => {
    if (step === "ORIGIN") {
      setStep("DOCUMENT");
    } else if (step === "DOCUMENT") {
      if (data.sourceType === "PURCHASE_ORDER" && !data.purchaseOrderId) {
        toast.error("Selecione um pedido de compra para continuar.");
        return;
      }
      setStep("PRODUCTS");
    } else if (step === "PRODUCTS") {
      setStep("DIVERGENCES");
    } else if (step === "DIVERGENCES") {
      setStep("DISPOSITION");
    } else if (step === "DISPOSITION") {
      // Validate dispositions sum matches quantity received
      for (const item of data.items) {
        const sum = item.dispositions.reduce((acc, d) => acc + d.quantity, 0);
        if (sum !== item.quantityPhysicallyReceived) {
          toast.error(`A soma das destinações (${sum}) do item "${item.description}" não corresponde à quantidade física recebida (${item.quantityPhysicallyReceived}).`);
          return;
        }
      }
      setStep("REVIEW");
    }
  };

  const handleBack = () => {
    if (step === "DOCUMENT") setStep("ORIGIN");
    else if (step === "PRODUCTS") setStep("DOCUMENT");
    else if (step === "DIVERGENCES") setStep("PRODUCTS");
    else if (step === "DISPOSITION") setStep("DIVERGENCES");
    else if (step === "REVIEW") setStep("DISPOSITION");
  };

  const handleFinish = async () => {
    setLoading(true);
    try {
      // Simulate API POST /api/purchase-receipts/{id}/post
      await new Promise((resolve) => setTimeout(resolve, 1500));
      toast.success("Entrada de mercadorias efetivada com sucesso!");
      setStep("SUCCESS");
    } catch {
      toast.error("Ocorreu um erro ao postar o recebimento.");
    } finally {
      setLoading(false);
    }
  };

  if (step === "SUCCESS") {
    return <ReceiptSuccessStep data={data} onReset={() => {
      setData({ branchId: "00000000-0000-0000-0000-000000000000", sourceType: "PURCHASE_ORDER", volumesCount: 1, items: [] });
      setStep("ORIGIN");
    }} />;
  }

  return (
    <div className="space-y-6 text-xs max-w-6xl mx-auto p-4 md:p-6">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 border-b pb-4">
        <div>
          <h1 className="text-xl font-bold text-foreground">Recebimento e Entrada Física</h1>
          <p className="text-muted-foreground text-xs">Assistente operacional guiado e seguro para controle de estoques.</p>
        </div>
        <div className="flex items-center gap-2">
          {saving && (
            <span className="flex items-center gap-1.5 text-muted-foreground animate-pulse text-[11px]">
              <Loader2 className="h-3 w-3 animate-spin text-orange-500" />
              Autosalvando rascunho...
            </span>
          )}
          {!saving && step !== "ORIGIN" && (
            <span className="text-emerald-500 text-[11px] font-medium">✓ Rascunho salvo</span>
          )}
          <Button variant="ghost" size="sm" onClick={() => router.push("/compras/recebimentos")} className="rounded-full">
            <ArrowLeft className="h-4 w-4 mr-1" />
            Sair
          </Button>
        </div>
      </div>

      {/* Stepper */}
      <div className="bg-white dark:bg-card border rounded-2xl p-4 shadow-sm">
        <div className="flex justify-between items-center overflow-x-auto gap-4">
          {stepsList.map((s, index) => {
            const isActive = s.step === step;
            const isCompleted = stepsList.findIndex((st) => st.step === step) > index;
            return (
              <div key={s.step} className="flex items-center gap-2 min-w-fit">
                <span className={cn(
                  "h-6 w-6 rounded-full flex items-center justify-center font-bold text-[10px]",
                  isActive && "bg-orange-500 text-white shadow-sm shadow-orange-500/20",
                  isCompleted && "bg-emerald-500 text-white",
                  !isActive && !isCompleted && "bg-muted text-muted-foreground"
                )}>
                  {isCompleted ? "✓" : index + 1}
                </span>
                <span className={cn(
                  "font-medium",
                  isActive && "text-orange-500 font-bold",
                  isCompleted && "text-foreground",
                  !isActive && !isCompleted && "text-muted-foreground"
                )}>
                  {s.label}
                </span>
                {index < stepsList.length - 1 && (
                  <span className="text-muted-foreground ml-2 hidden md:inline">→</span>
                )}
              </div>
            );
          })}
        </div>
      </div>

      {/* Content Layout */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-6">
          {step === "ORIGIN" && (
            <ReceiptSourceStep
              sourceType={data.sourceType}
              onChange={(source) => setData({ ...data, sourceType: source })}
            />
          )}

          {step === "DOCUMENT" && (
            <ReceiptDocumentStep
              data={data}
              onChange={(updated) => setData({ ...data, ...updated })}
            />
          )}

          {step === "PRODUCTS" && (
            <ReceiptConferenceStep
              items={data.items}
              onChange={(items) => setData({ ...data, items })}
            />
          )}

          {step === "DIVERGENCES" && (
            <ReceiptDivergencesStep
              data={data}
            />
          )}

          {step === "DISPOSITION" && (
            <ReceiptDispositionStep
              items={data.items}
              onChange={(items) => setData({ ...data, items })}
            />
          )}

          {step === "REVIEW" && (
            <ReceiptReviewStep
              data={data}
            />
          )}
        </div>

        {/* Persistente Summary Card */}
        <div className="lg:col-span-1">
          <div className="bg-white dark:bg-card border rounded-2xl p-5 shadow-sm space-y-4 sticky top-6">
            <h3 className="font-bold text-sm border-b pb-2">Resumo do Recebimento</h3>

            <div className="space-y-3">
              <div className="flex justify-between">
                <span className="text-muted-foreground">Origem:</span>
                <span className="font-semibold">{data.sourceType === "PURCHASE_ORDER" ? "Pedido de Compra" : "Manual Autorizado"}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Itens na Nota/Pedido:</span>
                <span className="font-semibold">{data.items.length} itens</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Volumes informados:</span>
                <span className="font-semibold">{data.volumesCount} vol</span>
              </div>
            </div>

            {/* Actions */}
            <div className="pt-4 border-t flex flex-col gap-2">
              {currentStepIndex > 0 && (
                <Button variant="outline" onClick={handleBack} className="w-full rounded-xl">
                  Voltar Etapa
                </Button>
              )}
              {step !== "REVIEW" ? (
                <Button onClick={handleNext} className="w-full rounded-xl bg-orange-500 hover:bg-orange-600 text-white font-semibold">
                  Continuar
                  <ArrowRight className="h-4 w-4 ml-1.5" />
                </Button>
              ) : (
                <Button onClick={handleFinish} disabled={loading} className="w-full rounded-xl bg-emerald-500 hover:bg-emerald-600 text-white font-semibold">
                  {loading && <Loader2 className="h-4 w-4 animate-spin mr-1.5" />}
                  Efetivar Lançamento
                </Button>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
