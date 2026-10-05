"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { SettingsModuleHub } from "@/components/settings/settings-module";
import { companyTabs } from "@/components/settings/modules";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";

type CompanySettings = {
  tenantId: string;
  name: string;
  status: string;
  createdAt: string;
  updatedAt: string;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsCompanyPage() {
  return (
    <RouteGuard permission="admin.company.manage">
      <SettingsCompanyContent />
    </RouteGuard>
  );
}

function SettingsCompanyContent() {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<CompanySettings | null>(null);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      setError(null);
      try {
        const res = await fetch("/api/settings/company", { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar empresa");
        if (!cancelled) setData(payload as CompanySettings);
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
  }, []);

  return (
    <SettingsModuleHub
      title="Configurações · Empresa"
      description="Configurações globais do tenant. Nesta fase: read-only premium (sem endpoints novos e sem edição)."
      baseHref="/settings/company"
      defaultTabId="company-data"
      tabs={companyTabs()}
      renderActive={(tab) => {
        if (tab.id !== "company-data") return null;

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

            <Card>
              <CardHeader>
                <CardTitle className="flex items-center justify-between gap-3">
                  <span>Empresa</span>
                  {loading ? (
                    <Skeleton className="h-5 w-20 rounded-full" />
                  ) : data ? (
                    <Badge variant={data.status === "active" ? "default" : "secondary"}>
                      {data.status === "active" ? "Ativa" : data.status}
                    </Badge>
                  ) : null}
                </CardTitle>
                <CardDescription>Identificação e status operacional.</CardDescription>
              </CardHeader>
              <CardContent>
                {loading ? (
                  <div className="space-y-2">
                    <Skeleton className="h-4 w-72 rounded-lg" />
                    <Skeleton className="h-4 w-64 rounded-lg" />
                    <Skeleton className="h-4 w-56 rounded-lg" />
                  </div>
                ) : data ? (
                  <div className="grid gap-3 sm:grid-cols-2">
                    <Info label="TenantId" value={data.tenantId} mono />
                    <Info label="Nome" value={data.name} />
                    <Info label="Criado em" value={data.createdAt} mono />
                    <Info label="Atualizado em" value={data.updatedAt} mono />
                  </div>
                ) : (
                  <p className="text-sm text-muted-foreground">Sem dados.</p>
                )}
              </CardContent>
            </Card>
          </div>
        );
      }}
    />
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
