"use client";

import React, { useEffect, useState } from "react";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle
} from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  Boxes,
  ArrowRightLeft,
  History,
  ShieldAlert,
  Building2,
  ExternalLink,
  Clock,
  Layers,
  Sparkles
} from "lucide-react";
import { useRouter } from "next/navigation";
import { cn } from "@/lib/utils";

export type ProductDetailDrawerItem = {
  productId: string;
  productName: string;
  sku?: string | null;
  brandName?: string | null;
  categoryName?: string | null;
  physicalQty: number;
  availableQty: number;
  reservedQty: number;
  blockedQty?: number;
  inTransitQty?: number;
  minimumStock?: number;
  averageCost?: number | null;
  totalValue?: number | null;
  status: string;
};

interface ProductStockDrawerProps {
  product: ProductDetailDrawerItem | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  canViewCost?: boolean;
}

function formatQty(value?: number | null) {
  if (value == null) return "0";
  return value.toLocaleString("pt-BR", { maximumFractionDigits: 2 });
}

function formatBRL(value?: number | null) {
  if (value == null || !Number.isFinite(value)) return "—";
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function ProductStockDrawer({
  product,
  open,
  onOpenChange,
  canViewCost = true
}: ProductStockDrawerProps) {
  const router = useRouter();
  const [movements, setMovements] = useState<any[]>([]);
  const [loadingMovements, setLoadingMovements] = useState(false);

  useEffect(() => {
    if (!product || !open) return;

    let isMounted = true;
    setLoadingMovements(true);

    fetch(`/api/stock/movements?productId=${product.productId}&page=1&pageSize=10`)
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (isMounted) {
          setMovements(data?.items ?? []);
        }
      })
      .catch(() => {})
      .finally(() => {
        if (isMounted) setLoadingMovements(false);
      });

    return () => {
      isMounted = false;
    };
  }, [product, open]);

  if (!product) return null;

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        side="right"
        className="w-full sm:max-w-xl md:max-w-2xl overflow-y-auto p-0 flex flex-col bg-card border-border/80"
      >
        {/* Header Premium com degradê discreto */}
        <div className="relative border-b border-border/60 p-6 bg-muted/20">
          <div className="flex items-start justify-between gap-4">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <Badge variant="outline" className="border-primary/30 text-primary font-mono text-[11px]">
                  SKU {product.sku || "—"}
                </Badge>
                <Badge
                  variant="secondary"
                  className={cn(
                    "text-[11px]",
                    product.status === "active"
                      ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                      : "bg-rose-500/10 text-rose-600 dark:text-rose-400"
                  )}
                >
                  {product.status === "active" ? "Ativo no Catálogo" : "Inativo / Bloqueado"}
                </Badge>
              </div>
              <SheetTitle className="text-xl font-bold tracking-tight text-foreground">
                {product.productName}
              </SheetTitle>
              <SheetDescription className="text-xs text-muted-foreground">
                {product.brandName ? `Marca: ${product.brandName}` : ""}
                {product.categoryName ? ` • Categoria: ${product.categoryName}` : ""}
              </SheetDescription>
            </div>
          </div>

          {/* Quick Metrics Bar */}
          <div className="mt-6 grid grid-cols-3 gap-3">
            <div className="rounded-xl border border-border/60 bg-background/60 p-3">
              <p className="text-[11px] font-medium text-muted-foreground uppercase tracking-wider">
                Físico
              </p>
              <p className="text-xl font-semibold tabular-nums mt-1 text-foreground">
                {formatQty(product.physicalQty)}
              </p>
            </div>
            <div className="rounded-xl border border-emerald-500/30 bg-emerald-500/5 p-3">
              <p className="text-[11px] font-medium text-emerald-600 dark:text-emerald-400 uppercase tracking-wider">
                Disponível
              </p>
              <p className="text-xl font-semibold tabular-nums mt-1 text-emerald-600 dark:text-emerald-400">
                {formatQty(product.availableQty)}
              </p>
            </div>
            <div className="rounded-xl border border-amber-500/30 bg-amber-500/5 p-3">
              <p className="text-[11px] font-medium text-amber-600 dark:text-amber-400 uppercase tracking-wider">
                Reservado
              </p>
              <p className="text-xl font-semibold tabular-nums mt-1 text-amber-600 dark:text-amber-400">
                {formatQty(product.reservedQty)}
              </p>
            </div>
          </div>
        </div>

        {/* Action Shortcuts */}
        <div className="border-b border-border/50 bg-background px-6 py-3 flex items-center justify-between gap-2 overflow-x-auto">
          <Button
            size="sm"
            variant="outline"
            className="h-8 text-xs gap-1.5"
            onClick={() => router.push(`/estoque/movimentacoes?search=${encodeURIComponent(product.sku || product.productName)}`)}
          >
            <History className="h-3.5 w-3.5" />
            Ver Kardex
          </Button>

          <Button
            size="sm"
            variant="outline"
            className="h-8 text-xs gap-1.5"
            onClick={() => router.push(`/estoque/reservas?productId=${product.productId}`)}
          >
            <Clock className="h-3.5 w-3.5" />
            Consultar Reservas
          </Button>

          <Button
            size="sm"
            variant="default"
            className="h-8 text-xs gap-1.5 ml-auto"
            onClick={() => router.push(`/estoque/transferencias?productId=${product.productId}`)}
          >
            <ArrowRightLeft className="h-3.5 w-3.5" />
            Transferir
          </Button>
        </div>

        {/* Content Tabs */}
        <div className="flex-1 p-6">
          <Tabs defaultValue="posicao" className="w-full">
            <TabsList className="grid w-full grid-cols-2 mb-6">
              <TabsTrigger value="posicao" className="text-xs">
                Posição Multidimensional
              </TabsTrigger>
              <TabsTrigger value="historico" className="text-xs">
                Últimas Movimentações
              </TabsTrigger>
            </TabsList>

            <TabsContent value="posicao" className="space-y-4">
              <div className="rounded-xl border border-border/60 bg-background/50 divide-y divide-border/40 text-sm">
                <div className="flex items-center justify-between p-3.5">
                  <div className="flex items-center gap-2">
                    <Boxes className="h-4 w-4 text-primary" />
                    <span className="font-medium text-foreground">Estoque Bloqueado / Quarentena</span>
                  </div>
                  <span className="font-semibold tabular-nums">
                    {formatQty(product.blockedQty ?? 0)}
                  </span>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <div className="flex items-center gap-2">
                    <ArrowRightLeft className="h-4 w-4 text-blue-500" />
                    <span className="font-medium text-foreground">Em Trânsito (Transferências)</span>
                  </div>
                  <span className="font-semibold tabular-nums text-blue-600 dark:text-blue-400">
                    {formatQty(product.inTransitQty ?? 0)}
                  </span>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <div className="flex items-center gap-2">
                    <ShieldAlert className="h-4 w-4 text-amber-500" />
                    <span className="font-medium text-foreground">Estoque Mínimo Configurado</span>
                  </div>
                  <span className="font-semibold tabular-nums">
                    {product.minimumStock ? formatQty(product.minimumStock) : "Não parametrizado"}
                  </span>
                </div>

                {canViewCost && (
                  <>
                    <div className="flex items-center justify-between p-3.5">
                      <span className="text-muted-foreground">Custo Médio Unitário</span>
                      <span className="font-semibold tabular-nums">{formatBRL(product.averageCost)}</span>
                    </div>
                    <div className="flex items-center justify-between p-3.5 bg-muted/20">
                      <span className="font-semibold text-foreground">Valor Patrimonial Disponível</span>
                      <span className="font-bold tabular-nums text-primary">{formatBRL(product.totalValue)}</span>
                    </div>
                  </>
                )}
              </div>

              <div className="rounded-xl border border-dashed border-border/70 p-4 bg-muted/10">
                <p className="text-xs font-semibold text-foreground flex items-center gap-1.5">
                  <Sparkles className="h-3.5 w-3.5 text-primary" />
                  Regras de Integridade Operacional
                </p>
                <p className="mt-1 text-xs text-muted-foreground leading-relaxed">
                  A quantidade disponível reflete a fórmula canônica: 
                  <code className="mx-1 px-1 py-0.5 rounded bg-muted font-mono text-[11px]">
                    Físico - Reservado - Bloqueado
                  </code>.
                  Mercadorias em trânsito e em condicional não impactam a disponibilidade até a efetivação física no estabelecimento.
                </p>
              </div>
            </TabsContent>

            <TabsContent value="historico" className="space-y-3">
              {loadingMovements ? (
                <div className="p-8 text-center text-xs text-muted-foreground animate-pulse">
                  Carregando trilha do Ledger...
                </div>
              ) : movements.length === 0 ? (
                <div className="p-8 text-center text-xs text-muted-foreground border border-dashed rounded-xl">
                  Nenhuma movimentação registrada recentemente para este SKU.
                </div>
              ) : (
                <div className="space-y-2">
                  {movements.map((m) => (
                    <div
                      key={m.id}
                      className="rounded-lg border border-border/60 bg-background/50 p-3 text-xs flex items-center justify-between gap-3"
                    >
                      <div className="min-w-0">
                        <div className="flex items-center gap-2">
                          <span className="font-semibold text-foreground">
                            {m.movementType?.replace(/_/g, " ")}
                          </span>
                          <span className="text-[11px] text-muted-foreground">
                            {new Date(m.createdAt).toLocaleDateString("pt-BR", {
                              day: "2-digit",
                              month: "2-digit",
                              hour: "2-digit",
                              minute: "2-digit"
                            })}
                          </span>
                        </div>
                        <p className="text-[11px] text-muted-foreground truncate mt-0.5">
                          {m.origin ? `Origem: ${m.origin}` : m.reason || "Operação padrão"}
                        </p>
                      </div>

                      <div className="text-right whitespace-nowrap">
                        <span
                          className={cn(
                            "font-bold tabular-nums",
                            m.quantityDelta >= 0
                              ? "text-emerald-600 dark:text-emerald-400"
                              : "text-rose-600 dark:text-rose-400"
                          )}
                        >
                          {m.quantityDelta >= 0 ? `+${formatQty(m.quantityDelta)}` : formatQty(m.quantityDelta)}
                        </span>
                        <p className="text-[10px] text-muted-foreground tabular-nums">
                          Saldo: {formatQty(m.quantityAfter)}
                        </p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </TabsContent>
          </Tabs>
        </div>
      </SheetContent>
    </Sheet>
  );
}
