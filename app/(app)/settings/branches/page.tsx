"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { SettingsModuleHub } from "@/components/settings/settings-module";
import { branchesTabs } from "@/components/settings/modules";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

type BranchListItem = {
  id: string;
  name: string;
  code?: string | null;
  status?: string | null;
  address?: string | null;
  createdAt: string;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsBranchesPage() {
  return (
    <RouteGuard permission="admin.branches.manage">
      <SettingsBranchesContent />
    </RouteGuard>
  );
}

function SettingsBranchesContent() {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [items, setItems] = useState<BranchListItem[]>([]);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      setError(null);
      try {
        const res = await fetch("/api/settings/branches", { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar filiais");
        if (!cancelled) setItems(Array.isArray(payload) ? (payload as BranchListItem[]) : []);
      } catch (e: any) {
        if (!cancelled) {
          setItems([]);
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
  }, []);

  const total = items.length;

  const hasAddress = useMemo(() => items.filter((x) => !!x.address).length, [items]);

  return (
    <SettingsModuleHub
      title="Configurações · Filiais"
      description="Cadastro e regras por filial. Nesta fase: read-only premium (preserva listagem e detalhes existentes)."
      baseHref="/settings/branches"
      defaultTabId="branches-list"
      tabs={branchesTabs()}
      renderActive={(tab) => {
        if (tab.id !== "branches-list") return null;

        return (
          <div className="space-y-6">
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

            <section className="grid gap-4 md:grid-cols-3">
              <MetricCard label="Filiais" value={loading ? null : String(total)} />
              <MetricCard label="Com endereço" value={loading ? null : String(hasAddress)} />
              <MetricCard label="Sem endereço" value={loading ? null : String(total - hasAddress)} />
            </section>

            <Card>
              <CardHeader>
                <CardTitle>Filiais</CardTitle>
                <CardDescription>Selecione uma filial para ver os detalhes.</CardDescription>
              </CardHeader>
              <CardContent>
                {loading ? (
                  <div className="space-y-2">
                    {Array.from({ length: 6 }).map((_, i) => (
                      <Skeleton key={i} className="h-10 w-full rounded-xl" />
                    ))}
                  </div>
                ) : items.length === 0 ? (
                  <div className="rounded-xl border bg-muted/20 p-4">
                    <p className="text-sm font-semibold">Nenhuma filial cadastrada</p>
                    <p className="text-xs text-muted-foreground">Criação/edição será habilitada nas próximas fases.</p>
                  </div>
                ) : (
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>Filial</TableHead>
                        <TableHead>Código</TableHead>
                        <TableHead>Endereço</TableHead>
                        <TableHead>Status</TableHead>
                        <TableHead></TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {items.map((b) => (
                        <TableRow key={b.id}>
                          <TableCell className="font-semibold">{b.name}</TableCell>
                          <TableCell>{b.code ?? "—"}</TableCell>
                          <TableCell className="max-w-[420px] truncate">{b.address ?? "—"}</TableCell>
                          <TableCell>
                            <Badge variant={b.status === "active" ? "secondary" : "destructive"}>{b.status ?? "—"}</Badge>
                          </TableCell>
                          <TableCell className="text-right">
                            <Link href={`/settings/branches/${b.id}`}>
                              <Button size="sm" variant="outline">
                                Detalhes
                              </Button>
                            </Link>
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                )}
              </CardContent>
            </Card>
          </div>
        );
      }}
    />
  );
}

function MetricCard({ label, value }: { label: string; value: string | null }) {
  return (
    <Card>
      <CardContent className="p-4">
        <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">{label}</p>
        {value === null ? <Skeleton className="mt-2 h-6 w-20 rounded-lg" /> : <p className="mt-2 text-2xl font-semibold">{value}</p>}
      </CardContent>
    </Card>
  );
}
