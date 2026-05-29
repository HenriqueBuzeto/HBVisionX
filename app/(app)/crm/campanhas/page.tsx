"use client";

import { useEffect, useState, useMemo } from "react";
import { Button } from "@/components/ui/button";
import { CreateCampaignModal } from "./CreateCampaignModal";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { Plus, Send, Sparkles, DollarSign, RefreshCw, AlertCircle } from "lucide-react";

type CampaignStatus = "active" | "paused" | "finished";

type Campaign = {
  id: string;
  name: string;
  status: CampaignStatus;
  segmentLabel: string;
  channel: "whatsapp";
  createdAt: string;
  sent: number;
  responded: number;
  converted: number;
  revenue: number;
};

function statusLabel(s: CampaignStatus) {
  if (s === "active") return "Ativa";
  if (s === "paused") return "Pausada";
  return "Finalizada";
}

function statusTone(s: CampaignStatus) {
  if (s === "active") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (s === "paused") return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function percent(n: number) {
  return `${(n * 100).toFixed(1)}%`;
}

export default function CrmCampanhasPage() {
  const [selected, setSelected] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [isPreviewing, setIsPreviewing] = useState<string | null>(null);
  const [isStarting, setIsStarting] = useState<string | null>(null);
  const [campaigns, setCampaigns] = useState<Campaign[]>([]);

  // Fetch campaigns
  useEffect(() => {
    async function fetchCampaigns() {
      setIsLoading(true);
      setError(null);
      try {
        const response = await fetch("/api/crm/campaigns");
        if (!response.ok) {
          throw new Error("Erro ao carregar campanhas");
        }
        const data = await response.json();
        setCampaigns(data || []);
      } catch (error) {
        setError(error instanceof Error ? error.message : "Erro desconhecido");
        console.error("Erro ao carregar campanhas:", error);
      } finally {
        setIsLoading(false);
      }
    }

    fetchCampaigns();
  }, []);

  // Preview targets
  async function handlePreviewTargets(campaignId: string) {
    setIsPreviewing(campaignId);
    try {
      const response = await fetch(`/api/crm/campaigns/${campaignId}/preview-targets`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({})
      });

      if (!response.ok) {
        throw new Error("Erro ao preview targets");
      }

      const data = await response.json();
      console.log("Preview targets:", data);
      // Could open a modal with the preview results
    } catch (error) {
      console.error("Erro ao preview targets:", error);
      // Could add toast notification here
    } finally {
      setIsPreviewing(null);
    }
  }

  // Start campaign
  async function handleStartCampaign(campaignId: string) {
    setIsStarting(campaignId);
    try {
      const response = await fetch(`/api/crm/campaigns/${campaignId}/start`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({})
      });

      if (!response.ok) {
        throw new Error("Erro ao iniciar campanha");
      }

      // Refresh campaigns list
      const fetchResponse = await fetch("/api/crm/campaigns");
      if (fetchResponse.ok) {
        const data = await fetchResponse.json();
        setCampaigns(data || []);
      }
    } catch (error) {
      console.error("Erro ao iniciar campanha:", error);
      // Could add toast notification here
    } finally {
      setIsStarting(null);
    }
  }

  const kpis = useMemo<KpiItem[]>(() => {
    const active = campaigns.filter((c) => c.status === "active").length;
    const sent = campaigns.reduce((acc, c) => acc + c.sent, 0);
    const responded = campaigns.reduce((acc, c) => acc + c.responded, 0);
    const converted = campaigns.reduce((acc, c) => acc + c.converted, 0);
    const revenue = campaigns.reduce((acc, c) => acc + c.revenue, 0);
    const responseRate = sent > 0 ? responded / sent : 0;
    const conversionRate = sent > 0 ? converted / sent : 0;

    return [
      {
        id: "crm-camp-active",
        label: "Campanhas ativas",
        value: String(active),
        delta: active ? "+1" : "0",
        trend: active ? "up" : "neutral",
        tone: active ? "success" : undefined,
        comparisonLabel: "Total",
        comparisonValue: String(campaigns.length),
        sparkline: [2, 2, 3, 2, 3, 4, 4].map((v) => v + (active % 2))
      },
      {
        id: "crm-camp-sent",
        label: "Envios",
        value: String(sent),
        delta: "+3.2%",
        trend: "up",
        tone: "success",
        comparisonLabel: "Últimos 7 dias",
        comparisonValue: String(Math.max(0, Math.round(sent * 0.32))),
        sparkline: [18, 22, 20, 26, 24, 28, 30].map((v) => v + (sent % 3))
      },
      {
        id: "crm-camp-response",
        label: "Taxa de resposta",
        value: percent(responseRate),
        delta: responded ? "+1.0%" : "0%",
        trend: responded ? "up" : "neutral",
        tone: responded ? "success" : undefined,
        comparisonLabel: "Respostas",
        comparisonValue: String(responded),
        sparkline: [10, 11, 14, 13, 15, 16, 18].map((v) => v + (responded % 2))
      },
      {
        id: "crm-camp-conv",
        label: "Conversão",
        value: percent(conversionRate),
        delta: converted ? "+0.6%" : "0%",
        trend: converted ? "up" : "neutral",
        tone: converted ? "success" : undefined,
        comparisonLabel: "Conversões",
        comparisonValue: String(converted),
        sparkline: [2, 2, 3, 2, 3, 3, 4].map((v) => v + (converted % 2))
      },
      {
        id: "crm-camp-revenue",
        label: "Receita gerada",
        value: `R$ ${(revenue / 1000).toFixed(1)}k`,
        delta: revenue ? "+18.2%" : "0%",
        trend: revenue ? "up" : "neutral",
        tone: revenue ? "success" : undefined,
        comparisonLabel: "ROI",
        comparisonValue: "4.2x",
        sparkline: [10, 12, 14, 16, 18, 20, 22]
      }
    ];
  }, [campaigns]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Campanhas"
          subtitle="Campanhas manuais e automáticas com métricas, segmentação e histórico."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Campanhas" }
          ]}
          actions={
            <Button onClick={() => setIsModalOpen(true)}>
              <Plus className="h-4 w-4 mr-2" />
              Nova campanha
            </Button>
          }
        />
      }
    >
      <div className="space-y-4">
        {/* Error state */}
        {error && (
          <section className="rounded-xl border border-red-200 dark:border-red-900/30 bg-red-50 dark:bg-red-900/10 p-4">
            <div className="flex items-center gap-2">
              <AlertCircle className="h-4 w-4 text-red-600 dark:text-red-400" />
              <p className="text-sm text-red-700 dark:text-red-300">{error}</p>
              <Button size="sm" variant="outline" className="ml-auto" onClick={() => window.location.reload()}>
                Tentar novamente
              </Button>
            </div>
          </section>
        )}

        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(249,115,22,0.10),transparent_55%)]" />
          <div className="relative p-4 md:p-5">
            {isLoading ? (
              <div className="flex items-center justify-center py-8">
                <RefreshCw className="h-8 w-8 text-muted-foreground animate-spin" />
              </div>
            ) : (
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
                {kpis.map((item, index) => (
                  <KpiCard key={item.id} item={item} index={index} compact />
                ))}
              </div>
            )}
          </div>
        </section>

        <section className="grid gap-3 lg:grid-cols-3">
          {isLoading ? (
            <div className="col-span-3 flex items-center justify-center py-12">
              <RefreshCw className="h-8 w-8 text-muted-foreground animate-spin" />
            </div>
          ) : campaigns.length === 0 ? (
            <div className="col-span-3 flex flex-col items-center justify-center py-12 text-center">
              <Send className="h-12 w-12 text-muted-foreground/50 mb-3" />
              <p className="text-sm text-muted-foreground">Nenhuma campanha encontrada</p>
              <Button size="sm" className="mt-3" onClick={() => setSelected("new")}>
                <Plus className="h-4 w-4 mr-2" />
                Criar primeira campanha
              </Button>
            </div>
          ) : (
            campaigns.map((c) => {
              const responseRate = c.sent > 0 ? c.responded / c.sent : 0;
              const conversionRate = c.sent > 0 ? c.converted / c.sent : 0;
              return (
                <div
                  key={c.id}
                  onClick={() => setSelected(selected === c.id ? null : c.id)}
                  className={cn(
                    "group relative flex flex-col gap-4 rounded-2xl border border-black/[0.08] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-5 transition-all hover:bg-white/80 dark:hover:bg-white/[0.04] cursor-pointer",
                    selected === c.id && "ring-2 ring-primary/25"
                  )}
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                        WhatsApp · {new Date(c.createdAt).toLocaleDateString("pt-BR")}
                      </div>
                      <div className="mt-2 text-[1.05rem] font-semibold tracking-tight text-foreground truncate">
                        {c.name}
                      </div>
                      <div className="mt-2 text-sm text-muted-foreground/85">{c.segmentLabel}</div>
                    </div>

                    <Badge className={cn("h-6", statusTone(c.status))}>{statusLabel(c.status)}</Badge>
                  </div>

                  <div className="mt-4 grid grid-cols-4 gap-3">
                    <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3">
                      <div className="text-xs text-muted-foreground">Envios</div>
                      <div className="mt-1 font-semibold text-foreground tabular-nums">{c.sent}</div>
                    </div>
                    <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3">
                      <div className="text-xs text-muted-foreground">Resposta</div>
                      <div className="mt-1 font-semibold text-foreground tabular-nums">{percent(responseRate)}</div>
                    </div>
                    <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3">
                      <div className="text-xs text-muted-foreground">Conversão</div>
                      <div className="mt-1 font-semibold text-foreground tabular-nums">{percent(conversionRate)}</div>
                    </div>
                    <div className="rounded-2xl border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-br from-emerald-500/10 to-emerald-500/5 dark:from-emerald-500/20 dark:to-emerald-500/10 p-3">
                      <div className="text-xs text-muted-foreground">Receita</div>
                      <div className="mt-1 flex items-center gap-1">
                        <DollarSign className="h-3 w-3 text-emerald-600 dark:text-emerald-400" />
                        <span className="font-semibold text-foreground tabular-nums">{(c.revenue / 1000).toFixed(1)}k</span>
                      </div>
                    </div>
                  </div>

                  <div className="mt-4 flex flex-wrap items-center justify-between gap-2">
                    <div className="inline-flex items-center gap-2 text-xs text-muted-foreground">
                      <Send className="h-3.5 w-3.5" />
                      Templates e logs (mock)
                    </div>
                    <div className="flex items-center gap-2">
                      <Button 
                        variant="outline" 
                        size="sm" 
                        disabled={isPreviewing === c.id}
                        onClick={(e) => {
                          e.stopPropagation();
                          handlePreviewTargets(c.id);
                        }}
                      >
                        {isPreviewing === c.id ? <RefreshCw className="h-4 w-4 mr-2 animate-spin" /> : null}
                        Detalhes
                      </Button>
                      <Button 
                        size="sm" 
                        disabled={isStarting === c.id}
                        onClick={(e) => {
                          e.stopPropagation();
                          handleStartCampaign(c.id);
                        }}
                      >
                        {isStarting === c.id ? <RefreshCw className="h-4 w-4 mr-2 animate-spin" /> : <Sparkles className="h-4 w-4" />}
                        {isStarting === c.id ? "Iniciando..." : "Disparar"}
                      </Button>
                    </div>
                  </div>
                </div>
              );
            })
          )}
        </section>
      </div>
      
      <CreateCampaignModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onCreate={async (data) => {
          try {
            const response = await fetch("/api/crm/campaigns", {
              method: "POST",
              headers: {
                "Content-Type": "application/json"
              },
              body: JSON.stringify(data)
            });

            if (!response.ok) {
              throw new Error("Erro ao criar campanha");
            }

            // Refresh campaigns list
            const fetchResponse = await fetch("/api/crm/campaigns");
            if (fetchResponse.ok) {
              const data = await fetchResponse.json();
              setCampaigns(data || []);
            }
          } catch (error) {
            console.error("Erro ao criar campanha:", error);
          }
        }}
      />
    </RegistryPageLayout>
  );
}
