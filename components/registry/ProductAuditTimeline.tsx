"use client";

import React, { useState, useEffect, useCallback } from "react";
import { AuditDiffViewer, PRODUCT_AUDIT_ACTION_MAP } from "./AuditDiffViewer";
import { Button } from "@/components/ui/button";
import {
  History,
  User,
  Calendar,
  Layers,
  RefreshCw,
  AlertCircle,
  FileClock,
  ChevronDown
} from "lucide-react";

export interface AuditEventDto {
  id: string;
  tenantId?: string;
  occurredAt: string;
  actorUserId?: string | null;
  actorName?: string | null;
  branchId?: string | null;
  action: string;
  entityType?: string | null;
  entityId?: string | null;
  ipAddress?: string | null;
  source?: string | null;
  before?: string | null;
  after?: string | null;
  metadata?: string | null;
}

export interface ProductAuditTimelineProps {
  productId: string;
  canViewAudit?: boolean;
  canViewCost?: boolean;
  refreshTrigger?: number;
}

export function ProductAuditTimeline({
  productId,
  canViewAudit = true,
  canViewCost = true,
  refreshTrigger = 0
}: ProductAuditTimelineProps) {
  const [events, setEvents] = useState<AuditEventDto[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(15);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(false);
  const [isLoadingMore, setIsLoadingMore] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fetchEvents = useCallback(
    async (targetPage: number, append = false) => {
      if (!productId) return;
      if (append) {
        setIsLoadingMore(true);
      } else {
        setIsLoading(true);
      }
      setError(null);

      try {
        const res = await fetch(
          `/api/cadastros/produtos/${encodeURIComponent(productId)}/audit?page=${targetPage}&pageSize=${pageSize}`
        );

        if (!res.ok) {
          if (res.status === 403) {
            setError("Você não possui permissão para visualizar o histórico de auditoria (admin.audit.view).");
            return;
          }
          const errData = await res.json().catch(() => ({}));
          throw new Error(errData?.message || `Erro ${res.status} ao carregar histórico.`);
        }

        const data = await res.json();
        const items: AuditEventDto[] = data.items || [];
        const totalCount = Number(data.total ?? items.length);

        setEvents((prev) => (append ? [...prev, ...items] : items));
        setTotal(totalCount);
        setPage(targetPage);
      } catch (err: any) {
        setError(err?.message || "Não foi possível carregar a trilha de auditoria.");
      } finally {
        setIsLoading(false);
        setIsLoadingMore(false);
      }
    },
    [productId, pageSize]
  );

  useEffect(() => {
    if (canViewAudit) {
      fetchEvents(1, false);
    }
  }, [fetchEvents, canViewAudit, refreshTrigger]);

  if (!canViewAudit) {
    return (
      <div className="rounded-xl border border-border/80 bg-card p-6 text-center shadow-sm">
        <AlertCircle className="mx-auto h-8 w-8 text-muted-foreground/60 mb-2" />
        <h3 className="text-sm font-semibold text-foreground">Acesso Restrito</h3>
        <p className="text-xs text-muted-foreground mt-1">
          Seu perfil de acesso não possui a permissão <code className="font-mono text-[11px] bg-muted px-1.5 py-0.5 rounded">admin.audit.view</code> necessária para consultar este histórico.
        </p>
      </div>
    );
  }

  const hasMore = events.length < total;

  return (
    <div className="space-y-4">
      {/* Header with summary count and manual refresh */}
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2">
          <FileClock className="h-4 w-4 text-muted-foreground" />
          <span className="text-xs font-medium text-foreground">
            {total} {total === 1 ? "evento registrado" : "eventos registrados"}
          </span>
        </div>
        <Button
          size="sm"
          variant="outline"
          className="h-8 gap-1.5 text-xs rounded-lg"
          onClick={() => fetchEvents(1, false)}
          disabled={isLoading}
          type="button"
        >
          <RefreshCw className={`h-3 w-3 ${isLoading ? "animate-spin" : ""}`} />
          Atualizar
        </Button>
      </div>

      {/* Error state */}
      {error ? (
        <div className="rounded-xl border border-destructive/30 bg-destructive/5 p-4 text-center">
          <p className="text-xs text-destructive font-medium">{error}</p>
          <Button
            size="sm"
            variant="outline"
            className="mt-2 text-xs"
            onClick={() => fetchEvents(1, false)}
          >
            Tentar novamente
          </Button>
        </div>
      ) : null}

      {/* Loading Skeleton */}
      {isLoading && events.length === 0 ? (
        <div className="space-y-3">
          {[1, 2, 3].map((i) => (
            <div
              key={i}
              className="h-20 rounded-xl border border-border/60 bg-muted/20 animate-pulse"
            />
          ))}
        </div>
      ) : null}

      {/* Empty State */}
      {!isLoading && !error && events.length === 0 ? (
        <div className="rounded-xl border border-border/80 bg-card p-8 text-center shadow-sm">
          <History className="mx-auto h-8 w-8 text-muted-foreground/40 mb-2" />
          <h4 className="text-sm font-medium text-foreground">
            Nenhuma alteração registrada para este produto.
          </h4>
          <p className="text-xs text-muted-foreground mt-1">
            As alterações realizadas nas seções deste produto aparecerão automaticamente aqui.
          </p>
        </div>
      ) : null}

      {/* Timeline Stream */}
      {events.length > 0 ? (
        <div className="relative pl-4 space-y-4 before:absolute before:left-[11px] before:top-2 before:bottom-2 before:w-[2px] before:bg-border/60">
          {events.map((evt) => {
            const mapped = PRODUCT_AUDIT_ACTION_MAP[evt.action] || {
              label: evt.action,
              section: "Sistema"
            };

            const formattedDate = evt.occurredAt
              ? new Date(evt.occurredAt).toLocaleString("pt-BR", {
                  day: "2-digit",
                  month: "2-digit",
                  year: "numeric",
                  hour: "2-digit",
                  minute: "2-digit",
                  second: "2-digit"
                })
              : "—";

            return (
              <div key={evt.id} className="relative pl-6">
                {/* Timeline node dot */}
                <div className="absolute -left-[11px] top-3.5 h-3 w-3 rounded-full border-2 border-background bg-primary shadow-sm" />

                <div className="rounded-xl border border-border/80 bg-card p-4 shadow-sm hover:border-border transition-colors">
                  {/* Top Bar: Action Title, Section Badge, Timestamp & Actor */}
                  <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 pb-2 border-b border-border/40">
                    <div className="flex flex-wrap items-center gap-2">
                      <h4 className="text-xs font-bold text-foreground">
                        {mapped.label}
                      </h4>
                      <span className="inline-flex items-center gap-1 rounded-md bg-muted/40 px-2 py-0.5 text-[10px] font-medium text-muted-foreground">
                        <Layers className="h-2.5 w-2.5" />
                        {mapped.section}
                      </span>
                    </div>

                    <div className="flex flex-wrap items-center gap-3 text-[11px] text-muted-foreground">
                      <span className="inline-flex items-center gap-1">
                        <User className="h-3 w-3" />
                        {evt.actorName || evt.actorUserId || "Sistema"}
                      </span>
                      <span className="inline-flex items-center gap-1">
                        <Calendar className="h-3 w-3" />
                        {formattedDate}
                      </span>
                    </div>
                  </div>

                  {/* Semantic Diff Viewer (Before -> After) */}
                  <div className="pt-2">
                    <AuditDiffViewer
                      before={evt.before}
                      after={evt.after}
                      metadata={evt.metadata}
                      canViewCost={canViewCost}
                    />
                  </div>

                  {/* IP & Technical Action Code Footer */}
                  <div className="mt-2.5 flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-border/30 text-[10px] text-muted-foreground/70 font-mono">
                    <span>Ação: {evt.action}</span>
                    {evt.ipAddress ? <span>IP: {evt.ipAddress}</span> : null}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      ) : null}

      {/* Pagination: Load More */}
      {hasMore ? (
        <div className="text-center pt-2">
          <Button
            variant="outline"
            size="sm"
            className="h-8 gap-1.5 text-xs rounded-lg px-4"
            onClick={() => fetchEvents(page + 1, true)}
            disabled={isLoadingMore}
            type="button"
          >
            {isLoadingMore ? (
              <RefreshCw className="h-3 w-3 animate-spin" />
            ) : (
              <ChevronDown className="h-3 w-3" />
            )}
            Carregar mais eventos ({events.length} de {total})
          </Button>
        </div>
      ) : null}
    </div>
  );
}
