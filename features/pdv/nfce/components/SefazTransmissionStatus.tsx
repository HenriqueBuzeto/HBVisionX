"use client";

import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { cn } from "@/utils/cn";
import { CheckCircle2, Loader2, XCircle } from "lucide-react";

export type TransmissionState =
  | { status: "idle" }
  | { status: "preparing" }
  | { status: "validating" }
  | { status: "transmitting" }
  | { status: "authorized"; protocol: string; accessKey: string }
  | { status: "rejected"; reason: string }
  | { status: "error"; reason: string };

export function SefazTransmissionStatus({
  open,
  onOpenChange,
  state,
  onNewSale,
  onBackToEdit
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  state: TransmissionState;
  onNewSale: () => void;
  onBackToEdit: () => void;
}) {
  const isBusy =
    state.status === "preparing" || state.status === "validating" || state.status === "transmitting";
  const canBackToEdit = state.status === "rejected" || state.status === "error";
  const canRetry = state.status === "rejected" || state.status === "error";
  const canNewSale = state.status === "authorized";

  return (
    <Dialog open={open} onOpenChange={(v) => (!isBusy ? onOpenChange(v) : null)}>
      <DialogContent
        className="max-w-xl"
        onEscapeKeyDown={(e) => {
          if (isBusy) e.preventDefault();
        }}
        onPointerDownOutside={(e) => {
          if (isBusy) e.preventDefault();
        }}
      >
        <DialogHeader>
          <DialogTitle>Transmissão SEFAZ</DialogTitle>
        </DialogHeader>

        <div className="space-y-3">
          <Step label="Preparando emissão" active={state.status === "preparing"} done={stepDone(state, "preparing")} />
          <Step label="Validando informações" active={state.status === "validating"} done={stepDone(state, "validating")} />
          <Step
            label="Transmitindo para a SEFAZ, aguarde"
            active={state.status === "transmitting"}
            done={stepDone(state, "transmitting")}
          />
        </div>

        <div className="mt-4 rounded-xl border border-border bg-background p-3">
          {state.status === "authorized" ? (
            <div className="space-y-2">
              <div className="flex items-center gap-2 font-semibold text-emerald-700 dark:text-emerald-300">
                <CheckCircle2 className="h-5 w-5" />
                Autorizado
              </div>
              <div className="text-sm text-muted-foreground">Protocolo: {state.protocol}</div>
              <div className="text-sm text-muted-foreground">
                Chave: <span className="font-mono text-foreground">{state.accessKey}</span>
              </div>
            </div>
          ) : state.status === "rejected" ? (
            <div className="space-y-2">
              <div className="flex items-center gap-2 font-semibold text-orange-700 dark:text-orange-300">
                <XCircle className="h-5 w-5" />
                Rejeitado
              </div>
              <div className="text-sm text-muted-foreground">{state.reason}</div>
            </div>
          ) : state.status === "error" ? (
            <div className="space-y-2">
              <div className="flex items-center gap-2 font-semibold text-rose-700 dark:text-rose-300">
                <XCircle className="h-5 w-5" />
                Erro de comunicação
              </div>
              <div className="text-sm text-muted-foreground">{state.reason}</div>
            </div>
          ) : (
            <div className="flex items-center gap-2 text-sm text-muted-foreground">
              <Loader2 className="h-4 w-4 animate-spin" />
              {state.status === "preparing"
                ? "Preparando emissão..."
                : state.status === "validating"
                  ? "Validando informações..."
                  : state.status === "transmitting"
                    ? "Transmitindo para a SEFAZ, aguarde..."
                    : "Processando..."}
            </div>
          )}
        </div>

        <div className="mt-4 grid grid-cols-2 gap-2">
          <Button
            variant="outline"
            onClick={() => {
              onBackToEdit();
              onOpenChange(false);
            }}
            disabled={isBusy || !canBackToEdit}
          >
            Voltar para edição
          </Button>
          <Button
            onClick={() => {
              if (canNewSale) {
                onNewSale();
                onOpenChange(false);
                return;
              }

              if (canRetry) {
                onOpenChange(false);
              }
            }}
            disabled={isBusy || (!canNewSale && !canRetry)}
          >
            {canNewSale ? "Nova venda" : "Tentar novamente"}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}

function stepDone(state: TransmissionState, step: "preparing" | "validating" | "transmitting") {
  const order = ["preparing", "validating", "transmitting"] as const;
  const idx = order.indexOf(step);
  const current = (() => {
    if (state.status === "idle") return -1;
    if (state.status === "authorized" || state.status === "rejected" || state.status === "error") {
      return order.length;
    }
    return order.indexOf(state.status);
  })();
  return current > idx;
}

function Step({ label, active, done }: { label: string; active: boolean; done: boolean }) {
  return (
    <div className="flex items-center justify-between gap-2 rounded-xl border border-border bg-background px-3 py-2">
      <span className={cn("text-sm", done ? "text-foreground" : "text-muted-foreground")}>{label}</span>
      {done ? (
        <CheckCircle2 className="h-4 w-4 text-emerald-600" />
      ) : active ? (
        <Loader2 className="h-4 w-4 animate-spin text-muted-foreground" />
      ) : (
        <span className="h-4 w-4" />
      )}
    </div>
  );
}

