"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { createRegistryAdapter, type RegistryListResponse, type RegistryRecord } from "@/features/registry/adapters";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";
import { mockProdutos } from "@/features/registry/entities/produtos/mocks";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { StatusBadge } from "@/components/status/StatusBadge";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Search, SlidersHorizontal } from "lucide-react";
import { cn } from "@/lib/utils";

export default function ProdutosListPage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<ProdutoData>("produtos"), []);
  const [q, setQ] = useState("");
  const [page, setPage] = useState(1);
  const [data, setData] = useState<RegistryListResponse<ProdutoData> | null>(null);
  const [loading, setLoading] = useState(false);

  const [statusFilter, setStatusFilter] = useState<"all" | "active" | "inactive">("all");
  const [typeFilter, setTypeFilter] = useState<"all" | "produto" | "servico">("all");
  const [stockFilter, setStockFilter] = useState<"all" | "ok" | "low" | "zero">("all");

  const summary = useMemo(() => {
    const items = (data?.items ?? []) as Array<RegistryRecord<ProdutoData>>;
    const total = items.length;
    const ativos = items.filter((i) => i.status === "active").length;
    const inativos = items.filter((i) => i.status === "inactive").length;
    const servicos = items.filter((i) => i.data?.tipo === "servico").length;
    const baixoEstoque = items.filter((i) => (i.data?.estoque?.disponivel ?? 0) <= 2).length;
    return { total, ativos, inativos, servicos, baixoEstoque };
  }, [data?.items]);

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: "products-total",
        label: "Total de produtos",
        value: String(summary.total),
        trend: "neutral",
        tone: "default",
        comparisonLabel: "No catálogo",
        comparisonValue: `${summary.ativos} ativos`,
        sparkline: [summary.total - 2, summary.total - 1, summary.total, summary.total + 1, summary.total]
      },
      {
        id: "products-active",
        label: "Ativos",
        value: String(summary.ativos),
        trend: "up",
        tone: "success",
        delta: `${summary.total ? Math.round((summary.ativos / summary.total) * 100) : 0}% do catálogo`,
        sparkline: [summary.ativos - 1, summary.ativos, summary.ativos + 1, summary.ativos, summary.ativos + 1]
      },
      {
        id: "products-inactive",
        label: "Inativos",
        value: String(summary.inativos),
        trend: summary.inativos > 0 ? "down" : "neutral",
        tone: "default",
        delta: summary.inativos > 0 ? "Revisar cadastros" : "Tudo ok",
        sparkline: [summary.inativos + 1, summary.inativos, summary.inativos, summary.inativos, Math.max(0, summary.inativos - 1)]
      },
      {
        id: "products-lowstock",
        label: "Baixo estoque",
        value: String(summary.baixoEstoque),
        trend: summary.baixoEstoque > 0 ? "up" : "neutral",
        tone: "warning",
        delta: summary.baixoEstoque > 0 ? "Atenção na reposição" : "Sem alertas",
        sparkline: [summary.baixoEstoque, summary.baixoEstoque + 1, summary.baixoEstoque, summary.baixoEstoque + 1, summary.baixoEstoque]
      },
      {
        id: "products-services",
        label: "Serviços",
        value: String(summary.servicos),
        trend: "neutral",
        tone: "default",
        comparisonLabel: "Tipo",
        comparisonValue: summary.servicos ? "Ativo" : "—",
        sparkline: [summary.servicos, summary.servicos, summary.servicos + 1, summary.servicos, summary.servicos]
      }
    ],
    [summary.ativos, summary.baixoEstoque, summary.inativos, summary.servicos, summary.total]
  );

  const filteredItems = useMemo(() => {
    const items = (data?.items ?? []) as Array<RegistryRecord<ProdutoData>>;
    return items.filter((row) => {
      if (statusFilter !== "all" && row.status !== statusFilter) return false;
      if (typeFilter !== "all" && row.data?.tipo !== typeFilter) return false;
      if (stockFilter !== "all") {
        const stock = row.data?.estoque?.disponivel ?? 0;
        if (stockFilter === "ok" && stock <= 2) return false;
        if (stockFilter === "low" && !(stock > 0 && stock <= 2)) return false;
        if (stockFilter === "zero" && stock !== 0) return false;
      }
      return true;
    });
  }, [data?.items, statusFilter, stockFilter, typeFilter]);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    adapter
      .list({ page, pageSize: 20, q })
      .then((res) => {
        if (!alive) return;
        if (res.total === 0) {
          const filtered = mockProdutos.filter((p) => {
            const hay = `${p.data.nome} ${p.data.codigoInterno} ${p.data.sku} ${p.data.codigoBarras ?? ""}`.toLowerCase();
            return hay.includes(q.toLowerCase());
          });
          setData({ items: filtered, total: filtered.length, page: 1, pageSize: 20 });
          return;
        }
        setData(res);
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });
    return () => {
      alive = false;
    };
  }, [adapter, page, q]);

  const columns = useMemo(
    () => [
      {
        key: "codigoInterno",
        header: "Código",
        render: (row: RegistryRecord<ProdutoData>) => (
          <div className="min-w-0">
            <div className="font-medium text-foreground tabular-nums">{row.data.codigoInterno}</div>
            <div className="mt-0.5 text-xs text-muted-foreground tabular-nums truncate">{row.data.codigoBarras ?? "—"}</div>
          </div>
        )
      },
      {
        key: "nome",
        header: "Produto",
        render: (row: RegistryRecord<ProdutoData>) => (
          <div className="min-w-0">
            <div className="font-semibold text-foreground truncate leading-tight">{row.data.nome}</div>
            <div className="mt-0.5 text-xs text-muted-foreground tabular-nums truncate">SKU: {row.data.sku}</div>
          </div>
        )
      },
      { key: "sku", header: "SKU", render: (row: RegistryRecord<ProdutoData>) => <span className="text-sm text-muted-foreground tabular-nums">{row.data.sku}</span> },
      {
        key: "tipo",
        header: "Tipo",
        render: (row: RegistryRecord<ProdutoData>) => (
          <span className="text-sm text-foreground/80">{row.data.tipo === "produto" ? "Produto" : "Serviço"}</span>
        )
      },
      {
        key: "preco",
        header: "Preço",
        render: (row: RegistryRecord<ProdutoData>) =>
          row.data.precoCustos.precoVenda.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
      },
      {
        key: "estoque",
        header: "Disponível",
        render: (row: RegistryRecord<ProdutoData>) => {
          const v = row.data.estoque.disponivel ?? 0;
          const tone = v < 5 ? "error" : v <= 10 ? "warning" : "default";
          return (
            <span
              className={cn(
                "inline-flex items-center rounded-full px-2.5 py-1 text-[12px] font-semibold tabular-nums border shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
                tone === "default" && "bg-muted/50 text-foreground/80 border-black/[0.06] dark:border-white/[0.08]",
                tone === "warning" && "bg-amber-500/10 text-amber-800 border-amber-500/18 dark:text-amber-300 dark:border-amber-400/18",
                tone === "error" && "bg-rose-500/10 text-rose-700 border-rose-500/18 dark:text-rose-300 dark:border-rose-400/18"
              )}
            >
              {String(v)}
            </span>
          );
        }
      },
      {
        key: "status",
        header: "Status",
        render: (row: RegistryRecord<ProdutoData>) => (
          <StatusBadge
            label={row.status === "active" ? "Ativo" : row.status === "inactive" ? "Inativo" : "Bloqueado"}
            variant={row.status === "active" ? "success" : row.status === "inactive" ? "default" : "error"}
          />
        )
      }
    ],
    []
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Produtos"
          subtitle="Gerencie seu catálogo com controle de estoque e fiscal."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/dashboard")}
              onNew={() => router.push("/cadastros/produtos/novo")}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros" },
            { label: "Produtos" }
          ]}
        />
      }
    >
      <div className="relative space-y-6">
        <div className="pointer-events-none absolute inset-x-0 -top-10 h-[240px] bg-[radial-gradient(70%_70%_at_50%_0%,rgba(249,115,22,0.14),transparent_68%)] dark:bg-[radial-gradient(70%_70%_at_50%_0%,rgba(249,115,22,0.18),transparent_68%)] opacity-80" />
        <div className="pointer-events-none absolute inset-x-0 -top-10 h-[240px] bg-gradient-to-b from-[#f8fafc] to-transparent dark:from-[#0b0f14] dark:to-transparent opacity-75" />

        <section className="relative grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
          {kpis.map((item, index) => (
            <KpiCard key={item.id} item={item} index={index} compact />
          ))}
        </section>

        <RegistryFiltersBar>
          <div className="flex flex-wrap items-center gap-3">
            <div className="relative flex-1 min-w-[260px]">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground/70" />
              <Input
                value={q}
                onChange={(e) => setQ(e.target.value)}
                placeholder="Buscar por nome, SKU, código de barras..."
                className="h-10 rounded-xl pl-9 bg-white/70 dark:bg-white/[0.03] focus-visible:ring-2 focus-visible:ring-orange-500/20 focus-visible:ring-offset-0"
              />
            </div>

            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button
                  variant="outline"
                  className={cn(
                    "h-10 rounded-xl gap-2",
                    (statusFilter !== "all" || typeFilter !== "all" || stockFilter !== "all") &&
                      "border-primary/25 bg-white/80 dark:border-primary/20"
                  )}
                >
                  <SlidersHorizontal className="h-4 w-4" />
                  Filtros
                </Button>
              </DropdownMenuTrigger>

              <DropdownMenuContent align="end" className="min-w-72">
                <DropdownMenuLabel>Filtros</DropdownMenuLabel>
                <DropdownMenuSeparator />

                <DropdownMenuLabel className="pt-1">Status</DropdownMenuLabel>
                <DropdownMenuRadioGroup value={statusFilter} onValueChange={(v) => setStatusFilter(v as any)}>
                  <DropdownMenuRadioItem value="all">Todos</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="active">Ativo</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="inactive">Inativo</DropdownMenuRadioItem>
                </DropdownMenuRadioGroup>

                <DropdownMenuSeparator />
                <DropdownMenuLabel className="pt-1">Tipo</DropdownMenuLabel>
                <DropdownMenuRadioGroup value={typeFilter} onValueChange={(v) => setTypeFilter(v as any)}>
                  <DropdownMenuRadioItem value="all">Todos</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="produto">Produto</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="servico">Serviço</DropdownMenuRadioItem>
                </DropdownMenuRadioGroup>

                <DropdownMenuSeparator />
                <DropdownMenuLabel className="pt-1">Estoque</DropdownMenuLabel>
                <DropdownMenuRadioGroup value={stockFilter} onValueChange={(v) => setStockFilter(v as any)}>
                  <DropdownMenuRadioItem value="all">Todos</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="ok">Disponível</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="low">Baixo</DropdownMenuRadioItem>
                  <DropdownMenuRadioItem value="zero">Zerado</DropdownMenuRadioItem>
                </DropdownMenuRadioGroup>

                <DropdownMenuSeparator />
                <DropdownMenuItem
                  onSelect={(e) => {
                    e.preventDefault();
                    setStatusFilter("all");
                    setTypeFilter("all");
                    setStockFilter("all");
                  }}
                >
                  Limpar filtros
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>

            <Button
              variant="outline"
              className="h-10 rounded-xl"
              onClick={() => {
                setQ("");
                setStatusFilter("all");
                setTypeFilter("all");
                setStockFilter("all");
              }}
            >
              Limpar
            </Button>
          </div>
        </RegistryFiltersBar>

        <RegistryListTable
          columns={columns as any}
          data={filteredItems as any}
          rowKey={(r) => (r as RegistryRecord<ProdutoData>).id}
          isLoading={loading}
          onRowClick={(row) => router.push(`/cadastros/produtos/${(row as RegistryRecord<ProdutoData>).id}`)}
          rowActionsAsMenu
          rowActions={(row) => [
            {
              id: "detalhe",
              label: "Ver detalhes",
              variant: "ghost",
              onClick: () => router.push(`/cadastros/produtos/${(row as RegistryRecord<ProdutoData>).id}`)
            },
            {
              id: "editar",
              label: "Editar",
              variant: "ghost",
              onClick: () => router.push(`/cadastros/produtos/${(row as RegistryRecord<ProdutoData>).id}/editar`)
            },
            {
              id: "ativar-inativar",
              label: (row as RegistryRecord<ProdutoData>).status === "active" ? "Inativar" : "Ativar",
              variant: "ghost",
              onClick: () => router.push(`/cadastros/produtos/${(row as RegistryRecord<ProdutoData>).id}/editar`)
            },
            {
              id: "ajustar-estoque",
              label: "Ajustar estoque",
              variant: "ghost",
              onClick: () => router.push(`/cadastros/produtos/${(row as RegistryRecord<ProdutoData>).id}/editar`)
            }
          ]}
        />

        {data ? (
          <RegistryPagination
            page={data.page}
            pageSize={data.pageSize}
            total={data.total}
            onPageChange={setPage}
          />
        ) : null}
      </div>
    </RegistryPageLayout>
  );
}

