"use client";

import { useMemo, useState, useEffect } from "react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { Plus, Play, Pause, Users, MessageSquare, Clock, ArrowRight, CheckCircle, AlertCircle, Workflow, Sparkles, RefreshCw } from "lucide-react";

type PlaybookStatus = "active" | "paused" | "draft";
type StepType = "message" | "delay" | "condition" | "human_handoff";
type StepStatus = "pending" | "sent" | "delivered" | "read" | "responded" | "failed";

type PlaybookStep = {
  id: string;
  order: number;
  dayOffset: number;
  type: StepType;
  name: string;
  description: string;
  channel: "whatsapp" | "email" | "sms";
  useNba: boolean;
  customerCount: number;
  status: StepStatus;
};

type Playbook = {
  id: string;
  name: string;
  description: string;
  status: PlaybookStatus;
  triggerCondition: string;
  totalEnrolled: number;
  activeEnrolled: number;
  completedEnrolled: number;
  conversionRate: number;
  steps: PlaybookStep[];
  createdAt: string;
};

function statusLabel(s: PlaybookStatus) {
  if (s === "active") return "Ativo";
  if (s === "paused") return "Pausado";
  return "Rascunho";
}

function statusTone(s: PlaybookStatus) {
  if (s === "active") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (s === "paused") return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function stepTypeIcon(type: StepType) {
  switch (type) {
    case "message":
      return <MessageSquare className="h-4 w-4" />;
    case "delay":
      return <Clock className="h-4 w-4" />;
    case "condition":
      return <AlertCircle className="h-4 w-4" />;
    case "human_handoff":
      return <Users className="h-4 w-4" />;
  }
}

function stepStatusTone(status: StepStatus) {
  switch (status) {
    case "pending":
      return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
    case "sent":
      return "bg-blue-500/15 text-blue-700 dark:text-blue-300";
    case "delivered":
      return "bg-cyan-500/15 text-cyan-700 dark:text-cyan-300";
    case "read":
      return "bg-purple-500/15 text-purple-700 dark:text-purple-300";
    case "responded":
      return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
    case "failed":
      return "bg-red-500/15 text-red-700 dark:text-red-300";
  }
}

export default function CrmPlaybooksPage() {
  const [selectedPlaybook, setSelectedPlaybook] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isCreating, setIsCreating] = useState(false);
  const [isEnrolling, setIsEnrolling] = useState<string | null>(null);

  const [playbooks, setPlaybooks] = useState<Playbook[]>([]);

  // Fetch playbooks
  useEffect(() => {
    async function fetchPlaybooks() {
      setIsLoading(true);
      setError(null);
      try {
        const response = await fetch("/api/crm/playbooks");
        if (!response.ok) {
          throw new Error("Erro ao carregar playbooks");
        }
        const data = await response.json();
        setPlaybooks(data || []);
      } catch (error) {
        setError(error instanceof Error ? error.message : "Erro desconhecido");
        console.error("Erro ao carregar playbooks:", error);
      } finally {
        setIsLoading(false);
      }
    }

    fetchPlaybooks();
  }, []);

  // Create playbook
  async function handleCreatePlaybook() {
    setIsCreating(true);
    try {
      const response = await fetch("/api/crm/playbooks", {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          name: "Novo playbook",
          description: "",
          triggerCondition: "",
          steps: []
        })
      });

      if (!response.ok) {
        throw new Error("Erro ao criar playbook");
      }

      // Refresh playbooks list
      const fetchResponse = await fetch("/api/crm/playbooks");
      if (fetchResponse.ok) {
        const data = await fetchResponse.json();
        setPlaybooks(data || []);
      }
    } catch (error) {
      console.error("Erro ao criar playbook:", error);
      // Could add toast notification here
    } finally {
      setIsCreating(false);
    }
  }

  const kpis = useMemo<KpiItem[]>(() => {
    const active = playbooks.filter((p) => p.status === "active").length;
    const totalEnrolled = playbooks.reduce((acc, p) => acc + p.totalEnrolled, 0);
    const activeEnrolled = playbooks.reduce((acc, p) => acc + p.activeEnrolled, 0);
    const completedEnrolled = playbooks.reduce((acc, p) => acc + p.completedEnrolled, 0);
    const avgConversion = playbooks.filter((p) => p.conversionRate > 0).length > 0
      ? playbooks.filter((p) => p.conversionRate > 0).reduce((acc, p) => acc + p.conversionRate, 0) /
        playbooks.filter((p) => p.conversionRate > 0).length
      : 0;

    return [
      {
        id: "crm-pb-active",
        label: "Playbooks ativos",
        value: String(active),
        delta: active ? "+1" : "0",
        trend: active ? "up" : "neutral",
        tone: active ? "success" : undefined,
        comparisonLabel: "Total",
        comparisonValue: String(playbooks.length),
        sparkline: [2, 2, 3, 3, 3, 3, 4]
      },
      {
        id: "crm-pb-enrolled",
        label: "Total inscritos",
        value: String(totalEnrolled),
        delta: "+45",
        trend: "up",
        tone: "success",
        comparisonLabel: "Ativos",
        comparisonValue: String(activeEnrolled),
        sparkline: [100, 120, 140, 160, 180, 200, 220]
      },
      {
        id: "crm-pb-completed",
        label: "Concluídos",
        value: String(completedEnrolled),
        delta: "+28",
        trend: "up",
        tone: "success",
        comparisonLabel: "Em andamento",
        comparisonValue: String(activeEnrolled),
        sparkline: [50, 60, 70, 80, 90, 100, 110]
      },
      {
        id: "crm-pb-conversion",
        label: "Taxa de conversão",
        value: `${avgConversion.toFixed(1)}%`,
        delta: "+2.3%",
        trend: "up",
        tone: "success",
        comparisonLabel: "Média",
        comparisonValue: "16.8%",
        sparkline: [14, 15, 16, 17, 17, 18, 18]
      },
      {
        id: "crm-pb-steps",
        label: "Steps ativos",
        value: "24",
        delta: "+3",
        trend: "up",
        tone: "success",
        comparisonLabel: "Total",
        comparisonValue: "36",
        sparkline: [18, 20, 22, 23, 24, 25, 26]
      }
    ];
  }, [playbooks]);

  const selectedPlaybookData = playbooks.find((p) => p.id === selectedPlaybook);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Playbooks"
          subtitle="Sequências automatizadas de engajamento com fluxo visual e métricas por etapa."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Playbooks" }
          ]}
          actions={
            <Button onClick={handleCreatePlaybook} disabled={isCreating}>
              {isCreating ? <RefreshCw className="h-4 w-4 mr-2 animate-spin" /> : <Plus className="h-4 w-4 mr-2" />}
              Novo playbook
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

        {/* KPIs */}
        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(168,85,247,0.10),transparent_55%)]" />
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

        {/* Playbooks list */}
        <div className="grid gap-4 lg:grid-cols-2">
          {/* Left column - Playbooks list */}
          <div className="space-y-3">
            <h3 className="text-sm font-semibold text-foreground">Playbooks</h3>
            <div className="space-y-2">
              {isLoading ? (
                <div className="flex items-center justify-center py-8">
                  <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
                </div>
              ) : playbooks.length === 0 ? (
                <div className="flex flex-col items-center justify-center py-8 text-center">
                  <Workflow className="h-8 w-8 text-muted-foreground/50 mb-2" />
                  <p className="text-sm text-muted-foreground">Nenhum playbook encontrado</p>
                </div>
              ) : (
                playbooks.map((playbook) => (
                  <button
                    key={playbook.id}
                    type="button"
                    onClick={() => setSelectedPlaybook(playbook.id)}
                    className={cn(
                      "w-full rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4 text-left transition-all duration-200 ease-out hover:-translate-y-px hover:shadow-sm",
                      selectedPlaybook === playbook.id && "ring-2 ring-primary/25 shadow-sm"
                    )}
                  >
                    <div className="flex items-start justify-between gap-3 mb-3">
                      <div className="min-w-0 flex-1">
                        <div className="flex items-center gap-2 mb-1">
                          <Workflow className="h-4 w-4 text-primary" />
                          <span className="font-semibold text-sm text-foreground">{playbook.name}</span>
                        </div>
                        <div className="text-xs text-muted-foreground line-clamp-2">
                          {playbook.description}
                        </div>
                      </div>
                      <Badge className={cn("h-5 px-1.5 text-xs", statusTone(playbook.status))}>
                        {statusLabel(playbook.status)}
                      </Badge>
                    </div>

                    <div className="flex items-center gap-4 text-xs text-muted-foreground mb-2">
                      <div className="flex items-center gap-1">
                        <Users className="h-3 w-3" />
                        {playbook.totalEnrolled} inscritos
                      </div>
                      <div className="flex items-center gap-1">
                        <CheckCircle className="h-3 w-3 text-emerald-500" />
                        {playbook.completedEnrolled} concluídos
                      </div>
                      <div className="flex items-center gap-1">
                        <Clock className="h-3 w-3" />
                        {playbook.activeEnrolled} ativos
                      </div>
                    </div>

                    <div className="flex items-center justify-between">
                      <div className="text-xs text-muted-foreground">
                        Trigger: {playbook.triggerCondition}
                      </div>
                      <Badge variant="outline" className="text-xs">
                        {playbook.conversionRate.toFixed(1)}% conversão
                      </Badge>
                    </div>
                  </button>
                ))
              )}
            </div>
          </div>

          {/* Right column - Visual flow */}
          <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5">
            {selectedPlaybookData ? (
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <h3 className="text-sm font-semibold text-foreground flex items-center gap-2">
                      <Workflow className="h-4 w-4 text-primary" />
                      {selectedPlaybookData.name}
                    </h3>
                    <p className="text-xs text-muted-foreground mt-1">
                      {selectedPlaybookData.description}
                    </p>
                  </div>
                  <div className="flex gap-2">
                    {selectedPlaybookData.status === "active" ? (
                      <Button size="sm" variant="outline">
                        <Pause className="h-4 w-4" />
                      </Button>
                    ) : (
                      <Button size="sm">
                        <Play className="h-4 w-4" />
                      </Button>
                    )}
                    <Button size="sm" variant="outline">
                      Editar
                    </Button>
                  </div>
                </div>

                {/* Funnel visualization */}
                <div className="space-y-2">
                  {selectedPlaybookData.steps.map((step, index) => (
                    <div key={step.id} className="relative">
                      <div
                        className={cn(
                          "rounded-lg border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3 transition-all",
                          index < selectedPlaybookData.steps.length - 1 && "mb-2"
                        )}
                      >
                        <div className="flex items-start justify-between gap-3">
                          <div className="flex items-start gap-3 flex-1">
                            <div
                              className={cn(
                                "flex h-8 w-8 items-center justify-center rounded-full text-white text-xs font-semibold",
                                step.type === "message" && "bg-blue-500",
                                step.type === "delay" && "bg-amber-500",
                                step.type === "condition" && "bg-purple-500",
                                step.type === "human_handoff" && "bg-emerald-500"
                              )}
                            >
                              {step.order}
                            </div>
                            <div className="flex-1 min-w-0">
                              <div className="flex items-center gap-2 mb-1">
                                {stepTypeIcon(step.type)}
                                <span className="font-medium text-sm text-foreground">{step.name}</span>
                                {step.useNba && (
                                  <Badge className="h-4 px-1.5 text-xs bg-primary/10 text-primary">
                                    <Sparkles className="h-3 w-3 mr-1" />
                                    NBA
                                  </Badge>
                                )}
                              </div>
                              <div className="text-xs text-muted-foreground">{step.description}</div>
                              <div className="flex items-center gap-3 mt-2 text-xs text-muted-foreground">
                                <span className="flex items-center gap-1">
                                  <Clock className="h-3 w-3" />
                                  Dia {step.dayOffset}
                                </span>
                                <span className="flex items-center gap-1">
                                  <Users className="h-3 w-3" />
                                  {step.customerCount} clientes
                                </span>
                              </div>
                            </div>
                          </div>
                          <Badge className={cn("h-5 px-1.5 text-xs", stepStatusTone(step.status))}>
                            {step.status}
                          </Badge>
                        </div>
                      </div>

                      {/* Arrow between steps */}
                      {index < selectedPlaybookData.steps.length - 1 && (
                        <div className="flex justify-center py-1">
                          <ArrowRight className="h-4 w-4 text-muted-foreground/50" />
                        </div>
                      )}
                    </div>
                  ))}
                </div>

                {/* Summary */}
                <div className="grid grid-cols-3 gap-2 mt-4 pt-4 border-t border-black/[0.05] dark:border-white/[0.06]">
                  <div className="text-center">
                    <div className="text-lg font-semibold text-foreground">
                      {selectedPlaybookData.totalEnrolled}
                    </div>
                    <div className="text-xs text-muted-foreground">Inscritos</div>
                  </div>
                  <div className="text-center">
                    <div className="text-lg font-semibold text-foreground">
                      {selectedPlaybookData.activeEnrolled}
                    </div>
                    <div className="text-xs text-muted-foreground">Ativos</div>
                  </div>
                  <div className="text-center">
                    <div className="text-lg font-semibold text-foreground">
                      {selectedPlaybookData.completedEnrolled}
                    </div>
                    <div className="text-xs text-muted-foreground">Concluídos</div>
                  </div>
                </div>
              </div>
            ) : (
              <div className="flex h-[400px] items-center justify-center">
                <div className="text-center">
                  <Workflow className="mx-auto h-12 w-12 text-muted-foreground/50" />
                  <p className="mt-2 text-sm text-muted-foreground">
                    Selecione um playbook para ver o fluxo visual
                  </p>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </RegistryPageLayout>
  );
}
