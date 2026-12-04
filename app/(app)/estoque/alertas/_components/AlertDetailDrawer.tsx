"use client";

import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { StockAlertItem } from "@/hooks/useStockAlerts";
import { 
  AlertTriangle, 
  Clock, 
  ShieldAlert, 
  ArrowRight, 
  Building2, 
  Calendar, 
  CheckCircle2, 
  Eye, 
  FileText,
  UserCheck
} from "lucide-react";
import Link from "next/link";

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  alert: StockAlertItem | null;
  onAction: (alertId: string, action: string) => Promise<void>;
  isActionLoading?: boolean;
}

export function AlertDetailDrawer({
  open,
  onOpenChange,
  alert,
  onAction,
  isActionLoading,
}: Props) {
  if (!alert) return null;

  const getSeverityBadgeClass = (severity: string) => {
    switch (severity) {
      case "CRITICAL":
        return "bg-red-500/10 text-red-500 border-red-500/20";
      case "HIGH":
        return "bg-orange-500/10 text-orange-500 border-orange-500/20";
      case "MEDIUM":
        return "bg-amber-500/10 text-amber-500 border-amber-500/20";
      default:
        return "bg-blue-500/10 text-blue-500 border-blue-500/20";
    }
  };

  const getDeepLink = (item: StockAlertItem) => {
    if (item.referenceType === "STOCK_TRANSFER") return `/estoque/transferencias`;
    if (item.referenceType === "OPTICAL_CONDITIONAL") return `/estoque/condicional`;
    if (item.referenceType === "CONSIGNMENT_AGREEMENT") return `/estoque/consignacao`;
    if (item.referenceType === "STOCK_INVENTORY") return `/estoque/inventario`;
    if (item.referenceType === "PRODUCT" && item.referenceId) return `/cadastros/produtos/${item.referenceId}`;
    return null;
  };

  const deepLink = getDeepLink(alert);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent className="w-full sm:max-w-xl overflow-y-auto p-6 space-y-6">
        <SheetHeader className="border-b pb-4">
          <div className="flex items-center justify-between">
            <Badge variant="outline" className={`font-mono text-xs uppercase ${getSeverityBadgeClass(alert.severity)}`}>
              Severidade {alert.severity}
            </Badge>
            <Badge variant="outline" className="text-xs bg-muted/50">
              {alert.category}
            </Badge>
          </div>
          <SheetTitle className="text-xl font-bold mt-2 text-foreground">
            {alert.title}
          </SheetTitle>
          <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground mt-1">
            <span>Filial: <strong>{alert.branchName}</strong></span>
            <span>Detectado em: <strong>{new Date(alert.detectedAt).toLocaleString("pt-BR")}</strong></span>
          </div>
        </SheetHeader>

        {/* DESCRIÇÃO DO ALERTA */}
        <div className="rounded-xl border bg-card p-4 space-y-2">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <AlertTriangle className="h-4 w-4 text-primary" />
            Diagnóstico do Evento
          </h4>
          <p className="text-sm text-foreground leading-relaxed">{alert.description}</p>
          {alert.productName && (
            <div className="pt-2 border-t mt-2 flex items-center justify-between text-xs text-muted-foreground">
              <span>Produto: <strong>{alert.productName}</strong></span>
              <span className="font-mono bg-muted/50 px-1.5 py-0.5 rounded">{alert.productSku || "S/ SKU"}</span>
            </div>
          )}
        </div>

        {/* AÇÃO RECOMENDADA */}
        <div className="rounded-xl border border-primary/20 bg-primary/5 p-4 space-y-2">
          <h4 className="text-sm font-semibold text-primary flex items-center gap-2">
            <ShieldAlert className="h-4 w-4" />
            Conduta Operacional Recomendada
          </h4>
          <p className="text-xs text-foreground/90 leading-relaxed font-medium">
            {alert.recommendedAction}
          </p>
        </div>

        {/* DOCUMENTO RELACIONADO */}
        {alert.referenceNumber && (
          <div className="rounded-xl border bg-card p-4 flex items-center justify-between">
            <div className="flex items-center gap-3">
              <FileText className="h-5 w-5 text-muted-foreground" />
              <div>
                <span className="text-xs text-muted-foreground uppercase font-medium">Documento de Origem</span>
                <p className="font-mono text-sm font-bold text-foreground">{alert.referenceNumber}</p>
              </div>
            </div>
            {deepLink && (
              <Button asChild variant="outline" size="sm" className="h-8">
                <Link href={deepLink}>
                  <Eye className="h-3.5 w-3.5 mr-1" />
                  Abrir Módulo
                </Link>
              </Button>
            )}
          </div>
        )}

        {/* TIMELINE E ESTADO OPERACIONAL */}
        <div className="rounded-xl border bg-card p-4 space-y-3">
          <h4 className="text-sm font-semibold flex items-center gap-2">
            <Clock className="h-4 w-4 text-primary" />
            Status e Rastreabilidade
          </h4>
          <div className="space-y-2 text-xs">
            <div className="flex justify-between py-1 border-b">
              <span className="text-muted-foreground">Status Atual:</span>
              <span className="font-bold text-foreground">{alert.status}</span>
            </div>
            <div className="flex justify-between py-1 border-b">
              <span className="text-muted-foreground">Detecção Automática:</span>
              <span>{new Date(alert.detectedAt).toLocaleString("pt-BR")}</span>
            </div>
            {alert.acknowledgedAt && (
              <div className="flex justify-between py-1 border-b">
                <span className="text-muted-foreground">Reconhecido em:</span>
                <span>{new Date(alert.acknowledgedAt).toLocaleString("pt-BR")}</span>
              </div>
            )}
            {alert.resolvedAt && (
              <div className="flex justify-between py-1">
                <span className="text-muted-foreground">Resolvido em:</span>
                <span className="text-emerald-500 font-bold">{new Date(alert.resolvedAt).toLocaleString("pt-BR")}</span>
              </div>
            )}
          </div>
        </div>

        {/* BOTÕES DE AÇÃO OPERACIONAL */}
        <div className="pt-2 flex items-center justify-end gap-3 border-t">
          {alert.status === "OPEN" && (
            <Button
              variant="outline"
              size="sm"
              disabled={isActionLoading}
              onClick={() => onAction(alert.id, "ACKNOWLEDGE")}
            >
              <UserCheck className="h-4 w-4 mr-1.5" />
              Reconhecer Alerta
            </Button>
          )}

          {alert.status !== "RESOLVED" && (
            <Button
              variant="default"
              size="sm"
              disabled={isActionLoading}
              onClick={() => onAction(alert.id, "RESOLVE")}
            >
              <CheckCircle2 className="h-4 w-4 mr-1.5" />
              Marcar como Resolvido
            </Button>
          )}

          {alert.status === "RESOLVED" && (
            <Button
              variant="outline"
              size="sm"
              disabled={isActionLoading}
              onClick={() => onAction(alert.id, "REOPEN")}
            >
              Reabrir Ocorrência
            </Button>
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}
