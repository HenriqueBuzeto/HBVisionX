"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { cn } from "@/utils/cn";

export type SettingsStatus = "pronto" | "pendente" | "bloqueado";
export type SettingsScope = "tenant" | "filial" | "caixa";

export type SettingsChecklistItem = {
  id: string;
  title: string;
  description?: string;
  scope: SettingsScope;
  status: SettingsStatus;
};

export type SettingsTab = {
  id: string;
  title: string;
  href: string;
  status?: SettingsStatus;
  items?: SettingsChecklistItem[];
};

function statusBadge(status: SettingsStatus) {
  if (status === "pronto") return <Badge>Pronto</Badge>;
  if (status === "pendente") return <Badge variant="secondary">Pendente</Badge>;
  return <Badge variant="destructive">Bloqueado</Badge>;
}

function scopeBadge(scope: SettingsScope) {
  if (scope === "tenant") return <Badge variant="outline">Tenant</Badge>;
  if (scope === "filial") return <Badge variant="outline">Filial</Badge>;
  return <Badge variant="outline">Caixa/PDV</Badge>;
}

function statusPillClass(status: SettingsStatus) {
  if (status === "pronto") return "bg-emerald-500/10 text-emerald-700 ring-1 ring-emerald-600/20";
  if (status === "pendente") return "bg-zinc-500/10 text-zinc-700 ring-1 ring-zinc-600/15";
  return "bg-rose-500/10 text-rose-700 ring-1 ring-rose-600/20";
}

