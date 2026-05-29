"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";

import type { ClienteData } from "@/features/registry/entities/clientes/types";
import type { RegistryRecord } from "@/features/registry/adapters";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";

import { WhatsAppService } from "@/features/crm/whatsapp/service";

import { ArrowLeft, Calendar, MessageCircle, Phone } from "lucide-react";
import { cn } from "@/lib/utils";

type TimelineItem = {
  id: string;
  date: string;
  kind: "event" | "task" | "message";
  title: string;
  description?: string;
  meta: unknown;
};

function formatPhoneBR(value?: string) {
  if (!value) return "—";
  const digits = value.replace(/\D/g, "");
  if (digits.length === 11) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`;
  }
  if (digits.length === 10) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  }
  return value;
}

function formatBRL(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export default function CrmCliente360Page() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const [record, setRecord] = useState<RegistryRecord<ClienteData> | null>(null);
  const [wallet, setWallet] = useState<any | null>(null);
  const [timelinePack, setTimelinePack] = useState<{ timeline: TimelineItem[] } | null>(null);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;

    async function load() {
      try {
        const [recordRes, walletRes, timelineRes] = await Promise.all([
          fetch(new URL(`/api/cadastros/clientes/${id}`, window.location.origin).toString()),
          fetch(new URL("/api/crm/wallet", window.location.origin).toString()),
          fetch(new URL(`/api/crm/customers/${id}/timeline`, window.location.origin).toString())
        ]);

        if (recordRes.ok) {
          const r = (await recordRes.json()) as RegistryRecord<ClienteData>;
          if (!cancelled) setRecord(r);
        } else {
          if (!cancelled) setRecord(null);
        }

        if (walletRes.ok) {
          const payload = (await walletRes.json()) as any;
          const items = payload?.items ?? payload?.Items ?? [];
          const item = items.find((x: any) => String(x.customerId) === String(id) || String(x.customerId) === String(id).toLowerCase());
          if (!cancelled) setWallet(item ?? null);
        } else {
          if (!cancelled) setWallet(null);
        }

        if (timelineRes.ok) {
          const pack = (await timelineRes.json()) as any;
          if (!cancelled) setTimelinePack({ timeline: (pack?.timeline ?? []) as TimelineItem[] });
        } else {
          if (!cancelled) setTimelinePack({ timeline: [] });
        }
      } catch {
        if (!cancelled) {
          setRecord(null);
          setWallet(null);
          setTimelinePack({ timeline: [] });
        }
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, [id]);

  const [activeTab, setActiveTab] = useState<string>("overview");
  const [msgText, setMsgText] = useState<string>("");
  const [sending, setSending] = useState(false);

  const uiTabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "overview", label: "Visão 360°" },
      { id: "timeline", label: "Timeline" },
      { id: "messages", label: "Mensagens" },
      { id: "notes", label: "Notas" },
      { id: "attachments", label: "Anexos" }
    ],
    []
  );

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: "crm-360-total",
        label: "Total gasto",
        value: wallet ? formatBRL(wallet.totalSpent) : "—",
        trend: "neutral",
        comparisonLabel: "Últimos 12 meses",
        comparisonValue: wallet ? `${Math.max(0, Math.round(wallet.totalSpent * 0.22))} em 2025` : undefined,
        sparkline: wallet ? [12, 14, 13, 15, 17, 16, 18].map((v) => v + (wallet.totalSpent % 3)) : undefined
      },
      {
        id: "crm-360-count",
        label: "Compras",
        value: wallet ? String(wallet.purchaseCount) : "—",
        trend: wallet?.purchaseCount ? "up" : "neutral",
        delta: wallet?.purchaseCount ? "+3.1%" : undefined,
        tone: wallet?.purchaseCount ? "success" : undefined,
        comparisonLabel: "vs. mês anterior",
        comparisonValue: wallet ? String(Math.max(0, wallet.purchaseCount - 1)) : undefined,
        sparkline: wallet ? [2, 3, 4, 3, 5, 4, 6].map((v) => v + (wallet.purchaseCount % 2)) : undefined
      },
      {
        id: "crm-360-last",
        label: "Última compra",
        value: wallet?.lastPurchase ? new Date(wallet.lastPurchase).toLocaleDateString("pt-BR") : "—",
        trend: "neutral"
      },
      {
        id: "crm-360-days",
        label: "Dias sem comprar",
        value: wallet?.daysSinceLastPurchase != null ? String(wallet.daysSinceLastPurchase) : "—",
        trend: "neutral",
        tone: wallet?.daysSinceLastPurchase != null && wallet.daysSinceLastPurchase > 60 ? "warning" : undefined
      },
      {
        id: "crm-360-status",
        label: "Status",
        value: wallet?.status === "risk" ? "Em risco" : wallet?.status === "inactive" ? "Inativo" : "Ativo",
        trend: "neutral"
      }
    ],
    [wallet]
  );

  const insights = useMemo(() => {
    const days = wallet?.daysSinceLastPurchase ?? null;
    const risk = wallet?.status === "risk";
    const inactive = wallet?.status === "inactive";
    const hot = wallet?.temperature === "hot";

    return {
      risk,
      hot,
      inactive,
      longNoBuy: days != null && days >= 90
    };
  }, [wallet?.daysSinceLastPurchase, wallet?.status, wallet?.temperature]);

  const panels = useMemo(() => {
    return {
      overview: (
        <div className="space-y-4">
          <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
            <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(249,115,22,0.10),transparent_55%)]" />
            <div className="relative p-4 md:p-5">
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
                {kpis.map((item, index) => (
                  <KpiCard key={item.id} item={item} index={index} compact />
                ))}
              </div>
            </div>
          </section>

          <section className="grid gap-3 md:grid-cols-4">
            <div className={cn("card-premium rounded-[18px] p-4", insights.risk ? "border-rose-500/20" : "")}> 
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-rose-600 dark:text-rose-300">🚨 Atenção</div>
              <div className="mt-2 text-sm text-muted-foreground/85">
                {insights.risk ? "Cliente em risco: priorize follow-up" : "Relacionamento estável"}
              </div>
            </div>
            <div className={cn("card-premium rounded-[18px] p-4", insights.hot ? "border-orange-500/20" : "")}> 
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-[#b45309] dark:text-[#fdba74]">🔥 Oportunidade</div>
              <div className="mt-2 text-sm text-muted-foreground/85">
                {insights.hot ? "Alta chance de recompra" : "Sem sinal forte no momento"}
              </div>
            </div>
            <div className={cn("card-premium rounded-[18px] p-4", insights.longNoBuy ? "border-amber-500/20" : "")}> 
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-amber-700 dark:text-amber-300">📉 Reativação</div>
              <div className="mt-2 text-sm text-muted-foreground/85">
                {insights.longNoBuy ? "Sem compra há +90 dias" : "Recência dentro do esperado"}
              </div>
            </div>
            <div className={cn("card-premium rounded-[18px] p-4", insights.inactive ? "border-zinc-500/20" : "")}> 
              <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-zinc-700 dark:text-zinc-300">❄️ Status</div>
              <div className="mt-2 text-sm text-muted-foreground/85">
                {insights.inactive ? "Cliente inativo" : "Cliente ativo"}
              </div>
            </div>
          </section>

          <div className="grid gap-4 lg:grid-cols-3">
            <RegistrySectionCard title="Perfil" description="Dados principais e contato.">
              <div className="space-y-3 text-sm">
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Cliente</div>
                  <div className="font-semibold text-foreground text-right">{record?.data.name ?? "—"}</div>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Código</div>
                  <div className="font-semibold text-foreground text-right">{record?.data.code ?? record?.id ?? "—"}</div>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Telefone</div>
                  <div className="font-semibold text-foreground text-right">{formatPhoneBR(record?.data.contact?.phone)}</div>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">E-mail</div>
                  <div className="font-semibold text-foreground text-right">{record?.data.contact?.email ?? "—"}</div>
                </div>
              </div>
            </RegistrySectionCard>

            <RegistrySectionCard title="Oportunidades" description="Sinais de recompra e follow-up.">
              <div className="space-y-3 text-sm">
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Orçamento aberto</div>
                  <div className="font-semibold text-foreground">{wallet?.hasOpenQuote ? "Sim" : "Não"}</div>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Receita vence em</div>
                  <div className="font-semibold text-foreground">
                    {wallet?.prescriptionDueInDays != null ? `${wallet.prescriptionDueInDays} dias` : "—"}
                  </div>
                </div>
                <div className="flex items-center justify-between gap-3">
                  <div className="text-muted-foreground">Sugestão</div>
                  <div className="font-semibold text-foreground text-right">
                    {wallet?.daysSinceLastPurchase != null && wallet.daysSinceLastPurchase > 90
                      ? "Cliente em risco: acionar reativação"
                      : wallet?.daysSinceLastPurchase != null && wallet.daysSinceLastPurchase > 45
                        ? "Follow-up recomendado"
                        : "Manter relacionamento"}
                  </div>
                </div>
              </div>
            </RegistrySectionCard>

            <RegistrySectionCard title="Atalhos" description="Navegação rápida com contexto.">
              <div className="grid gap-2">
                <Button variant="outline" onClick={() => router.push(`/cadastros/clientes/${id}`)}>
                  Abrir cadastro do cliente
                </Button>
                <Button variant="outline" onClick={() => router.push(`/crm/carteira-clientes`)}>
                  Voltar para carteira
                </Button>
              </div>
            </RegistrySectionCard>
          </div>
        </div>
      ),
      timeline: (
        <RegistrySectionCard title="Timeline" description="Eventos, tarefas e mensagens em ordem cronológica.">
          <div className="space-y-3">
            {(timelinePack?.timeline ?? []).length ? (
              timelinePack?.timeline.map((t) => (
                <div
                  key={t.id}
                  className="group rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)] transition-all duration-200 hover:-translate-y-px hover:shadow-[0_14px_34px_rgba(15,23,42,0.07)]"
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <div className="flex items-center gap-2">
                        <div
                          className={cn(
                            "mt-1 h-2.5 w-2.5 rounded-full",
                            t.kind === "event"
                              ? "bg-orange-500 shadow-[0_0_0_3px_rgba(249,115,22,0.14)]"
                              : t.kind === "task"
                                ? "bg-amber-500 shadow-[0_0_0_3px_rgba(245,158,11,0.12)]"
                                : "bg-emerald-500 shadow-[0_0_0_3px_rgba(16,185,129,0.12)]"
                          )}
                        />
                        <div className="min-w-0">
                          <div className="text-sm font-semibold text-foreground truncate">{t.title}</div>
                          <div className="mt-1 text-xs text-muted-foreground">{new Date(t.date).toLocaleString("pt-BR")}</div>
                        </div>
                      </div>
                    </div>
                    <Badge
                      variant="outline"
                      className={cn(
                        "h-6",
                        t.kind === "event"
                          ? "border-orange-500/20 text-[#b45309] dark:text-[#fdba74]"
                          : t.kind === "task"
                            ? "border-amber-500/25 text-amber-700 dark:text-amber-300"
                            : "border-emerald-500/25 text-emerald-700 dark:text-emerald-300"
                      )}
                    >
                      {t.kind === "event" ? "Evento" : t.kind === "task" ? "Tarefa" : "Mensagem"}
                    </Badge>
                  </div>
                  <div className="mt-2 text-sm text-muted-foreground whitespace-pre-wrap">{t.description ?? "—"}</div>
                </div>
              ))
            ) : (
              <div className="text-sm text-muted-foreground">Nenhum item ainda.</div>
            )}
          </div>
        </RegistrySectionCard>
      ),
      messages: (
        <div className="space-y-4">
          <RegistrySectionCard title="Mensagens (WhatsApp)" description="Histórico e disparo manual (mock).">
            <div className="grid gap-3 md:grid-cols-3">
              <div className="md:col-span-2">
                <div className="text-xs text-muted-foreground">Mensagem</div>
                <Input value={msgText} onChange={(e) => setMsgText(e.target.value)} className="mt-1" placeholder="Olá {nome}, tudo bem?..." />
              </div>
              <div className="flex items-end">
                <Button
                  disabled={sending || !record?.data.contact?.phone || !msgText.trim()}
                  onClick={async () => {
                    if (!record?.data.contact?.phone) {
                      toast.error("Cliente sem telefone");
                      return;
                    }
                    setSending(true);
                    try {
                      const svc = new WhatsAppService();
                      await svc.send({
                        customerId: id,
                        to: record.data.contact.phone,
                        body: msgText.trim(),
                        templateName: "manual"
                      });
                      toast.success("Mensagem enviada (mock)");
                      setMsgText("");
                    } catch (e: any) {
                      toast.error("Falha ao enviar", { description: e?.message ?? "Erro inesperado" });
                    } finally {
                      setSending(false);
                    }
                  }}
                  className="w-full"
                >
                  {sending ? "Enviando..." : "Enviar"}
                </Button>
              </div>
            </div>
          </RegistrySectionCard>

          <RegistrySectionCard title="Últimas mensagens" description="Status enviado/entregue/lido.">
            <div className="space-y-3">
              <div className="text-sm text-muted-foreground">Nenhuma mensagem registrada ainda.</div>
            </div>
          </RegistrySectionCard>
        </div>
      ),
      notes: <RegistryNotesPanel value={record?.notes ?? ""} />,
      attachments: <RegistryAttachmentsPanel attachments={record?.attachments ?? []} />
    };
  }, [id, insights, kpis, msgText, record, router, sending, timelinePack?.timeline, wallet]);

  if (!record) {
    return (
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="CRM · Cliente 360°"
            subtitle="Cliente não encontrado (mock)."
            breadcrumbs={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "CRM", href: "/crm/carteira-clientes" },
              { label: "Cliente" }
            ]}
          />
        }
      >
        <div className="card-premium rounded-[18px] p-5 text-sm text-muted-foreground">Selecione um cliente na carteira.</div>
      </RegistryPageLayout>
    );
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Cliente 360°"
          subtitle="Visão completa para retenção, recompra e pós-venda."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Cliente 360°" }
          ]}
        />
      }
      statusCard={
        <div className="card-premium rounded-[20px] overflow-hidden">
          <div className="p-5">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0">
                <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                  {record.data.code} · {record.branchName ?? "—"}
                </div>
                <h2 className="mt-2 text-[1.55rem] font-bold tracking-tight text-foreground leading-tight truncate">
                  {record.data.name}
                </h2>
                <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-sm text-muted-foreground">
                  <span className="inline-flex items-center gap-2">
                    <Phone className="h-4 w-4" />
                    {formatPhoneBR(record.data.contact?.phone)}
                  </span>
                  <span className="inline-flex items-center gap-2">
                    <MessageCircle className="h-4 w-4" />
                    {record.data.contact?.email ?? "—"}
                  </span>
                  <span className="inline-flex items-center gap-2">
                    <Calendar className="h-4 w-4" />
                    Cliente desde {record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}
                  </span>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-end gap-2">
                <Button
                  variant="outline"
                  size="icon"
                  onClick={() => router.push("/crm/carteira-clientes")}
                  className="h-10 w-10 rounded-full"
                  aria-label="Voltar"
                >
                  <ArrowLeft className="h-4 w-4" />
                </Button>
                <Button variant="outline" onClick={() => router.push(`/cadastros/clientes/${id}`)}>
                  Abrir cadastro
                </Button>
              </div>
            </div>
          </div>
        </div>
      }
    >
      <RegistryTabs items={uiTabs} value={activeTab} onValueChange={setActiveTab} panels={panels as any} />
    </RegistryPageLayout>
  );
}
