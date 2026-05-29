"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";
import { mockProdutos } from "@/features/registry/entities/produtos/mocks";
import { produtosTabs } from "@/features/registry/entities/produtos/definitions";
import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryRelatedDataPanel } from "@/components/registry/RegistryRelatedDataPanel";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { Input } from "@/components/ui/input";
import { Progress } from "@/components/ui/progress";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { toast } from "sonner";
import { Calendar, Copy, MapPin, MoreHorizontal, PencilLine, Power, Tag, Trash2 } from "lucide-react";
import type { ReactNode } from "react";

export default function ProdutoDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const adapter = useMemo(() => createRegistryAdapter<ProdutoData>("produtos"), []);
  const [record, setRecord] = useState<RegistryRecord<ProdutoData> | null>(null);
  const [activeTab, setActiveTab] = useState(produtosTabs[0]?.id ?? "geral");

  const [movType, setMovType] = useState<"entrada" | "saida">("entrada");
  const [movChannel, setMovChannel] = useState<"fisico" | "ecommerce">("fisico");
  const [movQty, setMovQty] = useState<string>("");
  const [movNote, setMovNote] = useState<string>("");
  const [savingMove, setSavingMove] = useState(false);

  const formatMoney = (v: number) => v.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

  const formatChannel = (c?: string) => (c === "ecommerce" ? "E-commerce" : c === "fisico" ? "Físico" : "—");

  const fmtDate = (iso?: string) => {
    if (!iso) return "—";
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? "—" : d.toLocaleString("pt-BR");
  };

  const onlyDigits = (v: string) => v.replace(/\D/g, "");

  const pricing = useMemo(() => {
    if (!record) return null;
    const venda = record.data.precoCustos.precoVenda ?? 0;
    const custo = record.data.precoCustos.custo ?? 0;
    const lucro = venda - custo;
    const margemCalc = venda > 0 ? (lucro / venda) * 100 : 0;
    return { venda, custo, lucro, margemCalc };
  }, [record]);

  const stockTone = useMemo(() => {
    const d = record?.data.estoque?.disponivel ?? 0;
    if (d <= 0) return "critical" as const;
    if (d < 5) return "low" as const;
    if (d <= 10) return "mid" as const;
    return "ok" as const;
  }, [record]);

  const handleToggleActive = async () => {
    if (!record) return;
    const nextStatus = record.status === "active" ? "inactive" : "active";
    try {
      const updated = await adapter.update({
        id: record.id,
        version: record.version,
        data: record.data,
        status: nextStatus,
        auditNote: nextStatus === "active" ? "Ativado" : "Inativado",
        changedFields: ["status"]
      } as any);
      setRecord(updated);
      toast.success(nextStatus === "active" ? "Produto ativado" : "Produto inativado");
    } catch (e: any) {
      toast.error("Não foi possível atualizar status", { description: e?.message ?? "Erro inesperado" });
    }
  };

  const handleDuplicate = async () => {
    if (!record) return;
    try {
      const created = await adapter.create({
        data: record.data,
        status: record.status
      } as any);
      toast.success("Produto duplicado");
      router.push(`/cadastros/produtos/${created.id}`);
    } catch (e: any) {
      toast.error("Não foi possível duplicar", { description: e?.message ?? "Erro inesperado" });
    }
  };

  useEffect(() => {
    let alive = true;
    adapter
      .getById(id)
      .then((r) => {
        if (!alive) return;
        setRecord(r);
      })
      .catch(() => {
        if (!alive) return;
        setRecord(mockProdutos.find((m) => m.id === id) ?? null);
      });
    return () => {
      alive = false;
    };
  }, [adapter, id]);

  const handleRegisterMovement = async () => {
    if (!record) return;
    const qty = Number(String(movQty).replace(",", "."));
    if (!Number.isFinite(qty) || qty <= 0) {
      toast.error("Informe uma quantidade válida");
      return;
    }

    const nextData: ProdutoData = {
      ...record.data,
      estoque: {
        ...record.data.estoque,
        estoqueAtual:
          movType === "entrada" ? record.data.estoque.estoqueAtual + qty : Math.max(0, record.data.estoque.estoqueAtual - qty),
        disponivel:
          movType === "entrada" ? record.data.estoque.disponivel + qty : Math.max(0, record.data.estoque.disponivel - qty)
      },
      ultimaEntrada:
        movType === "entrada"
          ? { date: new Date().toISOString(), quantity: qty, channel: movChannel, note: movNote.trim() || undefined }
          : record.data.ultimaEntrada,
      ultimaSaida:
        movType === "saida"
          ? { date: new Date().toISOString(), quantity: qty, channel: movChannel, note: movNote.trim() || undefined }
          : record.data.ultimaSaida
    };

    setSavingMove(true);
    try {
      const updated = await adapter.update({
        id: record.id,
        version: record.version,
        data: nextData,
        auditNote: `Movimento de estoque: ${movType} (${movChannel})`,
        changedFields: ["data.estoque", movType === "entrada" ? "data.ultimaEntrada" : "data.ultimaSaida"]
      });
      setRecord(updated);
      setMovQty("");
      setMovNote("");
      toast.success("Movimentação registrada");
    } catch (e: any) {
      toast.error("Não foi possível registrar", { description: e?.message ?? "Erro inesperado" });
    } finally {
      setSavingMove(false);
    }
  };

  const panels = {
    geral: (
      <SecondScreenCard title="Visão geral" description="Identificação, catálogo e preço com um resumo rápido.">
        <div className="grid gap-3 lg:grid-cols-3">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Produto</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record?.data.nome ?? "—"}</div>
            <div className="mt-1 text-xs text-muted-foreground">Código: {record?.data.codigoInterno ?? "—"}</div>
            <div className="mt-1 text-xs text-muted-foreground">SKU: {record?.data.sku ?? "—"}</div>
          </div>

          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Catálogo</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record?.data.categoria ?? "—"}</div>
            <div className="mt-1 text-xs text-muted-foreground">Marca: {record?.data.marca?.trim() ? record.data.marca : "—"}</div>
            <div className="mt-1 text-xs text-muted-foreground">Coleção: {record?.data.colecao?.trim() ? record.data.colecao : "—"}</div>
          </div>

          <div className="rounded-[14px] border border-orange-500/12 dark:border-orange-400/14 bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)] ring-1 ring-orange-500/8 dark:ring-orange-400/10">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Preço</div>
            <div className="mt-2 text-sm font-semibold text-foreground">
              {record ? formatMoney(record.data.precoCustos.precoVenda) : "—"}
            </div>
            <div className="mt-1 text-xs text-muted-foreground">
              Custo: {record ? formatMoney(record.data.precoCustos.custo) : "—"}
            </div>
            <div className="mt-1 text-xs text-muted-foreground">
              Promo: {record?.data.precoCustos.precoPromocional != null ? formatMoney(record.data.precoCustos.precoPromocional) : "—"}
            </div>
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <span
                className={
                  pricing
                    ? [
                        "inline-flex items-center rounded-full border px-2.5 py-1 text-[12px] font-semibold tabular-nums",
                        pricing.margemCalc < 15
                          ? "border-rose-500/18 bg-rose-500/10 text-rose-700 dark:text-rose-300"
                          : pricing.margemCalc < 25
                            ? "border-amber-500/18 bg-amber-500/10 text-amber-800 dark:text-amber-300"
                            : "border-emerald-500/18 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300"
                      ].join(" ")
                    : "inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-muted/50 px-2.5 py-1 text-[12px] font-semibold text-muted-foreground"
                }
              >
                Margem {pricing ? `${pricing.margemCalc.toFixed(1)}%` : "—"}
              </span>
              <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.05] px-2.5 py-1 text-[12px] font-semibold text-foreground/85 tabular-nums">
                Lucro {pricing ? formatMoney(pricing.lucro) : "—"}
              </span>
            </div>
          </div>
        </div>

        <div className="mt-4 grid gap-3 lg:grid-cols-2">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Descrição</div>
            <div className="mt-2 text-sm text-muted-foreground whitespace-pre-wrap">
              {record?.data.descricao?.trim() ? record.data.descricao : "—"}
            </div>
          </div>

          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Óptico / Técnico</div>
            <div className="mt-2 text-sm text-muted-foreground">Categoria óptica: {record?.data.categoriaOptica ?? "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Tipo: {record?.data.tipo === "servico" ? "Serviço" : "Produto"}</div>
          </div>
        </div>
      </SecondScreenCard>
    ),
    fiscal: (
      <SecondScreenCard title="Fiscal" description="NCM/CEST/CFOP e tributos por produto.">
        <div className="grid gap-3 lg:grid-cols-3">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Classificação</div>
            <div className="mt-2 text-sm font-semibold text-foreground">NCM: {record?.data.fiscal.ncm ?? "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">CEST: {record?.data.fiscal.cest?.trim() ? record.data.fiscal.cest : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Origem: {record?.data.fiscal.origemProduto ?? "—"}</div>
          </div>

          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Operação</div>
            <div className="mt-2 text-sm font-semibold text-foreground">CFOP: {record?.data.fiscal.cfopPadrao ?? "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Natureza: {record?.data.fiscal.naturezaOperacao?.trim() ? record.data.fiscal.naturezaOperacao : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Regra por UF: {record?.data.fiscal.regraFiscalUf?.trim() ? record.data.fiscal.regraFiscalUf : "—"}</div>
          </div>

          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Tributos</div>
            <div className="mt-2 text-sm text-muted-foreground">CST ICMS: {record?.data.fiscal.cstIcms?.trim() ? record.data.fiscal.cstIcms : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">CST PIS: {record?.data.fiscal.cstPis?.trim() ? record.data.fiscal.cstPis : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">CST COFINS: {record?.data.fiscal.cstCofins?.trim() ? record.data.fiscal.cstCofins : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">IBS: {record?.data.fiscal.ibs != null ? `${record.data.fiscal.ibs}%` : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">CBS: {record?.data.fiscal.cbs != null ? `${record.data.fiscal.cbs}%` : "—"}</div>
          </div>
        </div>
      </SecondScreenCard>
    ),
    preco: (
      <SecondScreenCard title="Preço e custos" description="Preço de venda, custo, margem e tabela.">
        <div className="grid gap-3 lg:grid-cols-3">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Custo</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record ? formatMoney(record.data.precoCustos.custo) : "—"}</div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Venda</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record ? formatMoney(record.data.precoCustos.precoVenda) : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Promo: {record?.data.precoCustos.precoPromocional != null ? formatMoney(record.data.precoCustos.precoPromocional) : "—"}</div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Regras</div>
            <div className="mt-2 text-sm text-muted-foreground">Margem: {record?.data.precoCustos.margem != null ? `${record.data.precoCustos.margem.toFixed(2)}%` : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Comissão: {record?.data.precoCustos.comissao != null ? `${record.data.precoCustos.comissao}%` : "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Tabela: {record?.data.precoCustos.tabelaPreco?.trim() ? record.data.precoCustos.tabelaPreco : "—"}</div>
          </div>
        </div>
      </SecondScreenCard>
    ),
    estoque: (
      <SecondScreenCard title="Estoque e movimentações" description="Controle por filial e última entrada/saída (físico/e-commerce).">
        <div className="grid gap-3 lg:grid-cols-4">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Disponível</div>
            <div className="mt-2 text-2xl font-bold tracking-tight text-foreground tabular-nums">
              {record ? record.data.estoque.disponivel : "—"}
            </div>
            <div className="mt-3">
              <Progress
                value={
                  record
                    ? Math.max(
                        0,
                        Math.min(
                          100,
                          ((record.data.estoque.disponivel ?? 0) / Math.max(1, record.data.estoque.estoqueMaximo ?? 1)) * 100
                        )
                      )
                    : 0
                }
                className={
                  stockTone === "critical"
                    ? "h-2 bg-rose-500/10 [&_[data-slot=progress-indicator]]:bg-rose-500"
                    : stockTone === "low"
                      ? "h-2 bg-rose-500/10 [&_[data-slot=progress-indicator]]:bg-rose-500"
                      : stockTone === "mid"
                        ? "h-2 bg-amber-500/10 [&_[data-slot=progress-indicator]]:bg-amber-500"
                        : "h-2 bg-emerald-500/10 [&_[data-slot=progress-indicator]]:bg-emerald-500"
                }
              />
              <div className="mt-2 flex items-center justify-between text-xs text-muted-foreground">
                <span>Mín {record ? record.data.estoque.estoqueMinimo : "—"}</span>
                <span>Máx {record ? record.data.estoque.estoqueMaximo : "—"}</span>
              </div>
            </div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Reservado</div>
            <div className="mt-2 text-2xl font-bold tracking-tight text-foreground tabular-nums">
              {record ? record.data.estoque.reservado : "—"}
            </div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Em trânsito</div>
            <div className="mt-2 text-2xl font-bold tracking-tight text-foreground tabular-nums">
              {record ? record.data.estoque.emTransito : "—"}
            </div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Localização</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record?.data.estoque.localizacao?.trim() ? record.data.estoque.localizacao : "—"}</div>
            <div className="mt-1 text-xs text-muted-foreground">Filial: {record?.data.estoque.branchName ?? "—"}</div>
          </div>
        </div>

        <div className="mt-4 grid gap-3 lg:grid-cols-2">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Última entrada</div>
            <div className="mt-2 text-sm text-muted-foreground">Data: {fmtDate(record?.data.ultimaEntrada?.date)}</div>
            <div className="mt-1 text-sm text-muted-foreground">Quantidade: {record?.data.ultimaEntrada?.quantity ?? "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Canal: {formatChannel(record?.data.ultimaEntrada?.channel)}</div>
            <div className="mt-1 text-sm text-muted-foreground">Nota: {record?.data.ultimaEntrada?.note?.trim() ? record.data.ultimaEntrada.note : "—"}</div>
          </div>

          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Última saída</div>
            <div className="mt-2 text-sm text-muted-foreground">Data: {fmtDate(record?.data.ultimaSaida?.date)}</div>
            <div className="mt-1 text-sm text-muted-foreground">Quantidade: {record?.data.ultimaSaida?.quantity ?? "—"}</div>
            <div className="mt-1 text-sm text-muted-foreground">Canal: {formatChannel(record?.data.ultimaSaida?.channel)}</div>
            <div className="mt-1 text-sm text-muted-foreground">Nota: {record?.data.ultimaSaida?.note?.trim() ? record.data.ultimaSaida.note : "—"}</div>
          </div>
        </div>

        <div className="mt-4 rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <div className="text-sm font-semibold text-foreground">Registrar movimentação</div>
              <div className="text-xs text-muted-foreground">Entrada ou saída com canal (físico / e-commerce).</div>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <Button
                variant={movType === "entrada" ? "default" : "outline"}
                onClick={() => setMovType("entrada")}
                type="button"
              >
                Entrada
              </Button>
              <Button
                variant={movType === "saida" ? "default" : "outline"}
                onClick={() => setMovType("saida")}
                type="button"
              >
                Saída
              </Button>
            </div>
          </div>

          <div className="mt-4 grid gap-3 md:grid-cols-4">
            <div>
              <div className="text-xs text-muted-foreground">Canal</div>
              <Select value={movChannel} onValueChange={(v) => setMovChannel(v as any)}>
                <SelectTrigger className="mt-1 h-10 rounded-xl">
                  <SelectValue placeholder="Selecione" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="fisico">Físico</SelectItem>
                  <SelectItem value="ecommerce">E-commerce</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div>
              <div className="text-xs text-muted-foreground">Quantidade</div>
              <Input className="mt-1" value={movQty} onChange={(e) => setMovQty(onlyDigits(e.target.value))} placeholder="0" />
            </div>
            <div className="md:col-span-2">
              <div className="text-xs text-muted-foreground">Nota (opcional)</div>
              <Input className="mt-1" value={movNote} onChange={(e) => setMovNote(e.target.value)} placeholder="Ex.: NF, pedido e-commerce, ajuste..." />
            </div>
          </div>

          <div className="mt-4 flex justify-end">
            <Button type="button" disabled={!record || savingMove} onClick={handleRegisterMovement} className="bg-primary text-primary-foreground hover:bg-primary/90">
              {savingMove ? "Salvando..." : "Registrar"}
            </Button>
          </div>
        </div>
      </SecondScreenCard>
    ),
    variacoes: (
      <SecondScreenCard title="Variações">
        <div className="grid gap-3 lg:grid-cols-2">
          {(record?.data.variacoes ?? []).length ? (
            (record?.data.variacoes ?? []).map((v) => (
              <div
                key={v.sku}
                className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]"
              >
                <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">SKU</div>
                <div className="mt-2 text-sm font-semibold text-foreground">{v.sku}</div>
                <div className="mt-2 text-sm text-muted-foreground">
                  Cor: {v.cor || "—"} · Tamanho: {v.tamanho || "—"} · Material: {v.material || "—"}
                </div>
              </div>
            ))
          ) : (
            <div className="text-sm text-muted-foreground">Nenhuma variação cadastrada.</div>
          )}
        </div>
      </SecondScreenCard>
    ),
    optico: (
      <SecondScreenCard title="Óptico / Técnico">
        <div className="grid gap-3 lg:grid-cols-2">
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Categoria óptica</div>
            <div className="mt-2 text-sm font-semibold text-foreground">{record?.data.categoriaOptica ?? "—"}</div>
          </div>
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Detalhes</div>
            <pre className="mt-2 whitespace-pre-wrap text-xs text-muted-foreground">
              {JSON.stringify(
                {
                  armacao: record?.data.opticoArmacao,
                  lente: record?.data.opticoLente,
                  lenteContato: record?.data.opticoLenteContato
                },
                null,
                2
              )}
            </pre>
          </div>
        </div>
      </SecondScreenCard>
    ),
    fornecedores: (
      <SecondScreenCard title="Fornecedores">
        <div className="grid gap-3 lg:grid-cols-2">
          {(record?.data.fornecedores ?? []).length ? (
            (record?.data.fornecedores ?? []).map((f, idx) => (
              <div
                key={`${f.fornecedorNome}-${idx}`}
                className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]"
              >
                <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Fornecedor</div>
                <div className="mt-2 text-sm font-semibold text-foreground">{f.fornecedorNome}</div>
                <div className="mt-1 text-sm text-muted-foreground">Preço compra: {f.precoCompra != null ? formatMoney(f.precoCompra) : "—"}</div>
                <div className="mt-1 text-sm text-muted-foreground">Prazo: {f.prazoEntregaDias != null ? `${f.prazoEntregaDias} dias` : "—"}</div>
                <div className="mt-1 text-sm text-muted-foreground">Código: {f.codigoFornecedor?.trim() ? f.codigoFornecedor : "—"}</div>
              </div>
            ))
          ) : (
            <div className="text-sm text-muted-foreground">Nenhum fornecedor cadastrado.</div>
          )}
        </div>
      </SecondScreenCard>
    ),
    midia: (
      <SecondScreenCard title="Mídia">
        <RegistryAttachmentsPanel attachments={record?.attachments ?? []} />
      </SecondScreenCard>
    ),
    historico: (
      <SecondScreenCard title="Histórico">
        <RegistryAuditPanel entries={record?.audit ?? []} />
        <div className="mt-4">
          <RegistryNotesPanel value={record?.data.historicoResumo ?? ""} />
        </div>
      </SecondScreenCard>
    )
  } as Record<string, ReactNode>;

  return (
    <SecondScreenLayout
      title="Produtos"
      description="Cadastro ERP · visão completa com fiscal, estoque, técnico e histórico."
      backHref="/cadastros/produtos"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/produtos" },
        { label: "Produtos" },
        { label: "Detalhe" }
      ]}
      secondaryActions={
        record ? (
          <>
            <Button
              variant="outline"
              className="h-10 rounded-xl gap-2"
              onClick={() => router.push(`/cadastros/produtos/${id}/editar`)}
              type="button"
            >
              <PencilLine className="h-4 w-4" />
              Editar
            </Button>
            <Button variant="outline" className="h-10 rounded-xl gap-2" onClick={handleToggleActive} type="button">
              <Power className="h-4 w-4" />
              {record.status === "active" ? "Inativar" : "Ativar"}
            </Button>
            <Button variant="outline" className="h-10 rounded-xl gap-2" onClick={handleDuplicate} type="button">
              <Copy className="h-4 w-4" />
              Duplicar
            </Button>
            <Button
              variant="destructive"
              className="h-10 rounded-xl gap-2"
              onClick={async () => {
                await adapter.remove(record.id);
                router.push("/cadastros/produtos");
              }}
              type="button"
            >
              <Trash2 className="h-4 w-4" />
              Excluir
            </Button>
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button
                  variant="ghost"
                  size="icon"
                  className="h-10 w-10 rounded-xl border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.04]"
                  aria-label="Mais opções"
                  type="button"
                >
                  <MoreHorizontal className="h-4 w-4" />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="min-w-56">
                <DropdownMenuItem
                  onSelect={(e) => {
                    e.preventDefault();
                    navigator.clipboard.writeText(record.id);
                    toast.success("ID copiado");
                  }}
                >
                  Copiar ID
                </DropdownMenuItem>
                <DropdownMenuItem
                  onSelect={(e) => {
                    e.preventDefault();
                    navigator.clipboard.writeText(record.data.codigoInterno ?? "");
                    toast.success("Código copiado");
                  }}
                >
                  Copiar código
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem
                  variant="destructive"
                  onSelect={async (e) => {
                    e.preventDefault();
                    await adapter.remove(record.id);
                    router.push("/cadastros/produtos");
                  }}
                >
                  Excluir
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </>
        ) : null
      }
    >
      {record ? (
        <SecondScreenCard>
          <div className="relative overflow-hidden rounded-[20px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] shadow-[0_14px_40px_rgba(15,23,42,0.06)] backdrop-blur-md">
            <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-orange-500/[0.08] via-transparent to-transparent" />
            <div className="relative p-5">
              <div className="flex flex-wrap items-start justify-between gap-4">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                    <span className="font-semibold uppercase tracking-[0.14em]">{record.data.codigoInterno}</span>
                    <span className="h-1 w-1 rounded-full bg-muted-foreground/40" />
                    <span className="font-semibold uppercase tracking-[0.14em]">{record.branchName ?? "—"}</span>
                    {record.data.categoria?.trim() ? (
                      <>
                        <span className="h-1 w-1 rounded-full bg-muted-foreground/40" />
                        <span className="inline-flex items-center gap-2 rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.05] px-2.5 py-1 text-[12px] font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.55)]">
                          <Tag className="h-3.5 w-3.5" />
                          {record.data.categoria}
                        </span>
                      </>
                    ) : null}
                  </div>

                  <h2 className="mt-2 text-2xl font-semibold tracking-tight text-foreground leading-tight truncate">
                    {record.data.nome}
                  </h2>

                  <div className="mt-3 flex flex-wrap items-center gap-2">
                    <span
                      className={
                        record.status === "active"
                          ? "inline-flex items-center rounded-full border border-emerald-500/18 bg-emerald-500/10 px-2.5 py-1 text-xs font-semibold text-emerald-700 dark:text-emerald-300"
                          : record.status === "inactive"
                            ? "inline-flex items-center rounded-full border border-black/[0.10] dark:border-white/[0.12] bg-muted/50 px-2.5 py-1 text-xs font-semibold text-muted-foreground"
                            : "inline-flex items-center rounded-full border border-rose-500/18 bg-rose-500/10 px-2.5 py-1 text-xs font-semibold text-rose-700 dark:text-rose-300"
                      }
                    >
                      {record.status === "active" ? "Ativo" : record.status === "inactive" ? "Inativo" : "Bloqueado"}
                    </span>
                    <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.05] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.55)]">
                      {record.data.tipo === "servico" ? "Serviço" : "Produto"}
                    </span>
                    {record.data.categoriaOptica ? (
                      <span className="inline-flex items-center gap-2 rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
                        <Tag className="h-3.5 w-3.5" />
                        {record.data.categoriaOptica.toUpperCase()}
                      </span>
                    ) : null}
                    {record.data.estoque?.disponivel != null && record.data.estoque.disponivel <= 0 ? (
                      <span className="inline-flex items-center rounded-full border border-rose-500/18 bg-rose-500/10 px-2.5 py-1 text-xs font-semibold text-rose-700 dark:text-rose-300">
                        Sem estoque
                      </span>
                    ) : null}
                  </div>

                  <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-sm text-muted-foreground">
                    <span className="inline-flex items-center gap-2">
                      <Calendar className="h-4 w-4" />
                      Criação {record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}
                    </span>
                    <span className="inline-flex items-center gap-2">
                      <Calendar className="h-4 w-4" />
                      Atualização {record.updatedAt ? new Date(record.updatedAt).toLocaleDateString("pt-BR") : "—"}
                    </span>
                    <span className="inline-flex items-center gap-2">
                      <MapPin className="h-4 w-4" />
                      Filial vinculada {record.branchName ?? "—"}
                    </span>
                  </div>
                </div>

                <div className="min-w-[220px]">
                  <div className="mt-3 hidden lg:block rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] px-4 py-3 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                    <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">ID</div>
                    <div className="mt-2 text-sm font-semibold text-foreground tabular-nums">{record.id}</div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </SecondScreenCard>
      ) : null}

      <SecondScreenTabs items={produtosTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />
    </SecondScreenLayout>
  );
}