export function SettingsModuleHub({
  title,
  description,
  baseHref,
  tabs,
  defaultTabId,
  renderActive
}: {
  title: string;
  description: string;
  baseHref: string;
  tabs: SettingsTab[];
  defaultTabId?: string;
  renderActive?: (tab: SettingsTab) => React.ReactNode;
}) {
  const pathname = usePathname() ?? "";

  const activeTab = tabs.find((t) => pathname === t.href) ?? tabs.find((t) => t.id === defaultTabId) ?? tabs[0];

  return (
    <div className="mx-auto w-full max-w-[1400px] space-y-4">
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h1 className="text-xl font-semibold text-zinc-900">{title}</h1>
          <p className="mt-1 text-sm text-zinc-600">{description}</p>
        </div>
        <Link href="/settings" className="shrink-0">
          <Button variant="outline" className="bg-white">
            Voltar
          </Button>
        </Link>
      </div>

      <div className="grid gap-4 lg:grid-cols-[340px_1fr]">
        <Card className="border-zinc-200/80 bg-white shadow-sm">
          <CardHeader className="pb-3">
            <CardTitle className="text-base">Seções</CardTitle>
            <CardDescription className="text-xs">Escolha a área do PDV para configurar.</CardDescription>
          </CardHeader>
          <CardContent className="pt-0">
            <nav className="space-y-1">
              {tabs.map((t) => {
                const isActive = pathname === t.href || (!pathname.startsWith(baseHref) && t.id === activeTab?.id);
                return (
                  <Link
                    key={t.id}
                    href={t.href}
                    className={cn(
                      "flex items-center justify-between gap-3 rounded-xl border px-3 py-2.5 text-sm transition-colors",
                      isActive
                        ? "border-orange-200 bg-orange-50 text-orange-900"
                        : "border-zinc-200/80 bg-white text-zinc-800 hover:bg-zinc-50"
                    )}
                  >
                    <span className="min-w-0 truncate font-medium">{t.title}</span>
                    {t.status ? (
                      <span
                        className={cn(
                          "shrink-0 rounded-full px-2 py-0.5 text-[11px] font-semibold",
                          statusPillClass(t.status)
                        )}
                      >
                        {t.status === "pronto" ? "Pronto" : t.status === "pendente" ? "Pendente" : "Bloqueado"}
                      </span>
                    ) : null}
                  </Link>
                );
              })}
            </nav>
          </CardContent>
        </Card>

        <div className="space-y-4">
          {activeTab ? (
            renderActive ? (
              renderActive(activeTab)
            ) : (
              <Card className="border-zinc-200/80 bg-white shadow-sm">
                <CardHeader>
                  <CardTitle className="flex items-center justify-between gap-3">
                    <span>{activeTab?.title ?? ""}</span>
                    <Badge variant="secondary">Somente leitura</Badge>
                  </CardTitle>
                  <CardDescription>
                    Estrutura pronta. Configuração e edição controlada serão liberadas em fases futuras.
                  </CardDescription>
                </CardHeader>
                <CardContent>
                  {activeTab?.items?.length ? (
                    <div className="divide-y divide-zinc-200/70 rounded-xl border border-zinc-200/80 bg-white">
                      {activeTab.items.map((i) => (
                        <div key={i.id} className="flex items-start justify-between gap-4 p-4">
                          <div className="min-w-0 flex-1">
                            <p className="text-sm font-semibold text-zinc-900">{i.title}</p>
                            {i.description ? <p className="mt-1 text-xs text-zinc-500">{i.description}</p> : null}
                            <div className="mt-2 flex flex-wrap gap-2">{scopeBadge(i.scope)}</div>
                          </div>
                          <div className="shrink-0 flex items-center gap-3">
                            <input
                              type="checkbox"
                              checked={i.status === "pronto"}
                              readOnly
                              disabled
                              className={cn(
                                "h-5 w-5 rounded-md border border-zinc-300 bg-white",
                                "accent-orange-600",
                                "disabled:opacity-100 disabled:cursor-default"
                              )}
                              aria-label={i.status === "pronto" ? "Concluído" : "Pendente"}
                            />
                            {statusBadge(i.status)}
                          </div>
                        </div>
                      ))}
                    </div>
                  ) : (
                    <div className="flex items-center justify-between gap-4 rounded-xl border border-zinc-200/80 bg-white p-4 shadow-sm">
                      <div>
                        <p className="text-sm font-semibold text-zinc-900">Em breve</p>
                        <p className="text-xs text-zinc-500">
                          Checklist e configurações desta seção serão adicionados em seguida.
                        </p>
                      </div>
                      <Badge variant="secondary">Em breve</Badge>
                    </div>
                  )}

                  <div className="mt-4 flex items-center justify-end gap-2">
                    <Button variant="outline" className="bg-white" disabled>
                      Aplicar
                    </Button>
                    <Button disabled>Salvar</Button>
                  </div>
                </CardContent>
              </Card>
            )
          ) : null}

          <div className="grid gap-4 lg:grid-cols-3">
            <Card className="lg:col-span-2 border-zinc-200/80 bg-white shadow-sm">
              <CardHeader>
                <CardTitle>Escopos</CardTitle>
                <CardDescription>Este módulo seguirá herança Tenant → Filial → Caixa/PDV (quando aplicável).</CardDescription>
              </CardHeader>
              <CardContent className="space-y-2">
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <div>
                    <p className="text-sm font-semibold text-zinc-900">Tenant (Empresa)</p>
                    <p className="text-xs text-zinc-500">Padrões globais para todas as filiais.</p>
                  </div>
                  <Badge variant="outline">Base</Badge>
                </div>
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <div>
                    <p className="text-sm font-semibold text-zinc-900">Filial</p>
                    <p className="text-xs text-zinc-500">Overrides por unidade operacional.</p>
                  </div>
                  <Badge variant="outline">Override</Badge>
                </div>
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <div>
                    <p className="text-sm font-semibold text-zinc-900">Caixa/PDV</p>
                    <p className="text-xs text-zinc-500">Regras por terminal (quando necessário).</p>
                  </div>
                  <Badge variant="outline">Override</Badge>
                </div>
              </CardContent>
            </Card>

            <Card className="border-zinc-200/80 bg-white shadow-sm">
              <CardHeader>
                <CardTitle>Status</CardTitle>
                <CardDescription>Como ler os indicadores nesta fase.</CardDescription>
              </CardHeader>
              <CardContent className="space-y-2">
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <p className="text-sm font-medium text-zinc-900">Pronto</p>
                  <Badge>Pronto</Badge>
                </div>
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <p className="text-sm font-medium text-zinc-900">Pendente</p>
                  <Badge variant="secondary">Pendente</Badge>
                </div>
                <div className="flex items-center justify-between rounded-xl border border-zinc-200/80 bg-white p-3">
                  <p className="text-sm font-medium text-zinc-900">Bloqueado</p>
                  <Badge variant="destructive">Bloqueado</Badge>
                </div>
              </CardContent>
            </Card>
          </div>

          <div>
            <Link href={baseHref}>
              <Button variant="outline" className="bg-white">
                Ir para o hub do módulo
              </Button>
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
