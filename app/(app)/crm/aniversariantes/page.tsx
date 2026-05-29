"use client";

import { useEffect, useMemo, useState } from "react";
import { toast } from "sonner";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

import { WhatsAppService } from "@/features/crm/whatsapp/service";

import { Cake, CheckCircle2, MessageCircle, Send } from "lucide-react";

function formatPhoneBR(value?: string) {
  if (!value) return "—";
  const digits = value.replace(/\D/g, "");
  if (digits.length === 11) return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`;
  if (digits.length === 10) return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  return value;
}

export default function CrmAniversariantesPage() {
  const [sentIds, setSentIds] = useState<Record<string, boolean>>({});
  const [sendingId, setSendingId] = useState<string | null>(null);
  const [items, setItems] = useState<Array<{ id: string; name: string; code?: string; birthDate?: string; phone?: string }>>([]);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      try {
        const url = new URL("/api/crm/birthdays", window.location.origin);
        url.searchParams.set("month", String(new Date().getMonth() + 1));
        const res = await fetch(url.toString());
        if (!res.ok) throw new Error("Falha ao carregar aniversariantes");
        const payload = (await res.json()) as any;
        const raw = payload?.items ?? payload?.Items ?? [];
        const normalized = (raw as any[]).map((x) => ({
          id: String(x.id),
          name: x.name ?? "",
          code: x.code ?? undefined,
          birthDate: x.birthDate ?? undefined,
          phone: x.phone ?? undefined
        }));
        if (!cancelled) setItems(normalized);
      } catch {
        if (!cancelled) setItems([]);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, []);

  const stats = useMemo(() => {
    const total = items.length;
    const sent = items.filter((i) => !!sentIds[i.id]).length;
    const pending = Math.max(0, total - sent);
    const withPhone = items.filter((i) => !!i.phone).length;
    return { total, sent, pending, withPhone };
  }, [items, sentIds]);

  const kpis = useMemo<KpiItem[]>(
    () => [
      {
        id: "crm-bday-total",
        label: "Aniversariantes",
        value: String(stats.total),
        delta: stats.total ? "+0%" : "0%",
        trend: "neutral",
        comparisonLabel: "Mês",
        comparisonValue: new Date().toLocaleString("pt-BR", { month: "long" }),
        sparkline: []
      },
      {
        id: "crm-bday-pending",
        label: "Não enviados",
        value: String(stats.pending),
        delta: stats.pending ? "+" + Math.min(3, stats.pending) : "0",
        trend: stats.pending ? "up" : "neutral",
        tone: stats.pending ? "warning" : "success",
        comparisonLabel: "Hoje",
        comparisonValue: String(Math.max(0, Math.round(stats.pending * 0.4))),
        sparkline: []
      },
      {
        id: "crm-bday-sent",
        label: "Enviados",
        value: String(stats.sent),
        delta: stats.sent ? "+" + Math.min(6, stats.sent) : "0",
        trend: stats.sent ? "up" : "neutral",
        tone: stats.sent ? "success" : undefined,
        comparisonLabel: "Semana",
        comparisonValue: String(Math.max(0, Math.round(stats.sent * 0.7))),
        sparkline: []
      },
      {
        id: "crm-bday-phone",
        label: "Com WhatsApp",
        value: String(stats.withPhone),
        delta: stats.withPhone ? "+0" : "0",
        trend: "neutral",
        comparisonLabel: "Cobertura",
        comparisonValue: stats.total ? `${Math.round((stats.withPhone / stats.total) * 100)}%` : "—",
        sparkline: []
      },
      {
        id: "crm-bday-benefit",
        label: "Benefício",
        value: "Cupom",
        delta: "→",
        trend: "neutral",
        comparisonLabel: "Oferta",
        comparisonValue: "10% em armações",
        sparkline: []
      }
    ],
    [stats.pending, stats.sent, stats.total, stats.withPhone]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Aniversariantes"
          subtitle="Envio rápido de parabéns com WhatsApp e controle de enviado/não enviado."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Aniversariantes" }
          ]}
          actions={
            <Button
              variant="outline"
              onClick={async () => {
                const pending = items.filter((i) => !sentIds[i.id] && i.phone);
                if (!pending.length) {
                  toast("Nada para enviar", { description: "Nenhum aniversariante pendente com telefone." });
                  return;
                }

                setSendingId("bulk");
                try {
                  const svc = new WhatsAppService();
                  for (const i of pending.slice(0, 5)) {
                    await svc.send({
                      customerId: i.id,
                      to: i.phone!,
                      body: `Olá ${i.name}, feliz aniversário! 🎉\n\nTemos um presente especial: 10% em armações este mês.`,
                      templateName: "birthday"
                    });
                    setSentIds((s) => ({ ...s, [i.id]: true }));
                  }
                  toast.success("Mensagens enviadas (mock)", { description: "Disparo em lote limitado (demo)." });
                } catch (e: any) {
                  toast.error("Falha ao enviar", { description: e?.message ?? "Erro inesperado" });
                } finally {
                  setSendingId(null);
                }
              }}
              disabled={sendingId === "bulk"}
            >
              <Send className="h-4 w-4" />
              Enviar pendentes
            </Button>
          }
        />
      }
    >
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

        <section className="grid gap-3 lg:grid-cols-2">
          {items.map((i) => {
            const sent = !!sentIds[i.id];
            const hasPhone = !!i.phone;
            return (
              <div key={i.id} className={cn("card-premium rounded-[18px] p-5", sent && "opacity-80")}>
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                      {i.code ?? i.id} · {i.birthDate ? new Date(i.birthDate).toLocaleDateString("pt-BR") : "—"}
                    </div>
                    <div className="mt-2 text-[1.05rem] font-semibold tracking-tight text-foreground truncate">{i.name}</div>
                    <div className="mt-2 text-sm text-muted-foreground/85">WhatsApp: {formatPhoneBR(i.phone)}</div>
                  </div>

                  <div className="flex flex-col items-end gap-2">
                    <Badge className={cn("h-6", sent ? "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300" : "bg-amber-500/15 text-amber-700 dark:text-amber-300")}>
                      {sent ? "Enviado" : "Pendente"}
                    </Badge>
                    <div className="grid place-items-center rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.04] p-2">
                      <Cake className="h-4 w-4 text-muted-foreground/80" />
                    </div>
                  </div>
                </div>

                <div className="mt-4 flex flex-wrap items-center justify-between gap-2">
                  <div className="inline-flex items-center gap-2 text-xs text-muted-foreground">
                    <MessageCircle className="h-3.5 w-3.5" />
                    Modelo: birthday · Cupom: 10%
                  </div>
                  <div className="flex items-center gap-2">
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => setSentIds((s) => ({ ...s, [i.id]: false }))}
                      disabled={!sent}
                    >
                      <CheckCircle2 className="h-4 w-4" />
                      Reabrir
                    </Button>
                    <Button
                      size="sm"
                      onClick={async () => {
                        if (!hasPhone) {
                          toast.error("Cliente sem telefone");
                          return;
                        }
                        setSendingId(i.id);
                        try {
                          const svc = new WhatsAppService();
                          await svc.send({
                            customerId: i.id,
                            to: i.phone!,
                            body: `Olá ${i.name}, feliz aniversário! 🎉\n\nTemos um presente especial: 10% em armações este mês.`,
                            templateName: "birthday"
                          });
                          setSentIds((s) => ({ ...s, [i.id]: true }));
                          toast.success("Mensagem enviada (mock)");
                        } catch (e: any) {
                          toast.error("Falha ao enviar", { description: e?.message ?? "Erro inesperado" });
                        } finally {
                          setSendingId(null);
                        }
                      }}
                      disabled={sendingId === i.id || sent}
                    >
                      <Send className="h-4 w-4" />
                      {sent ? "Enviado" : sendingId === i.id ? "Enviando..." : "Enviar"}
                    </Button>
                  </div>
                </div>
              </div>
            );
          })}
          {!items.length ? (
            <div className="rounded-[16px] border border-dashed border-border/60 bg-card/40 p-8 text-center text-sm text-muted-foreground lg:col-span-2">
              Nenhum aniversariante encontrado para o mês.
            </div>
          ) : null}
        </section>
      </div>
    </RegistryPageLayout>
  );
}
