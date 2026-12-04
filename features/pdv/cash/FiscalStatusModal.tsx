"use client";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { cn } from "@/utils/cn";
import { useEffect, useMemo, useRef, useState } from "react";
import { NfceDanfePrint } from "@/components/fiscal/NfceDanfePrint";
import { Printer } from "lucide-react";

type FiscalStatusModalProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  saleId?: string;
  bootstrapError?: string | null;
  onRetry?: () => void;
};

type IssueResponse = {
  fiscalDocumentId?: string;
  fiscalJobId?: string;
  status?: string;
  message?: string;
};

type DocumentDto = {
  id: string;
  branchId: string;
  model: string;
  environment: string;
  status: string;
  accessKey?: string;
  number?: number;
  series?: number;
  sefazStatusCode?: string;
  sefazMessage?: string;
  saleId?: string;
  createdAt: string;
};

const statusLabel: Record<string, string> = {
  pending: "Aguardando processamento fiscal",
  generating_xml: "Gerando XML",
  signed: "Assinando",
  transmitting: "Transmitindo",
  authorized: "Autorizada",
  rejected: "Rejeitada",
  failed: "Falha",
  contingency: "Contingência",
  draft: "Rascunho"
};

export function FiscalStatusModal({ open, onOpenChange, saleId, bootstrapError, onRetry }: FiscalStatusModalProps) {
  const [step, setStep] = useState<"done" | "creating" | "waiting" | "error">("done");
  const [error, setError] = useState<string | null>(null);
  const [issue, setIssue] = useState<IssueResponse | null>(null);
  const [doc, setDoc] = useState<DocumentDto | null>(null);
  const [loadingDoc, setLoadingDoc] = useState(false);
  const [retryNonce, setRetryNonce] = useState(0);
  const pollRef = useRef<number | null>(null);

  const docId = issue?.fiscalDocumentId;
  const currentStatus = doc?.status ?? issue?.status ?? "pending";

  const fixHint = useMemo(() => {
    const code = (doc?.sefazStatusCode ?? "").toLowerCase();
    if (!code.startsWith("preflight:")) return null;
    if (code.includes("emit") || code.includes("crt") || code.includes("address")) return "corrigir emitente";
    if (code.includes("prod") || code.includes("item")) return "corrigir produto";
    if (code.includes("payment")) return "corrigir pagamento";
    if (code.includes("customer")) return "corrigir cliente";
    if (code.includes("series")) return "corrigir série fiscal";
    if (code.includes("provider")) return "corrigir provider";
    return "corrigir dados fiscais";
  }, [doc?.sefazStatusCode]);

  const fixRoute = useMemo(() => {
    const code = (doc?.sefazStatusCode ?? "").toLowerCase();
    if (!code.startsWith("preflight:")) return null;
    if (code.includes("emit") || code.includes("crt") || code.includes("address")) return "/fiscal/configuracoes";
    if (code.includes("prod") || code.includes("item")) return "/fiscal/produtos-pendentes";
    if (code.includes("payment")) return "/pdv";
    if (code.includes("customer")) return "/clientes";
    if (code.includes("series")) return "/fiscal/series";
    if (code.includes("provider")) return "/fiscal/provider";
    return null;
  }, [doc?.sefazStatusCode]);

  const [showDanfe, setShowDanfe] = useState(false);

  const canClose = useMemo(() => {
    if (step === "error") return true;
    if (step === "done") return true;
    return currentStatus === "authorized" || currentStatus === "rejected" || currentStatus === "failed" || currentStatus === "contingency";
  }, [currentStatus, step]);

  useEffect(() => {
    if (!open) {
      setStep("done");
      setError(null);
      setIssue(null);
      setDoc(null);
      setLoadingDoc(false);
      setRetryNonce(0);
      if (pollRef.current) window.clearInterval(pollRef.current);
      pollRef.current = null;
      return;
    }

    if (bootstrapError) {
      setStep("error");
      setError(bootstrapError);
      return;
    }

    if (!saleId) {
      setStep("error");
      setError("Venda sem saleId no backend. Não foi possível iniciar o fiscal.");
      return;
    }

    let cancelled = false;

    async function create() {
      setStep("creating");
      setError(null);

      try {
        const res = await fetch(`/api/fiscal/nfce/from-sale/${saleId}`, { method: "POST" });
        const payload = (await res.json().catch(() => null)) as any;
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao criar NFC-e");
        if (cancelled) return;
        setIssue(payload);
        setStep("waiting");
      } catch (e: any) {
        if (cancelled) return;
        setStep("error");
        setError(e?.message ?? "Falha ao criar NFC-e");
      }
    }

    void create();

    return () => {
      cancelled = true;
    };
  }, [bootstrapError, open, retryNonce, saleId]);

  useEffect(() => {
    if (!open) return;
    if (!docId) return;

    async function loadDoc() {
      setLoadingDoc(true);
      try {
        const res = await fetch(`/api/fiscal/documents/${docId}`, { method: "GET" });
        const payload = (await res.json().catch(() => null)) as any;
        if (res.ok) setDoc(payload as DocumentDto);
      } finally {
        setLoadingDoc(false);
      }
    }

    void loadDoc();

    if (pollRef.current) window.clearInterval(pollRef.current);
    pollRef.current = window.setInterval(() => {
      void loadDoc();
    }, 1500);

    return () => {
      if (pollRef.current) window.clearInterval(pollRef.current);
      pollRef.current = null;
    };
  }, [docId, open]);

  const title = "NFC-e";
  const description =
    step === "creating"
      ? "Criando NFC-e e enfileirando para processamento fiscal."
      : step === "waiting"
        ? "Aguardando o processamento fiscal."
        : step === "error"
          ? "Não foi possível iniciar o fiscal."
          : "";

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next && !canClose) return;
        onOpenChange(next);
      }}
    >
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>

        <div className="space-y-3">
          <div className="rounded-2xl border border-border bg-background p-4">
            <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">Etapas</p>
            <div className="mt-3 space-y-2">
              <StepRow label="1. Venda finalizada" active done />
              <StepRow label="2. Criando NFC-e" active={step === "creating" || step === "waiting" || step === "error"} done={step !== "done" && step !== "creating"} />
              <StepRow label="3. Aguardando processamento fiscal" active={step === "waiting"} done={currentStatus !== "pending"} />
            </div>
          </div>

          <div className="rounded-2xl border border-border bg-background p-4">
            <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">Status</p>
            <p className="mt-2 text-sm font-semibold text-foreground">
              {statusLabel[currentStatus] ?? currentStatus}
              {loadingDoc ? <span className="ml-2 text-xs font-semibold text-muted-foreground">(atualizando...)</span> : null}
            </p>
            {issue?.message ? <p className="mt-1 text-xs text-muted-foreground">{issue.message}</p> : null}
            {error ? <p className="mt-2 text-sm font-semibold text-destructive">{error}</p> : null}
            {doc?.sefazMessage ? <p className="mt-2 text-sm font-semibold text-destructive">{doc.sefazMessage}</p> : null}
            {fixHint ? <p className="mt-1 text-xs font-semibold text-muted-foreground">Sugestão: {fixHint}</p> : null}
            {fixRoute ? (
              <div className="mt-3">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => {
                    window.open(fixRoute, "_blank");
                  }}
                >
                  {fixHint ? fixHint : "Corrigir"}
                </Button>
              </div>
            ) : null}
            {doc?.accessKey ? <p className="mt-2 text-xs text-muted-foreground">Chave: {doc.accessKey}</p> : null}
          </div>

          {!canClose ? (
            <p className="text-xs font-semibold text-muted-foreground">
              Aguarde o processamento fiscal para fechar.
            </p>
          ) : null}

          {showDanfe && doc ? (
            <div className="mt-3 p-2 bg-neutral-100 rounded-xl border border-border max-h-72 overflow-y-auto">
              <NfceDanfePrint
                document={{
                  id: doc.id,
                  model: doc.model,
                  number: doc.number,
                  series: doc.series,
                  accessKey: doc.accessKey,
                  status: doc.status,
                  environment: doc.environment,
                  sefazStatusCode: doc.sefazStatusCode,
                  sefazMessage: doc.sefazMessage
                }}
                compact={true}
              />
            </div>
          ) : null}
        </div>

        <DialogFooter className={cn("gap-2 sm:justify-between")}> 
          <div className="flex gap-2">
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={!canClose}
            >
              Voltar para o PDV
            </Button>
            {doc?.accessKey || currentStatus === "authorized" || currentStatus === "contingency" ? (
              <Button
                type="button"
                variant="secondary"
                data-testid="btn-view-danfe"
                onClick={() => setShowDanfe((v) => !v)}
              >
                <Printer className="mr-1 h-3.5 w-3.5" />
                {showDanfe ? "Ocultar Cupom" : "Visualizar Cupom (DANFE)"}
              </Button>
            ) : null}
          </div>
          <div className="flex gap-2">
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                onRetry?.();
                setError(null);
                setIssue(null);
                setDoc(null);
                setStep("done");
                setRetryNonce((v) => v + 1);
              }}
              disabled={!saleId || step === "creating"}
            >
              Tentar novamente
            </Button>
          </div>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function StepRow({ label, active, done }: { label: string; active: boolean; done: boolean }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className={cn("text-sm font-semibold", done ? "text-foreground" : active ? "text-foreground" : "text-muted-foreground")}>
        {label}
      </span>
      <span
        className={cn(
          "text-xs font-semibold",
          done ? "text-emerald-600" : active ? "text-amber-600" : "text-muted-foreground"
        )}
      >
        {done ? "OK" : active ? "..." : "—"}
      </span>
    </div>
  );
}
