"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { toast } from "sonner";
import { NfceDanfePrint } from "@/components/fiscal/NfceDanfePrint";
import { Printer } from "lucide-react";

type FiscalDocument = {
  id: string;
  branchId: string;
  model: string;
  environment: string;
  status: string;
  accessKey?: string | null;
  number?: number | null;
  series?: number | null;
  saleId?: string | null;
  createdAt: string;
};

type FiscalDashboard = {
  documentsPending: number;
  documentsFailed: number;
  jobsPending: number;
  jobsFailed: number;
  pendingProductsMissingNcm: number;
  pendingProductsMissingCfop: number;
  pendingMissingCertificate: number;
  pendingMissingSeries: number;
};

type FiscalFile = {
  id: string;
  fiscalDocumentId: string;
  fileType: string;
  storageKey: string;
  sizeBytes?: number | null;
  createdAt: string;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function FiscalDocumentosPage() {
  return (
    <RouteGuard permission="fiscal.documents.view">
      <FiscalDocumentosContent />
    </RouteGuard>
  );
}

function FiscalDocumentosContent() {
  const [items, setItems] = useState<FiscalDocument[]>([]);
  const [loading, setLoading] = useState(false);
  const [status, setStatus] = useState("");
  const [model, setModel] = useState("");
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [selectedDoc, setSelectedDoc] = useState<FiscalDocument | null>(null);
  const [showDanfe, setShowDanfe] = useState(false);
  const [files, setFiles] = useState<FiscalFile[]>([]);
  const [dash, setDash] = useState<FiscalDashboard | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const url = new URL("/api/fiscal/documents", window.location.origin);
      if (status.trim()) url.searchParams.set("status", status.trim());
      if (model.trim()) url.searchParams.set("model", model.trim());
      const res = await fetch(url.toString());
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar documentos");
      setItems(Array.isArray(payload) ? (payload as FiscalDocument[]) : (payload?.items ?? payload?.data ?? []));
    } catch (e: any) {
      toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
      setItems([]);
    } finally {
      setLoading(false);
    }
  }, [model, status]);

  const loadDash = useCallback(async () => {
    try {
      const res = await fetch("/api/fiscal/dashboard");
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar dashboard");
      setDash(payload as FiscalDashboard);
    } catch {
      setDash(null);
    }
  }, []);

  useEffect(() => {
    void load();
    void loadDash();
  }, [load, loadDash]);

  useEffect(() => {
    if (!selectedId) {
      setFiles([]);
      return;
    }
    let cancelled = false;
    (async () => {
      try {
        const url = new URL("/api/fiscal/files", window.location.origin);
        url.searchParams.set("fiscalDocumentId", selectedId);
        const res = await fetch(url.toString());
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar arquivos");
        if (!cancelled) setFiles(payload as FiscalFile[]);
      } catch (e: any) {
        if (!cancelled) setFiles([]);
        toast.error("Falha ao carregar arquivos", { description: e?.message ?? "Erro" });
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [selectedId]);

  const pendingText = useMemo(() => {
    if (!dash) return "—";
    return `Pendentes: ${dash.documentsPending} docs · ${dash.jobsPending} jobs · NCM: ${dash.pendingProductsMissingNcm} · CFOP: ${dash.pendingProductsMissingCfop} · Cert: ${dash.pendingMissingCertificate} · Série: ${dash.pendingMissingSeries}`;
  }, [dash]);

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-4 p-6">
      <div className="rounded-2xl border border-border bg-background p-6">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h1 className="text-lg font-semibold">Fiscal · Documentos</h1>
            <p className="mt-1 text-sm text-muted-foreground">{pendingText}</p>
          </div>
          <Button onClick={() => void load()} type="button" variant="outline" disabled={loading}>
            {loading ? "Atualizando..." : "Atualizar"}
          </Button>
        </div>

        <div className="mt-4 grid grid-cols-1 gap-3 md:grid-cols-3">
          <label className="block">
            <span className="text-xs font-semibold text-muted-foreground">Status</span>
            <Input value={status} onChange={(e) => setStatus(e.target.value)} placeholder="pending/authorized/failed" className="mt-1" />
          </label>
          <label className="block">
            <span className="text-xs font-semibold text-muted-foreground">Modelo</span>
            <Input value={model} onChange={(e) => setModel(e.target.value)} placeholder="65 ou 55" className="mt-1" />
          </label>
          <div className="flex items-end">
            <Button onClick={() => void load()} type="button" className="w-full">Filtrar</Button>
          </div>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        <div className="rounded-2xl border border-border bg-background p-6">
          <h2 className="text-sm font-semibold">Documentos</h2>
          <div className="mt-3 space-y-2">
            {items.length === 0 ? (
              <p className="text-sm text-muted-foreground">Nenhum documento.</p>
            ) : (
              items.map((d) => (
                <button
                  key={d.id}
                  type="button"
                  onClick={() => {
                    setSelectedId(d.id);
                    setSelectedDoc(d);
                    setShowDanfe(false);
                  }}
                  className={`w-full rounded-xl border px-4 py-3 text-left transition ${selectedId === d.id ? "border-primary" : "border-border hover:bg-muted/30"}`}
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold">{d.model} · {d.status}</p>
                      <p className="mt-1 truncate text-xs text-muted-foreground">Venda: {d.saleId ?? "—"}</p>
                      <p className="mt-1 truncate text-xs text-muted-foreground">Chave: {d.accessKey ?? "—"}</p>
                    </div>
                    <div className="text-right">
                      <p className="text-xs font-semibold text-muted-foreground">Série/Nº</p>
                      <p className="mt-1 text-sm font-semibold">{d.series ?? "—"}/{d.number ?? "—"}</p>
                    </div>
                  </div>
                </button>
              ))
            )}
          </div>
        </div>

        <div className="rounded-2xl border border-border bg-background p-6">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-sm font-semibold">Arquivos & Impressão</h2>
              <p className="mt-1 text-xs text-muted-foreground">Selecione um documento para ver XML/DANFE.</p>
            </div>
            {selectedDoc?.accessKey || selectedDoc?.status === "authorized" || selectedDoc?.status === "contingency" ? (
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() => setShowDanfe((v) => !v)}
              >
                <Printer className="mr-1 h-3.5 w-3.5" />
                {showDanfe ? "Ocultar DANFE" : "Visualizar DANFE"}
              </Button>
            ) : null}
          </div>

          {showDanfe && selectedDoc ? (
            <div className="mt-4 p-3 bg-neutral-100 rounded-xl border border-border max-h-96 overflow-y-auto">
              <NfceDanfePrint
                document={{
                  id: selectedDoc.id,
                  model: selectedDoc.model,
                  number: selectedDoc.number,
                  series: selectedDoc.series,
                  accessKey: selectedDoc.accessKey,
                  status: selectedDoc.status,
                  environment: selectedDoc.environment
                }}
                compact={false}
              />
            </div>
          ) : null}

          <div className="mt-3 space-y-2">
            {selectedId && files.length === 0 ? (
              <p className="text-sm text-muted-foreground">Nenhum arquivo gerado ainda.</p>
            ) : null}

            {files.map((f) => (
              <div key={f.id} className="flex items-center justify-between gap-3 rounded-xl border border-border px-4 py-3">
                <div className="min-w-0">
                  <p className="truncate text-sm font-semibold">{f.fileType}</p>
                  <p className="mt-1 truncate text-xs text-muted-foreground">{f.storageKey}</p>
                </div>
                <div className="flex gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    onClick={() => window.open(`/api/fiscal/files/${f.id}/download`, "_blank")}
                  >
                    Baixar
                  </Button>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
