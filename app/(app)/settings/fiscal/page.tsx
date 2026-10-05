"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { SettingsModuleHub } from "@/components/settings/settings-module";
import { fiscalTabs } from "@/components/settings/modules";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

type BranchListItem = {
  id: string;
  name: string;
  code?: string | null;
  status?: string | null;
  address?: string | null;
  createdAt: string;
};

type EffectiveSettings = {
  tenantId: string;
  branchId: string;
  company: { name: string; status: string };
  branch: { name: string; code?: string | null; address?: string | null; status?: string | null };
  fiscal: {
    environment: string;
    nfceEnabled: boolean;
    focusEnabled: boolean;
    emitenteCnpj?: string | null;
    emitenteIe?: string | null;
    emitenteCrt?: string | null;
    cscConfigured: boolean;
    seriesConfigured: boolean;
    series?: number | null;
    nextNumber?: number | null;
    readyForNfce: boolean;
    missing: string[];
  };
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsFiscalPage() {
  return (
    <RouteGuard permission="fiscal.settings.manage">
      <SettingsFiscalContent />
    </RouteGuard>
  );
}

const storageKey = "settings.fiscal.branchId";

function SettingsFiscalContent() {
  const [mounted, setMounted] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [branches, setBranches] = useState<BranchListItem[]>([]);
  const [branchId, setBranchId] = useState<string>("");
  const [effective, setEffective] = useState<EffectiveSettings | null>(null);

  useEffect(() => {
    setMounted(true);
  }, []);

  useEffect(() => {
    if (!mounted) return;
    let cancelled = false;

    async function loadBranches() {
      setLoading(true);
      setError(null);

      try {
        const res = await fetch("/api/settings/branches", { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar filiais");

        const list = Array.isArray(payload) ? (payload as BranchListItem[]) : [];
        if (cancelled) return;

        setBranches(list);

        const stored = window.localStorage.getItem(storageKey) ?? "";
        const initial = (stored && list.some((b) => b.id === stored) ? stored : "") || (list[0]?.id ?? "");
        setBranchId(initial);
      } catch (e: any) {
        if (cancelled) return;
        setBranches([]);
        setBranchId("");
        setEffective(null);
        setError(e?.message ?? "Falha ao carregar configurações");
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    loadBranches();
    return () => {
      cancelled = true;
    };
  }, [mounted]);

  useEffect(() => {
    if (!mounted) return;
    if (!branchId) return;

    let cancelled = false;
    async function loadEffective() {
      setLoading(true);
      setError(null);

      try {
        window.localStorage.setItem(storageKey, branchId);
        const url = new URL("/api/settings/effective", window.location.origin);
        url.searchParams.set("branchId", branchId);
        const res = await fetch(url.toString(), { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar configurações fiscais");
        if (!cancelled) setEffective(payload as EffectiveSettings);
      } catch (e: any) {
        if (!cancelled) {
          setEffective(null);
          setError(e?.message ?? "Falha ao carregar configurações fiscais");
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    loadEffective();
    return () => {
      cancelled = true;
    };
  }, [branchId, mounted]);

  const selectedBranch = useMemo(() => branches.find((b) => b.id === branchId) ?? null, [branches, branchId]);

  const pendingItems = useMemo(() => {
    const missing = effective?.fiscal.missing ?? [];
    const label: Record<string, string> = {
      emitente: "Emitente não configurado",
      cnpj: "CNPJ do emitente",
      ie: "IE do emitente",
      crt: "CRT do emitente",
      csc: "CSC (NFC-e)",
      endereco_filial: "Endereço da filial",
      serie_nfce: "Série NFC-e",
      focus_baseurl: "Focus BaseUrl",
      focus_apikey: "Focus ApiKey"
    };

    return missing.map((k) => ({ key: k, label: label[k] ?? k }));
  }, [effective?.fiscal.missing]);

  return (
    <SettingsModuleHub
      title="Configurações · Fiscal"
      description="Saúde fiscal e prontidão para emissão NFC-e por filial. Nesta fase: estrutura visual read-only (sem alterar a emissão)."
      baseHref="/settings/fiscal"
      defaultTabId="fiscal-status"
      tabs={fiscalTabs()}
      renderActive={(tab) => {
        if (tab.id !== "fiscal-status") return null;

        return (
          <div className="space-y-4">
            <header className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
              <div>
                <h2 className="text-lg font-semibold">Status fiscal</h2>
                <p className="text-sm text-muted-foreground">Prontidão para emissão NFC-e e status de configuração por filial.</p>
              </div>

              <div className="flex items-center gap-2">
                <Button variant="outline" onClick={() => window.location.reload()} disabled={!mounted || loading}>
                  Recarregar
                </Button>
                <Link href="/settings">
                  <Button variant="outline">Voltar</Button>
                </Link>
              </div>
            </header>

            {error ? (
              <Card className="border-destructive/30">
                <CardHeader>
                  <CardTitle>Erro</CardTitle>
                  <CardDescription>{error}</CardDescription>
                </CardHeader>
                <CardFooter>
                  <Button variant="outline" onClick={() => window.location.reload()}>
                    Recarregar
                  </Button>
                </CardFooter>
              </Card>
            ) : null}

            <div className="flex items-center gap-2">
              {loading && mounted ? <Skeleton className="h-10 w-44 rounded-xl" /> : null}
              {!loading && mounted ? (
                <Select value={branchId} onValueChange={setBranchId} disabled={branches.length === 0}>
                  <SelectTrigger className="min-w-64">
                    <SelectValue placeholder="Selecione a filial" />
                  </SelectTrigger>
                  <SelectContent>
                    {branches.map((b) => (
                      <SelectItem key={b.id} value={b.id}>
                        {b.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              ) : null}
            </div>

            <section className="grid gap-3 lg:grid-cols-3">
              <StatusCard
                title="Filial"
                description={selectedBranch ? selectedBranch.name : branches.length === 0 ? "Nenhuma filial" : "Selecione uma filial"}
                badge={selectedBranch ? { label: selectedBranch.code ? `Código ${selectedBranch.code}` : "Selecionada", variant: "secondary" } : null}
                loading={!mounted || loading || !selectedBranch}
                href="/settings/branches"
              />

              <StatusCard
                title="Ambiente fiscal"
                description={effective ? effective.fiscal.environment : "Carregando..."}
                badge={effective ? { label: effective.fiscal.environment === "production" ? "Produção" : "Homologação", variant: effective.fiscal.environment === "production" ? "destructive" : "secondary" } : null}
                loading={!mounted || loading || !effective}
                href="/settings/fiscal"
              />

              <StatusCard
                title="NFC-e"
                description={effective ? (effective.fiscal.nfceEnabled ? "Habilitada" : "Desabilitada") : "Carregando..."}
                badge={effective ? (effective.fiscal.nfceEnabled ? { label: "Ativa", variant: "default" } : { label: "Inativa", variant: "secondary" }) : null}
                loading={!mounted || loading || !effective}
                href="/settings/fiscal"
              />

              <StatusCard
                title="Focus Provider"
                description={effective ? (effective.fiscal.focusEnabled ? "Configurado" : "Não configurado") : "Carregando..."}
                badge={effective ? (effective.fiscal.focusEnabled ? { label: "OK", variant: "default" } : { label: "Pendente", variant: "destructive" }) : null}
                loading={!mounted || loading || !effective}
                href="/settings/fiscal"
              />

              <StatusCard
                title="CSC (NFC-e)"
                description={effective ? (effective.fiscal.cscConfigured ? "Configurado" : "Pendente") : "Carregando..."}
                badge={effective ? (effective.fiscal.cscConfigured ? { label: "OK", variant: "default" } : { label: "Pendente", variant: "destructive" }) : null}
                loading={!mounted || loading || !effective}
                href="/settings/fiscal"
              />

              <StatusCard
                title="Série / Numeração"
                description={
                  effective
                    ? effective.fiscal.seriesConfigured
                      ? `Série ${effective.fiscal.series} · Próximo ${effective.fiscal.nextNumber}`
                      : "Série NFC-e não configurada"
                    : "Carregando..."
                }
                badge={effective ? (effective.fiscal.seriesConfigured ? { label: "OK", variant: "default" } : { label: "Pendente", variant: "destructive" }) : null}
                loading={!mounted || loading || !effective}
                href="/settings/fiscal/series"
              />
            </section>

            <Card>
              <CardHeader>
                <CardTitle className="flex items-center justify-between gap-3">
                  <span>Pronto para NFC-e</span>
                  {!mounted || loading ? (
                    <Skeleton className="h-5 w-24 rounded-full" />
                  ) : effective ? (
                    <Badge variant={effective.fiscal.readyForNfce ? "default" : "destructive"}>
                      {effective.fiscal.readyForNfce ? "Pronto" : "Incompleto"}
                    </Badge>
                  ) : null}
                </CardTitle>
                <CardDescription>
                  Resultado consolidado para a filial selecionada. Esse status não altera o PDV; serve como health-check.
                </CardDescription>
              </CardHeader>
              <CardContent>
                {!mounted || loading ? (
                  <div className="space-y-2">
                    {Array.from({ length: 4 }).map((_, i) => (
                      <Skeleton key={i} className="h-5 w-full rounded-lg" />
                    ))}
                  </div>
                ) : pendingItems.length === 0 ? (
                  <div className="flex items-center justify-between gap-4 rounded-xl border bg-muted/30 p-3">
                    <div>
                      <p className="text-sm font-semibold">Nenhuma pendência crítica</p>
                      <p className="text-xs text-muted-foreground">A filial está pronta para emissão NFC-e (pré-check).</p>
                    </div>
                    <Badge>OK</Badge>
                  </div>
                ) : (
                  <div className="space-y-2">
                    {pendingItems.map((p) => (
                      <div key={p.key} className="flex items-center justify-between gap-3 rounded-xl border bg-background p-3">
                        <div>
                          <p className="text-sm font-semibold">{p.label}</p>
                          <p className="text-xs text-muted-foreground">Código: {p.key}</p>
                        </div>
                        <Badge variant="destructive">Pendente</Badge>
                      </div>
                    ))}
                  </div>
                )}
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle>Próximos passos</CardTitle>
                <CardDescription>Estrutura pronta para edição fiscal futura (com validações e auditoria).</CardDescription>
              </CardHeader>
              <CardContent className="text-sm text-muted-foreground">
                Na próxima etapa, esta área terá edição controlada para: ambiente, CSC, provider Focus, certificados e séries por filial.
                Alterações em produção exigirão confirmação e auditoria.
              </CardContent>
            </Card>
          </div>
        );
      }}
    />
  );
}

function StatusCard({
  title,
  description,
  badge,
  loading,
  href
}: {
  title: string;
  description: string;
  badge: null | { label: string; variant?: "default" | "secondary" | "destructive" };
  loading: boolean;
  href: string;
}) {
  return (
    <Link href={href} className="block">
      <Card className={loading ? "pointer-events-none" : "transition-colors hover:bg-muted/20"}>
        <CardHeader>
          <CardTitle className="flex items-center justify-between gap-3">
            <span>{title}</span>
            {badge ? <Badge variant={badge.variant}>{badge.label}</Badge> : null}
          </CardTitle>
          <CardDescription>{loading ? <Skeleton className="mt-1 h-4 w-48 rounded-lg" /> : description}</CardDescription>
        </CardHeader>
      </Card>
    </Link>
  );
}
