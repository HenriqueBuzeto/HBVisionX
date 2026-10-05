"use client";

import React, { useEffect, useState } from "react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Building2, Calendar, Clock, CheckCircle2, ShieldCheck, AlertCircle, Loader2, Send } from "lucide-react";
import { toast } from "sonner";
import { cn } from "@/lib/utils";

export interface LaboratoryOption {
  id: string;
  name: string;
  contactName?: string;
  phone?: string;
  defaultDeadlineDays?: number;
}

interface LaboratorySelectionModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  hasOpticalItems: boolean;
  saleId?: string;
  customerId?: string;
  customerName?: string;
  branchId?: string;
  items: Array<{
    productCode: string;
    description: string;
    qty: number;
    unitPrice: number;
    itemType?: string;
  }>;
  onConfirmOrder: (workOrderData: {
    laboratoryId: string;
    laboratoryName: string;
    promisedDate: string;
    notes?: string;
  }) => Promise<void>;
  onSkipLaboratory: () => void;
}

export function LaboratorySelectionModal({
  open,
  onOpenChange,
  hasOpticalItems,
  saleId,
  customerName,
  items,
  onConfirmOrder,
  onSkipLaboratory
}: LaboratorySelectionModalProps) {
  const [laboratories, setLaboratories] = useState<LaboratoryOption[]>([]);
  const [loadingLabs, setLoadingLabs] = useState(false);
  const [selectedLabId, setSelectedLabId] = useState<string>("");
  const [promisedDate, setPromisedDate] = useState<string>("");
  const [notes, setNotes] = useState<string>("");
  const [submitting, setSubmitting] = useState(false);

  // Busca laboratórios cadastrados via API do backend
  useEffect(() => {
    if (!open) return;

    let isMounted = true;
    const fetchLabs = async () => {
      setLoadingLabs(true);
      try {
        const res = await fetch("/api/cadastros/laboratorios");
        if (res.ok) {
          const payload = await res.json();
          const list = Array.isArray(payload)
            ? payload
            : Array.isArray(payload?.items)
            ? payload.items.map((it: any) => ({
                id: it.id,
                name: it.data?.name || it.name || "Laboratório",
                contactName: it.data?.contactName || it.contactName,
                phone: it.data?.phone || it.phone,
                defaultDeadlineDays: it.data?.defaultDeadlineDays || it.defaultDeadlineDays || 5
              }))
            : [];

          if (isMounted) {
            setLaboratories(list);
            if (list.length > 0) {
              const firstLab = list[0];
              setSelectedLabId(firstLab.id);
              // Calcula data de entrega estimada com base no prazo padrão do laboratório
              const deadline = firstLab.defaultDeadlineDays || 5;
              const date = new Date();
              date.setDate(date.getDate() + deadline);
              setPromisedDate(date.toISOString().split("T")[0]);
            }
          }
        }
      } catch (e) {
        console.error("Erro ao carregar laboratórios:", e);
      } finally {
        if (isMounted) setLoadingLabs(false);
      }
    };

    fetchLabs();

    return () => {
      isMounted = false;
    };
  }, [open]);

  // Atualiza a data de entrega ao trocar o laboratório selecionado
  const handleSelectLab = (labId: string) => {
    setSelectedLabId(labId);
    const lab = laboratories.find((l) => l.id === labId);
    const deadline = lab?.defaultDeadlineDays || 5;
    const date = new Date();
    date.setDate(date.getDate() + deadline);
    setPromisedDate(date.toISOString().split("T")[0]);
  };

  const handleConfirm = async () => {
    if (!selectedLabId) {
      toast.error("Selecione o laboratório para envio do pedido.");
      return;
    }
    if (!promisedDate) {
      toast.error("Informe a data de entrega prometida ao cliente.");
      return;
    }

    const lab = laboratories.find((l) => l.id === selectedLabId);
    setSubmitting(true);
    try {
      await onConfirmOrder({
        laboratoryId: selectedLabId,
        laboratoryName: lab?.name || "Laboratório",
        promisedDate,
        notes
      });
    } catch (e: any) {
      toast.error(e?.message || "Falha ao encaminhar Ordem de Serviço para o laboratório.");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-xl rounded-3xl border-0 bg-white dark:bg-zinc-950 p-6 shadow-2xl">
        <DialogHeader className="space-y-2">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-amber-500/10 text-amber-600 dark:text-amber-400 ring-1 ring-amber-500/20">
              <Building2 className="h-6 w-6" />
            </div>
            <div>
              <DialogTitle className="text-xl font-bold tracking-tight text-foreground">
                Encaminhar para Laboratório & Montagem
              </DialogTitle>
              <DialogDescription className="text-xs text-muted-foreground">
                Selecione o laboratório responsável e defina o SLA de entrega para gerar a Ordem de Serviço (OS).
              </DialogDescription>
            </div>
          </div>
        </DialogHeader>

        <div className="mt-4 space-y-4">
          {/* Informações da Venda / Cliente */}
          <div className="rounded-2xl border border-black/5 dark:border-white/10 bg-neutral-50 dark:bg-zinc-900/50 p-3.5 text-xs space-y-1">
            <div className="flex justify-between text-muted-foreground">
              <span>Cliente: <strong className="text-foreground font-semibold">{customerName || "Consumidor Final"}</strong></span>
              <span>Itens Óticos: <strong className="text-amber-600 dark:text-amber-400 font-semibold">{(items || []).length} item(ns)</strong></span>
            </div>
            {saleId && (
              <p className="text-[11px] text-muted-foreground">Venda Vinculada: #{saleId.substring(0, 8)}</p>
            )}
          </div>

          {/* Seleção do Laboratório */}
          <div>
            <label className="block text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-2">
              Laboratório Parceiro
            </label>
            {loadingLabs ? (
              <div className="flex items-center justify-center py-6 text-xs text-muted-foreground gap-2">
                <Loader2 className="h-4 w-4 animate-spin text-primary" />
                Carregando laboratórios credenciados...
              </div>
            ) : laboratories.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-amber-300 dark:border-amber-700/50 bg-amber-50/50 dark:bg-amber-950/20 p-4 text-center">
                <AlertCircle className="mx-auto h-6 w-6 text-amber-500 mb-1" />
                <p className="text-xs font-semibold text-amber-900 dark:text-amber-300">
                  Nenhum laboratório cadastrado
                </p>
                <p className="text-[11px] text-amber-700 dark:text-amber-400 mt-0.5">
                  Cadastre laboratórios em &quot;Cadastros &gt; Laboratórios&quot; ou continue o fluxo manual de montagem.
                </p>
              </div>
            ) : (
              <div className="grid grid-cols-1 gap-2 max-h-48 overflow-y-auto pr-1">
                {laboratories.map((lab) => {
                  const selected = lab.id === selectedLabId;
                  return (
                    <button
                      key={lab.id}
                      type="button"
                      onClick={() => handleSelectLab(lab.id)}
                      className={cn(
                        "flex items-center justify-between rounded-2xl border p-3 text-left transition-all duration-200",
                        selected
                          ? "border-amber-500/40 bg-amber-500/10 ring-2 ring-amber-500/20 text-foreground"
                          : "border-black/5 dark:border-white/10 bg-white dark:bg-zinc-900 hover:bg-neutral-50 dark:hover:bg-zinc-800/50 text-muted-foreground"
                      )}
                    >
                      <div className="space-y-0.5">
                        <div className="flex items-center gap-2">
                          <span className="text-sm font-bold text-foreground">{lab.name}</span>
                          {lab.defaultDeadlineDays && (
                            <span className="rounded-full bg-neutral-200/60 dark:bg-zinc-800 px-2 py-0.5 text-[10px] font-semibold text-muted-foreground">
                              Prazo: {lab.defaultDeadlineDays} dias úteis
                            </span>
                          )}
                        </div>
                        {lab.contactName && (
                          <p className="text-xs text-muted-foreground">Contato: {lab.contactName} {lab.phone ? `(${lab.phone})` : ""}</p>
                        )}
                      </div>
                      {selected && <CheckCircle2 className="h-5 w-5 text-amber-500 shrink-0" />}
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {/* Prazo e SLA de Entrega Prometida ao Cliente */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
            <div>
              <label className="block text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1.5 flex items-center gap-1.5">
                <Calendar className="h-3.5 w-3.5 text-primary" />
                Data Prometida ao Cliente
              </label>
              <Input
                type="date"
                value={promisedDate}
                onChange={(e) => setPromisedDate(e.target.value)}
                className="h-10 rounded-2xl border-black/10 dark:border-white/10 text-sm font-semibold"
              />
            </div>
            <div>
              <label className="block text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1.5 flex items-center gap-1.5">
                <Clock className="h-3.5 w-3.5 text-primary" />
                Observações de Laboratório
              </label>
              <Input
                type="text"
                placeholder="Ex.: Tratamento AR verde, corte fino"
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                className="h-10 rounded-2xl border-black/10 dark:border-white/10 text-sm"
              />
            </div>
          </div>
        </div>

        <DialogFooter className="mt-6 flex flex-col-reverse sm:flex-row gap-2 sm:justify-between border-t border-black/5 dark:border-white/10 pt-4">
          <Button
            type="button"
            variant="ghost"
            onClick={onSkipLaboratory}
            disabled={submitting}
            className="rounded-2xl text-xs text-muted-foreground hover:text-foreground"
          >
            Finalizar sem enviar ao laboratório agora
          </Button>

          <Button
            type="button"
            onClick={handleConfirm}
            disabled={submitting || (laboratories.length > 0 && !selectedLabId)}
            className="rounded-2xl bg-amber-500 hover:bg-amber-600 text-black font-bold h-11 px-6 shadow-md shadow-amber-500/20"
          >
            {submitting ? (
              <>
                <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                Encaminhando...
              </>
            ) : (
              <>
                <Send className="mr-2 h-4 w-4" />
                Gerar OS & Encaminhar
              </>
            )}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
