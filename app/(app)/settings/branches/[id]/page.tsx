"use client";

import Link from "next/link";
import { useEffect, useState, use } from "react";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";

type BranchDetail = {
  id: string;
  name: string;
  code?: string | null;
  address?: string | null;
  status: string;
  createdAt: string;
  updatedAt: string;
};

export default function SettingsBranchDetailPage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<BranchDetail | null>(null);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      setError(null);
      try {
        const res = await fetch(`/api/settings/branches/${params.id}`, { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar filial");
        if (!cancelled) setData(payload as BranchDetail);
      } catch (e: any) {
        if (!cancelled) {
          setData(null);
          setError(e?.message ?? "Falha ao carregar");
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }
    load();
    return () => {
      cancelled = true;
    };
  }, [params.id]);

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold">Configurações · Filial</h1>
          <p className="text-sm text-muted-foreground">Detalhes da filial (somente leitura nesta fase).</p>
        </div>
        <div className="flex items-center gap-2">
          <Link href="/settings/branches">
            <Button variant="outline">Voltar</Button>
          </Link>
          <Link href="/settings">
            <Button variant="outline">Overview</Button>
          </Link>
        </div>
      </div>

      {error ? (
        <Card className="border-destructive/30">
          <CardHeader>
            <CardTitle>Erro</CardTitle>
            <CardDescription>{error}</CardDescription>
          </CardHeader>
          <CardContent>
            <Button variant="outline" onClick={() => window.location.reload()}>
              Recarregar
            </Button>
          </CardContent>
        </Card>
      ) : null}

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center justify-between gap-3">
            <span>{loading ? <Skeleton className="h-5 w-40 rounded-lg" /> : data?.name ?? "Filial"}</span>
            {loading ? <Skeleton className="h-5 w-20 rounded-full" /> : data ? (
              <Badge variant={data.status === "active" ? "secondary" : "destructive"}>{data.status}</Badge>
            ) : null}
          </CardTitle>
          <CardDescription>Identificação, código e endereço.</CardDescription>
        </CardHeader>
        <CardContent>
          {loading ? (
            <div className="grid gap-3 sm:grid-cols-2">
              {Array.from({ length: 6 }).map((_, i) => (
                <Skeleton key={i} className="h-20 rounded-xl" />
              ))}
            </div>
          ) : data ? (
            <div className="grid gap-3 sm:grid-cols-2">
              <Info label="BranchId" value={data.id} mono />
              <Info label="Código" value={data.code ?? "—"} />
              <Info label="Criado em" value={data.createdAt} mono />
              <Info label="Atualizado em" value={data.updatedAt} mono />
              <div className="sm:col-span-2">
                <Info label="Endereço (raw)" value={data.address ?? "—"} mono />
              </div>
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">Sem dados.</p>
          )}
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Próximos passos</CardTitle>
          <CardDescription>Estrutura preparada para edição futura.</CardDescription>
        </CardHeader>
        <CardContent className="text-sm text-muted-foreground">
          Nesta próxima fase, aqui você poderá editar endereço, responsável, regras operacionais da filial e configurações fiscais.
        </CardContent>
      </Card>
    </div>
  );
}

function Info({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="rounded-xl border bg-background p-3">
      <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">{label}</p>
      <p className={mono ? "mt-1 font-mono text-xs" : "mt-1 text-sm font-semibold"}>{value}</p>
    </div>
  );
}
