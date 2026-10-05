"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { toast } from "sonner";
import {
  Activity,
  Database,
  Cpu,
  Server,
  RefreshCcw,
  Clock,
  CheckCircle2,
  AlertTriangle,
  XCircle,
  ShieldAlert
} from "lucide-react";

type SystemHealthPayload = {
  status: "Healthy" | "Degraded" | "Unhealthy";
  timestamp: string;
  api: {
    status: string;
    uptimeSeconds: number;
    environment: string;
  };
  database: {
    status: string;
    latencyMs: number;
    provider: string;
  };
  system: {
    memoryUsageMb: number;
    threadCount: number;
    processId: number;
  };
  integrations: {
    fiscalProvider: {
      status: string;
    };
  };
};

export default function SystemHealthPage() {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [unauthorized, setUnauthorized] = useState(false);
  const [data, setData] = useState<SystemHealthPayload | null>(null);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);
  const [autoRefresh, setAutoRefresh] = useState(true);

  async function loadHealth() {
    setLoading(true);
    setError(null);
    setUnauthorized(false);
    try {
      const res = await fetch("/api/admin/system-health");
      if (res.status === 403 || res.status === 401) {
        setUnauthorized(true);
        setLoading(false);
        return;
      }

      if (!res.ok) {
        throw new Error(`Erro HTTP: ${res.status}`);
      }

      const payload = await res.json();
      setData(payload);
      setLastUpdated(new Date());
    } catch (err: any) {
      console.error(err);
      setError(err?.message ?? "Falha ao obter os dados de saúde do sistema.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadHealth();
  }, []);

  useEffect(() => {
    if (!autoRefresh) return;

    const interval = setInterval(() => {
      loadHealth();
    }, 10000);

    return () => clearInterval(interval);
  }, [autoRefresh]);

  function handleManualRefresh() {
    loadHealth().then(() => {
      if (!unauthorized && !error) {
        toast.success("Métricas de saúde atualizadas");
      }
    });
  }

  function formatUptime(seconds: number): string {
    const days = Math.floor(seconds / (3600 * 24));
    const hours = Math.floor((seconds % (3600 * 24)) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const secs = seconds % 60;

    const parts = [];
    if (days > 0) parts.push(`${days}d`);
    if (hours > 0) parts.push(`${hours}h`);
    if (minutes > 0) parts.push(`${minutes}m`);
    parts.push(`${secs}s`);

    return parts.join(" ");
  }

  if (unauthorized) {
    return (
      <div className="space-y-6">
        <Breadcrumbs
          items={[
            { label: "Administração", href: "/administracao" },
            { label: "Saúde do Sistema", href: "/admin/system-health" }
          ]}
        />
        <div className="flex flex-col items-center justify-center min-h-[400px] card-premium p-8 text-center max-w-lg mx-auto mt-12">
          <ShieldAlert className="h-16 w-16 text-destructive mb-4 animate-bounce" />
          <h2 className="text-xl font-semibold mb-2">Acesso Negado</h2>
          <p className="text-muted-foreground mb-6">
            Você não possui a permissão requerida (<code>admin.observability.read</code>) para visualizar o monitoramento de saúde do sistema.
          </p>
          <Button onClick={loadHealth} variant="outline">
            Tentar Novamente
          </Button>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="space-y-6">
        <Breadcrumbs
          items={[
            { label: "Administração", href: "/administracao" },
            { label: "Saúde do Sistema", href: "/admin/system-health" }
          ]}
        />
        <div className="flex flex-col items-center justify-center min-h-[400px] card-premium p-8 text-center max-w-lg mx-auto mt-12">
          <XCircle className="h-16 w-16 text-destructive mb-4" />
          <h2 className="text-xl font-semibold mb-2">Erro de Carregamento</h2>
          <p className="text-muted-foreground mb-6">{error}</p>
          <Button onClick={loadHealth} variant="outline">
            Tentar Novamente
          </Button>
        </div>
      </div>
    );
  }

  // Determine global state badge
  let statusBadge = <Badge className="bg-success text-success-foreground">Saudável</Badge>;
  if (data?.status === "Degraded") {
    statusBadge = <Badge className="bg-warning text-warning-foreground">Degradado</Badge>;
  } else if (data?.status === "Unhealthy") {
    statusBadge = <Badge className="bg-destructive text-destructive-foreground">Crítico</Badge>;
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
        <div>
          <Breadcrumbs
            items={[
              { label: "Administração", href: "/administracao" },
              { label: "Saúde do Sistema", href: "/admin/system-health" }
            ]}
          />
          <PageTitle title="Saúde do Sistema" description="Monitoramento em tempo real do ambiente, banco de dados e APIs" />
        </div>
        <div className="flex items-center gap-3">
          <label className="flex items-center gap-2 text-sm text-muted-foreground cursor-pointer select-none">
            <input
              type="checkbox"
              checked={autoRefresh}
              onChange={(e) => setAutoRefresh(e.target.checked)}
              className="h-4 w-4 rounded border-gray-300 text-primary focus:ring-primary"
            />
            Auto-refresh (10s)
          </label>
          <Button onClick={handleManualRefresh} disabled={loading} size="sm" variant="outline" className="gap-2">
            <RefreshCcw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            Atualizar agora
          </Button>
        </div>
      </div>

      {loading && !data ? (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="h-32 card-premium animate-pulse" />
          ))}
        </div>
      ) : (
        <>
          {/* Status Geral Banner */}
          <div className="card-premium p-6 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
            <div className="flex items-center gap-4">
              <div className="p-3 bg-primary/10 rounded-full text-primary">
                <Activity className="h-6 w-6" />
              </div>
              <div>
                <h3 className="text-lg font-medium">Status Operacional do Sistema</h3>
                <p className="text-sm text-muted-foreground">
                  Ambiente: <span className="font-semibold text-foreground">{data?.api.environment}</span>
                </p>
              </div>
            </div>
            <div className="flex items-center gap-4 sm:text-right">
              <div>
                <p className="text-xs text-muted-foreground">Última checagem</p>
                <p className="text-sm font-medium">{lastUpdated?.toLocaleTimeString("pt-BR")}</p>
              </div>
              {statusBadge}
            </div>
          </div>

          {/* Cards Principais */}
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
            {/* API Backend Card */}
            <div className="card-premium p-6 space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">Servidor API</span>
                <Server className="h-5 w-5 text-primary" />
              </div>
              <div className="space-y-1">
                <p className="text-2xl font-bold text-success-foreground">Online</p>
                <p className="text-sm text-muted-foreground flex items-center gap-1">
                  <Clock className="h-3.5 w-3.5" />
                  Uptime: {data ? formatUptime(data.api.uptimeSeconds) : "N/A"}
                </p>
              </div>
            </div>

            {/* Banco de Dados Card */}
            <div className="card-premium p-6 space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">Banco de Dados</span>
                <Database className={`h-5 w-5 ${data?.database.status === "Healthy" ? "text-emerald-500" : "text-destructive"}`} />
              </div>
              <div className="space-y-1">
                <p className="text-2xl font-bold">
                  {data?.database.status === "Healthy" ? "Saudável" : "Erro"}
                </p>
                <p className="text-sm text-muted-foreground">
                  Latência: <span className="font-semibold text-foreground">{data?.database.latencyMs}ms</span> ({data?.database.provider})
                </p>
              </div>
            </div>

            {/* Recursos do Sistema Card */}
            <div className="card-premium p-6 space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">Recursos</span>
                <Cpu className="h-5 w-5 text-primary" />
              </div>
              <div className="space-y-1">
                <p className="text-2xl font-bold">{data?.system.memoryUsageMb} MB</p>
                <p className="text-sm text-muted-foreground">
                  Threads: <span className="font-semibold text-foreground">{data?.system.threadCount}</span> | PID: {data?.system.processId}
                </p>
              </div>
            </div>

            {/* Integrações Card */}
            <div className="card-premium p-6 space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">Faturamento Fiscal</span>
                <CheckCircle2 className="h-5 w-5 text-muted-foreground" />
              </div>
              <div className="space-y-1">
                <p className="text-2xl font-bold text-muted-foreground">Desativado</p>
                <p className="text-sm text-muted-foreground">
                  Status: <span className="font-semibold text-foreground">{data?.integrations.fiscalProvider.status}</span>
                </p>
              </div>
            </div>
          </div>

          {/* Seção de Diagnósticos Detalhados */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <div className="card-premium p-6 space-y-4">
              <h4 className="text-base font-semibold">Integridade das Dependências</h4>
              <div className="space-y-3">
                <div className="flex items-center justify-between p-3 bg-muted/20 rounded-lg">
                  <div className="flex items-center gap-3">
                    <Database className="h-4 w-4 text-primary" />
                    <div>
                      <p className="text-sm font-medium">PostgreSQL (Relacional)</p>
                      <p className="text-xs text-muted-foreground">Conexão primária e pool de conexões</p>
                    </div>
                  </div>
                  {data?.database.status === "Healthy" ? (
                    <Badge className="bg-emerald-500/10 text-emerald-500 border-none">Conectado</Badge>
                  ) : (
                    <Badge className="bg-destructive/10 text-destructive border-none">Falha</Badge>
                  )}
                </div>

                <div className="flex items-center justify-between p-3 bg-muted/20 rounded-lg">
                  <div className="flex items-center gap-3">
                    <Server className="h-4 w-4 text-primary" />
                    <div>
                      <p className="text-sm font-medium">Faturamento Fiscal (SEFAZ)</p>
                      <p className="text-xs text-muted-foreground">FocusNFe Gateway API</p>
                    </div>
                  </div>
                  <Badge className="bg-muted text-muted-foreground border-none">Não Configurado</Badge>
                </div>
              </div>
            </div>

            <div className="card-premium p-6 space-y-4">
              <h4 className="text-base font-semibold">Configuração e Metadados</h4>
              <div className="space-y-3 text-sm">
                <div className="flex justify-between py-2 border-b">
                  <span className="text-muted-foreground">Servidor ASP.NET</span>
                  <span className="font-medium">.NET 10.0 (Kestrel)</span>
                </div>
                <div className="flex justify-between py-2 border-b">
                  <span className="text-muted-foreground">Ambiente Ativo</span>
                  <span className="font-medium">{data?.api.environment}</span>
                </div>
                <div className="flex justify-between py-2 border-b">
                  <span className="text-muted-foreground">Filtro de Escopo</span>
                  <span className="font-medium">Tenant Global / Admin</span>
                </div>
                <div className="flex justify-between py-2">
                  <span className="text-muted-foreground">Fuso Horário do Servidor</span>
                  <span className="font-medium">UTC / Z</span>
                </div>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
