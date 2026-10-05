"use client";

import React, { useState, useEffect, useMemo } from "react";
import { AlertTriangle, Clock, ArrowRight, ShieldAlert, Search } from "lucide-react";
import Link from "next/link";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";

interface Alert {
  id: string;
  type: string;
  severity: "CRITICAL" | "HIGH" | "MEDIUM" | "LOW";
  title: string;
  description: string;
  referenceType: string;
  referenceId: string;
  createdAt: string;
}

export default function AlertasEstoquePage() {
  const [alerts, setAlerts] = useState<Alert[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [search, setSearch] = useState("");
  const [severityFilter, setSeverityFilter] = useState("all");

  useEffect(() => {
    async function loadAlerts() {
      try {
        const response = await fetch("/api/stock-alerts");
        if (response.ok) {
          const data = await response.json();
          const items = data.items || data;
          const mappedAlerts = items.map((item: any) => ({
            id: item.id || Math.random().toString(36),
            type: item.alertType || item.type,
            severity: item.severity,
            title: item.title || item.alertType,
            description: item.message || item.description,
            referenceType: item.referenceType,
            referenceId: item.referenceId,
            createdAt: item.createdAt || new Date().toISOString()
          }));
          setAlerts(mappedAlerts);
        } else {
          setAlerts([]);
        }
      } catch (err) {
        console.error("Failed to load alerts", err);
      } finally {
        setIsLoading(false);
      }
    }
    loadAlerts();
  }, []);

  const filteredAlerts = useMemo(() => {
    return alerts.filter(alert => {
      if (severityFilter !== "all" && alert.severity !== severityFilter) return false;
      if (search && !alert.title.toLowerCase().includes(search.toLowerCase()) && !alert.description.toLowerCase().includes(search.toLowerCase())) return false;
      return true;
    });
  }, [alerts, search, severityFilter]);

  const getSeverityColor = (severity: string) => {
    switch (severity) {
      case "CRITICAL": return "bg-red-500/10 text-red-500 border-red-500/20";
      case "HIGH": return "bg-orange-500/10 text-orange-500 border-orange-500/20";
      case "MEDIUM": return "bg-yellow-500/10 text-yellow-500 border-yellow-500/20";
      default: return "bg-blue-500/10 text-blue-500 border-blue-500/20";
    }
  };

  const getAlertIcon = (type: string) => {
    switch (type) {
      case "INVENTORY_REVIEW_PENDING":
      case "INVENTORY_RECOUNT_PENDING":
        return <ShieldAlert className="w-4 h-4" />;
      case "RESERVATION_EXPIRED_NOT_RELEASED":
      case "TRANSFER_IN_TRANSIT_TOO_LONG":
        return <Clock className="w-4 h-4" />;
      default:
        return <AlertTriangle className="w-4 h-4" />;
    }
  };

  const getDeepLink = (alert: Alert) => {
    if (alert.referenceType === "INVENTORY") return `/estoque/inventario/${alert.referenceId}`;
    if (alert.referenceType === "RESERVATION") return `/estoque/reservas/${alert.referenceId}`;
    if (alert.referenceType === "TRANSFER") return `/estoque/transferencias/${alert.referenceId}`;
    if (alert.referenceType === "PRODUCT") return `/cadastro/produtos/${alert.referenceId}`;
    return "#";
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Alertas de Estoque"
          subtitle="Monitoramento proativo de anomalias, vencimentos e pendências no inventário."
          actions={
            <Button variant="outline" className="h-10" onClick={() => window.location.reload()}>
              Atualizar
            </Button>
          }
        />
      }
      statusCard={
        <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm flex flex-col gap-3 sm:flex-row sm:items-center mb-6">
          <div className="relative flex-1 max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
            <Input
              type="text"
              placeholder="Buscar alertas..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="pl-9 h-10 bg-background/50"
            />
          </div>
          <div className="flex sm:w-auto">
            <Select value={severityFilter} onValueChange={setSeverityFilter}>
              <SelectTrigger className="h-10 w-full sm:w-[220px] bg-background/50">
                <SelectValue placeholder="Todas as Severidades" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todas as Severidades</SelectItem>
                <SelectItem value="CRITICAL">Crítico</SelectItem>
                <SelectItem value="HIGH">Alto</SelectItem>
                <SelectItem value="MEDIUM">Médio</SelectItem>
                <SelectItem value="LOW">Baixo</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>
      }
    >
      <div className="relative min-h-[400px]">
        <RegistryListTable
          rowKey={(row: any) => row.id}
          columns={[
            {
              key: "alerta",
              header: "Alerta",
              render: (row: any) => (
                <div className="flex items-center gap-3">
                  <div className={`p-2 rounded-full shrink-0 flex items-center justify-center ${getSeverityColor(row.severity)}`}>
                    {getAlertIcon(row.type)}
                  </div>
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground text-sm">{row.title}</span>
                    <span className="text-xs text-muted-foreground line-clamp-1">{row.description}</span>
                  </div>
                </div>
              )
            },
            {
              key: "severidade",
              header: "Severidade",
              render: (row: any) => (
                <Badge variant="outline" className={getSeverityColor(row.severity)}>
                  {row.severity}
                </Badge>
              )
            },
            {
              key: "data",
              header: "Data de Detecção",
              render: (row: any) => (
                <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                  <Clock className="w-3 h-3" />
                  {new Date(row.createdAt).toLocaleString()}
                </div>
              )
            },
            {
              key: "acao",
              header: "Ação",
              render: (row: any) => (
                <Button asChild variant="ghost" size="sm" className="h-8 gap-1.5">
                  <Link href={getDeepLink(row)}>
                    Ver {row.referenceType.toLowerCase()}
                    <ArrowRight className="w-3 h-3" />
                  </Link>
                </Button>
              )
            }
          ]}
          data={filteredAlerts}
          isLoading={isLoading}
          emptyMessage="Nenhuma anomalia crítica ou pendência foi encontrada no seu estoque neste momento."
          onRowClick={(row) => {
            // Optional: you could make clicking the row go to the deep link
            window.location.href = getDeepLink(row);
          }}
        />
      </div>
    </RegistryPageLayout>
  );
}
