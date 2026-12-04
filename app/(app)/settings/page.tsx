"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Button } from "@/components/ui/button";
import { cn } from "@/utils/cn";

type CompanySettings = {
  tenantId: string;
  name: string;
  status: string;
  createdAt: string;
  updatedAt: string;
};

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

const storageKey = "settings:selectedBranchId";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsOverviewPage() {
  return (
    <RouteGuard permission="admin.access">
      <SettingsOverviewContent />
    </RouteGuard>
  );
}

function SettingsOverviewContent() {
  const [mounted, setMounted] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [company, setCompany] = useState<CompanySettings | null>(null);
  const [branches, setBranches] = useState<BranchListItem[]>([]);
  const [branchId, setBranchId] = useState<string>("");
  const [effective, setEffective] = useState<EffectiveSettings | null>(null);

  useEffect(() => {
    setMounted(true);
  }, []);

  useEffect(() => {
    if (!mounted) return;

    let cancelled = false;

    async function loadBase() {
      setLoading(true);
      setError(null);

      try {
        const [companyRes, branchesRes] = await Promise.all([
          fetch("/api/settings/company", { method: "GET" }),
          fetch("/api/settings/branches", { method: "GET" })
        ]);

        const companyPayload = await companyRes.json().catch(() => null);
        const branchesPayload = await branchesRes.json().catch(() => null);

        if (!companyRes.ok) throw new Error(companyPayload?.message ?? "Falha ao carregar empresa");
        if (!branchesRes.ok) throw new Error(branchesPayload?.message ?? "Falha ao carregar filiais");

        if (cancelled) return;

        setCompany(companyPayload as CompanySettings);
        setBranches(Array.isArray(branchesPayload) ? (branchesPayload as BranchListItem[]) : []);

        const stored = window.localStorage.getItem(storageKey) ?? "";
        const initial =
          (stored && (branchesPayload as BranchListItem[]).some((b) => b.id === stored) ? stored : "") ||
          ((branchesPayload as BranchListItem[])[0]?.id ?? "");

        setBranchId(initial);
      } catch (e: any) {
        if (cancelled) return;
        setCompany(null);
        setBranches([]);
        setBranchId("");
        setEffective(null);
        setError(e?.message ?? "Falha ao carregar configurações");
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    loadBase();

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
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar configurações efetivas");
        if (!cancelled) setEffective(payload as EffectiveSettings);
      } catch (e: any) {
        if (!cancelled) {
          setEffective(null);
          setError(e?.message ?? "Falha ao carregar configurações efetivas");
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
    const missing = effective?.fiscal?.missing ?? [];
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
  }, [effective?.fiscal?.missing]);

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-semibold">Configurações</h1>
          <p className="text-sm text-muted-foreground">Visão geral e status operacional por filial.</p>
        </div>

        <div className="flex items-center gap-2">
          {loading && mounted ? <Skeleton className="h-10 w-44 rounded-xl" /> : null}
          {!loading && mounted ? (
            <Select
              value={branchId}
              onValueChange={(v) => {
                setBranchId(v);
              }}
              disabled={branches.length === 0}
            >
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
      </div>

      {error ? (
        <Card className="border-destructive/30">
          <CardHeader>
            <CardTitle>Erro ao carregar</CardTitle>
            <CardDescription>{error}</CardDescription>
          </CardHeader>
          <CardFooter>
            <Button
              variant="outline"
              onClick={() => {
                window.location.reload();
              }}
            >
              Recarregar
            </Button>
          </CardFooter>
        </Card>
      ) : null}

      <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        <StatusCard
          title="Empresa"
          description={company ? company.name : "Carregando..."}
          badge={company ? (company.status === "active" ? { label: "Ativa", variant: "default" } : { label: company.status, variant: "secondary" }) : null}
          loading={!mounted || loading || !company}
          href="/settings/company"
        />

        <StatusCard
          title="Filial"
          description={selectedBranch ? selectedBranch.name : branches.length === 0 ? "Nenhuma filial" : "Selecione uma filial"}
          badge={selectedBranch ? { label: selectedBranch.code ? `Código ${selectedBranch.code}` : "Selecionada", variant: "secondary" } : null}
          loading={!mounted || loading || !selectedBranch}
          href="/settings/branches"
        />

        <StatusCard
          title="Fiscal / NFC-e"
          description={effective ? `Ambiente: ${effective.fiscal?.environment ?? "homologação"}` : "Carregando..."}
          badge={
            effective
              ? effective.fiscal?.readyForNfce
                ? { label: "Pronto", variant: "default" }
                : { label: "Incompleto", variant: "destructive" }
              : null
          }
          loading={!mounted || loading || !effective}
          href="/settings/fiscal"
        />

        <StatusCard
          title="Focus Provider"
          description={effective ? (effective.fiscal?.focusEnabled ? "Ativo" : "Não configurado") : "Carregando..."}
          badge={effective ? (effective.fiscal?.focusEnabled ? { label: "OK", variant: "default" } : { label: "Atenção", variant: "secondary" }) : null}
          loading={!mounted || loading || !effective}
          href="/settings/fiscal"
        />

        <StatusCard
          title="CSC (NFC-e)"
          description={effective ? (effective.fiscal?.cscConfigured ? "Configurado" : "Pendente") : "Carregando..."}
          badge={effective ? (effective.fiscal?.cscConfigured ? { label: "OK", variant: "default" } : { label: "Pendente", variant: "destructive" }) : null}
          loading={!mounted || loading || !effective}
          href="/settings/fiscal"
        />

        <StatusCard
          title="Série / Numeração"
          description={
            effective
              ? effective.fiscal?.seriesConfigured
                ? `Série ${effective.fiscal?.series ?? 1} · Próximo ${effective.fiscal?.nextNumber ?? 1}`
                : "Série NFC-e não configurada"
              : "Carregando..."
          }
          badge={effective ? (effective.fiscal?.seriesConfigured ? { label: "OK", variant: "default" } : { label: "Pendente", variant: "destructive" }) : null}
          loading={!mounted || loading || !effective}
          href="/settings/fiscal/series"
        />
      </section>

      <section className="grid gap-4 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Pendências</CardTitle>
            <CardDescription>Itens que impedem a emissão NFC-e para a filial selecionada.</CardDescription>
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
                  <p className="text-xs text-muted-foreground">A filial está pronta para NFC-e (pré-check).</p>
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
          <CardFooter className="justify-end gap-2">
            <Link href="/settings/fiscal">
              <Button variant="outline" size="sm">
                Abrir Fiscal
              </Button>
            </Link>
            <Link href="/settings/fiscal/series">
              <Button variant="outline" size="sm">
                Abrir Séries
              </Button>
            </Link>
          </CardFooter>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Atalhos</CardTitle>
            <CardDescription>Navegue para as seções de configuração.</CardDescription>
          </CardHeader>
          <CardContent>
            <div className="grid gap-3 sm:grid-cols-2">
              <ShortcutCard href="/settings/company" title="Empresa" description="Dados cadastrais e status" />
              <ShortcutCard href="/settings/branches" title="Filiais" description="Gerenciar filiais" />
              <ShortcutCard href="/settings/fiscal" title="Fiscal" description="NFC-e, Focus, CSC" />
              <ShortcutCard href="/settings/pdv" title="PDV" description="Regras operacionais" />
              <ShortcutCard href="/settings/cash" title="Caixa" description="Regras do caixa" />
              <ShortcutCard href="/settings/printing" title="Impressão" description="Impressoras e DANFE" />
              <ShortcutCard href="/settings/stock" title="Estoque" description="Políticas e validações" />
              <ShortcutCard href="/settings/sales" title="Vendas" description="Descontos, comissões" />
              <ShortcutCard href="/settings/finance" title="Financeiro" description="Plano de contas, juros" />
              <ShortcutCard href="/settings/users-permissions" title="Usuários e permissões" description="Acessos e sessões" />
              <ShortcutCard href="/settings/integrations" title="Integrações" description="Focus, WhatsApp, API" />
              <ShortcutCard href="/settings/audit" title="Auditoria" description="Histórico e segurança" />
            </div>

            <div className="mt-5 rounded-xl border bg-muted/20 p-4">
              <div className="flex items-start justify-between gap-4">
                <div>
                  <p className="text-sm font-semibold">Preferências do painel</p>
                  <p className="text-xs text-muted-foreground">Ajustes rápidos (modo leitura nesta fase).</p>
                </div>
                <Badge variant="secondary">Em breve</Badge>
              </div>

              <div className="mt-4 grid gap-3 sm:grid-cols-2">
                <label className="group flex cursor-not-allowed items-center gap-3 rounded-xl border bg-background/60 p-3 opacity-80">
                  <input
                    type="checkbox"
                    disabled
                    checked
                    readOnly
                    className="h-4 w-4 rounded border-input accent-orange-500"
                  />
                  <div className="min-w-0">
                    <p className="text-sm font-medium leading-none">Exibir saúde fiscal no overview</p>
                    <p className="mt-1 text-xs text-muted-foreground">Mostra status NFC-e por filial.</p>
                  </div>
                </label>

                <label className="group flex cursor-not-allowed items-center gap-3 rounded-xl border bg-background/60 p-3 opacity-80">
                  <input type="checkbox" disabled checked={false} readOnly className="h-4 w-4 rounded border-input accent-orange-500" />
                  <div className="min-w-0">
                    <p className="text-sm font-medium leading-none">Alertas proativos</p>
                    <p className="mt-1 text-xs text-muted-foreground">Avisos quando faltar CSC/série.</p>
                  </div>
                </label>

                <label className="group flex cursor-not-allowed items-center gap-3 rounded-xl border bg-background/60 p-3 opacity-80">
                  <input type="checkbox" disabled checked={false} readOnly className="h-4 w-4 rounded border-input accent-orange-500" />
                  <div className="min-w-0">
                    <p className="text-sm font-medium leading-none">Modo auditoria</p>
                    <p className="mt-1 text-xs text-muted-foreground">Exibir histórico de alterações (futuro).</p>
                  </div>
                </label>

                <div className="flex items-center justify-end gap-2 rounded-xl border bg-background/60 p-3">
                  <Button size="sm" variant="outline" disabled>
                    Aplicar
                  </Button>
                  <Button size="sm" disabled>
                    Salvar
                  </Button>
                </div>
              </div>
            </div>
          </CardContent>
        </Card>
      </section>
    </div>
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
      <Card className={cn("transition-colors hover:bg-muted/20", loading ? "pointer-events-none" : "")}> 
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

function ShortcutCard({ href, title, description }: { href: string; title: string; description: string }) {
  return (
    <Link href={href} className="block">
      <div className="rounded-xl border bg-background p-3 transition-colors hover:bg-muted/20">
        <p className="text-sm font-semibold">{title}</p>
        <p className="text-xs text-muted-foreground">{description}</p>
      </div>
    </Link>
  );
}
