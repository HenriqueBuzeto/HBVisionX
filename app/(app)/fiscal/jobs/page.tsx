"use client";

import { useCallback, useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { toast } from "sonner";

type Job = {
  id: string;
  branchId: string;
  fiscalDocumentId: string;
  type: string;
  status: string;
  attempts: number;
  maxAttempts: number;
  nextAttemptAt?: string | null;
  errorMessage?: string | null;
  createdAt: string;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function FiscalJobsPage() {
  return (
    <RouteGuard permission="fiscal.documents.view">
      <FiscalJobsContent />
    </RouteGuard>
  );
}

function FiscalJobsContent() {
  const [items, setItems] = useState<Job[]>([]);
  const [loading, setLoading] = useState(false);
  const [status, setStatus] = useState("");

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const url = new URL("/api/fiscal/jobs", window.location.origin);
      if (status.trim()) url.searchParams.set("status", status.trim());
      const res = await fetch(url.toString());
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar jobs");
      setItems(Array.isArray(payload) ? (payload as Job[]) : (payload?.items ?? payload?.data ?? []));
    } catch (e: any) {
      toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
      setItems([]);
    } finally {
      setLoading(false);
    }
  }, [status]);

  const retry = async (id: string) => {
    try {
      const res = await fetch(`/api/fiscal/jobs/${id}/retry`, { method: "POST" });
      if (!res.ok && res.status !== 204) {
        const payload = await res.json().catch(() => null);
        throw new Error(payload?.message ?? "Falha ao reenfileirar");
      }
      toast.success("Job reenfileirado");
      await load();
    } catch (e: any) {
      toast.error("Falha ao reenfileirar", { description: e?.message ?? "Erro" });
    }
  };

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-4 p-6">
      <div className="rounded-2xl border border-border bg-background p-6">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h1 className="text-lg font-semibold">Fiscal · Jobs</h1>
            <p className="mt-1 text-sm text-muted-foreground">Reenfileire jobs com erro para reprocessar.</p>
          </div>
          <Button onClick={() => void load()} type="button" variant="outline" disabled={loading}>
            {loading ? "Atualizando..." : "Atualizar"}
          </Button>
        </div>

        <div className="mt-4 grid grid-cols-1 gap-3 md:grid-cols-3">
          <label className="block">
            <span className="text-xs font-semibold text-muted-foreground">Status</span>
            <Input value={status} onChange={(e) => setStatus(e.target.value)} placeholder="failed/pending/retrying" className="mt-1" />
          </label>
          <div className="flex items-end">
            <Button onClick={() => void load()} type="button" className="w-full">Filtrar</Button>
          </div>
        </div>
      </div>

      <div className="rounded-2xl border border-border bg-background p-6">
        <h2 className="text-sm font-semibold">Lista</h2>
        <div className="mt-3 space-y-2">
          {items.length === 0 ? (
            <p className="text-sm text-muted-foreground">Nenhum job.</p>
          ) : (
            items.map((j) => (
              <div key={j.id} className="rounded-xl border border-border px-4 py-3">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold">{j.type} · {j.status}</p>
                    <p className="mt-1 truncate text-xs text-muted-foreground">Doc: {j.fiscalDocumentId}</p>
                    <p className="mt-1 truncate text-xs text-muted-foreground">
                      Tentativas: {j.attempts}/{j.maxAttempts}
                      {j.nextAttemptAt ? ` · Próxima: ${j.nextAttemptAt}` : ""}
                    </p>
                    {j.errorMessage ? <p className="mt-2 text-xs font-semibold text-destructive">{j.errorMessage}</p> : null}
                  </div>
                  <div className="flex gap-2">
                    <Button type="button" variant="outline" onClick={() => retry(j.id)} disabled={j.status === "processing"}>
                      Retry
                    </Button>
                  </div>
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
