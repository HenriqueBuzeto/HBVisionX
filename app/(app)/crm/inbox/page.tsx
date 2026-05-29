"use client";

import { useMemo, useState, useEffect } from "react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { Send, MessageSquare, TrendingUp, AlertTriangle, CheckCircle, Clock, Sparkles, User, Phone, RefreshCw, AlertCircle } from "lucide-react";

type ConversationStatus = "open" | "pending" | "closed";
type MessageDirection = "inbound" | "outbound";
type MessageSource = "customer" | "system" | "agent";

type Conversation = {
  id: string;
  customerId: string;
  customerName: string;
  customerPhone: string;
  channel: "whatsapp";
  status: ConversationStatus;
  lastMessageAt: string;
  lastMessage: string;
  messageCount: number;
  priority: "urgent" | "high" | "normal";
  unreadCount: number;
};

type Message = {
  id: string;
  direction: MessageDirection;
  content: string;
  sentAt: string;
  source: MessageSource;
};

type ConversationIntelligence = {
  score: number;
  nextBestAction: string;
  nextActionType: string;
  conversionProbability: "high" | "medium" | "low";
  riskLevel: "high" | "medium" | "low";
};

function statusLabel(s: ConversationStatus) {
  if (s === "open") return "Aberta";
  if (s === "pending") return "Pendente";
  return "Fechada";
}

function statusTone(s: ConversationStatus) {
  if (s === "open") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (s === "pending") return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function priorityTone(p: "urgent" | "high" | "normal") {
  if (p === "urgent") return "bg-red-500/15 text-red-700 dark:text-red-300";
  if (p === "high") return "bg-orange-500/15 text-orange-700 dark:text-orange-300";
  return "bg-slate-500/12 text-slate-700 dark:text-slate-300";
}

function timeAgo(date: string): string {
  const seconds = Math.floor((new Date().getTime() - new Date(date).getTime()) / 1000);
  if (seconds < 60) return "agora mesmo";
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes}m atrás`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours}h atrás`;
  const days = Math.floor(hours / 24);
  return `${days}d atrás`;
}

export default function CrmInboxPage() {
  const [selectedConversation, setSelectedConversation] = useState<string | null>(null);
  const [messageInput, setMessageInput] = useState("");
  const [isLoadingConversations, setIsLoadingConversations] = useState(true);
  const [isLoadingConversation, setIsLoadingConversation] = useState(false);
  const [isSending, setIsSending] = useState(false);
  const [conversationsError, setConversationsError] = useState<string | null>(null);
  const [conversationError, setConversationError] = useState<string | null>(null);

  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [messages, setMessages] = useState<Message[]>([]);
  const [intelligence, setIntelligence] = useState<ConversationIntelligence | null>(null);

  // Fetch conversations list
  useEffect(() => {
    async function fetchConversations() {
      setIsLoadingConversations(true);
      setConversationsError(null);
      try {
        const response = await fetch("/api/crm/inbox");
        if (!response.ok) {
          throw new Error("Erro ao carregar conversas");
        }
        const data = await response.json();
        setConversations(data);
      } catch (error) {
        setConversationsError(error instanceof Error ? error.message : "Erro desconhecido");
        console.error("Erro ao carregar conversas:", error);
      } finally {
        setIsLoadingConversations(false);
      }
    }

    fetchConversations();
  }, []);

  // Fetch conversation details when selected
  useEffect(() => {
    if (!selectedConversation) return;

    async function fetchConversationDetails() {
      setIsLoadingConversation(true);
      setConversationError(null);
      try {
        const response = await fetch(`/api/crm/inbox/${selectedConversation}`);
        if (!response.ok) {
          throw new Error("Erro ao carregar conversa");
        }
        const data = await response.json();
        setMessages(data.messages || []);
        setIntelligence(data.intelligence || null);
      } catch (error) {
        setConversationError(error instanceof Error ? error.message : "Erro desconhecido");
        console.error("Erro ao carregar conversa:", error);
      } finally {
        setIsLoadingConversation(false);
      }
    }

    fetchConversationDetails();
  }, [selectedConversation]);

  // Send message
  async function handleSendMessage() {
    if (!messageInput.trim() || !selectedConversation) return;

    setIsSending(true);
    try {
      const response = await fetch("/api/crm/send-message", {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          phoneNumber: conversations.find(c => c.id === selectedConversation)?.customerPhone || "",
          message: messageInput
        })
      });

      if (!response.ok) {
        throw new Error("Erro ao enviar mensagem");
      }

      // Add message to local state
      const newMessage: Message = {
        id: `msg_${Date.now()}`,
        direction: "outbound",
        content: messageInput,
        sentAt: new Date().toISOString(),
        source: "agent"
      };
      setMessages(prev => [...prev, newMessage]);
      setMessageInput("");
    } catch (error) {
      console.error("Erro ao enviar mensagem:", error);
      // Could add toast notification here
    } finally {
      setIsSending(false);
    }
  }

  const kpis = useMemo<KpiItem[]>(() => {
    const open = conversations.filter((c) => c.status === "open").length;
    const pending = conversations.filter((c) => c.status === "pending").length;
    const unread = conversations.reduce((acc, c) => acc + c.unreadCount, 0);
    const urgent = conversations.filter((c) => c.priority === "urgent").length;

    return [
      {
        id: "crm-inbox-open",
        label: "Conversas abertas",
        value: String(open),
        delta: open ? "+2" : "0",
        trend: open ? "up" : "neutral",
        tone: open ? "success" : undefined,
        comparisonLabel: "Total",
        comparisonValue: String(conversations.length),
        sparkline: [3, 4, 5, 4, 6, 5, 7]
      },
      {
        id: "crm-inbox-unread",
        label: "Não lidas",
        value: String(unread),
        delta: unread ? "+1" : "0",
        trend: unread ? "up" : "neutral",
        tone: unread ? "warning" : undefined,
        comparisonLabel: "Mensagens",
        comparisonValue: String(unread * 3),
        sparkline: [2, 3, 4, 3, 5, 4, 6]
      },
      {
        id: "crm-inbox-pending",
        label: "Pendentes",
        value: String(pending),
        delta: pending ? "+1" : "0",
        trend: pending ? "up" : "neutral",
        tone: pending ? "warning" : undefined,
        comparisonLabel: "Aguardando resposta",
        comparisonValue: String(pending + 2),
        sparkline: [1, 2, 2, 3, 2, 3, 4]
      },
      {
        id: "crm-inbox-urgent",
        label: "Urgentes",
        value: String(urgent),
        delta: urgent ? "+1" : "0",
        trend: urgent ? "up" : "neutral",
        tone: urgent ? "danger" : undefined,
        comparisonLabel: "Alta prioridade",
        comparisonValue: String(urgent + 1),
        sparkline: [0, 1, 1, 2, 1, 2, 2]
      },
      {
        id: "crm-inbox-response",
        label: "Tempo resposta",
        value: "12m",
        delta: "-3m",
        trend: "up",
        tone: "success",
        comparisonLabel: "Média",
        comparisonValue: "15m",
        sparkline: [20, 18, 16, 15, 14, 13, 12]
      }
    ];
  }, [conversations]);

  const selectedConversationData = conversations.find((c) => c.id === selectedConversation);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Inbox"
          subtitle="Central de atendimento unificado com inteligência e automação."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Inbox" }
          ]}
          actions={
            <Button>
              <MessageSquare className="h-4 w-4" />
              Nova conversa
            </Button>
          }
        />
      }
    >
      <div className="space-y-4">
        {/* KPIs */}
        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(59,130,246,0.10),transparent_55%)]" />
          <div className="relative p-4 md:p-5">
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {kpis.map((item, index) => (
                <KpiCard key={item.id} item={item} index={index} compact />
              ))}
            </div>
          </div>
        </section>

        {/* 3-column layout */}
        <div className="grid gap-4 lg:grid-cols-12">
          {/* Left column - Conversations list */}
          <div className="lg:col-span-4 space-y-2">
            <div className="flex items-center justify-between px-2">
              <h3 className="text-sm font-semibold text-foreground">Conversas</h3>
              <Badge variant="outline" className="text-xs">
                {conversations.length}
              </Badge>
            </div>
            <div className="space-y-2 max-h-[600px] overflow-y-auto">
              {isLoadingConversations ? (
                <div className="flex items-center justify-center py-8">
                  <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
                </div>
              ) : conversationsError ? (
                <div className="flex flex-col items-center justify-center py-8 text-center">
                  <AlertCircle className="h-8 w-8 text-red-500 mb-2" />
                  <p className="text-sm text-muted-foreground">{conversationsError}</p>
                  <Button
                    size="sm"
                    variant="outline"
                    className="mt-2"
                    onClick={() => window.location.reload()}
                  >
                    Tentar novamente
                  </Button>
                </div>
              ) : conversations.length === 0 ? (
                <div className="flex flex-col items-center justify-center py-8 text-center">
                  <MessageSquare className="h-8 w-8 text-muted-foreground/50 mb-2" />
                  <p className="text-sm text-muted-foreground">Nenhuma conversa encontrada</p>
                </div>
              ) : (
                conversations.map((conv) => (
                  <button
                    key={conv.id}
                    type="button"
                    onClick={() => setSelectedConversation(conv.id)}
                    className={cn(
                      "w-full rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-3 text-left transition-all duration-200 ease-out hover:-translate-y-px hover:shadow-sm",
                      selectedConversation === conv.id && "ring-2 ring-primary/25 shadow-sm"
                    )}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <div className="min-w-0 flex-1">
                        <div className="flex items-center gap-2">
                          <span className="font-semibold text-sm text-foreground truncate">
                            {conv.customerName}
                          </span>
                          {conv.unreadCount > 0 && (
                            <Badge className="h-5 px-1.5 text-xs bg-primary text-primary-foreground">
                              {conv.unreadCount}
                            </Badge>
                          )}
                        </div>
                        <div className="mt-1 text-xs text-muted-foreground truncate">
                          {conv.lastMessage}
                        </div>
                        <div className="mt-2 flex items-center gap-2 text-xs text-muted-foreground">
                          <Clock className="h-3 w-3" />
                          {timeAgo(conv.lastMessageAt)}
                        </div>
                      </div>
                      <Badge className={cn("h-5 px-1.5 text-xs", priorityTone(conv.priority))}>
                        {conv.priority}
                      </Badge>
                    </div>
                  </button>
                ))
              )}
            </div>
          </div>

          {/* Center column - Chat */}
          <div className="lg:col-span-5">
            {selectedConversationData ? (
              <div className="flex h-[600px] flex-col rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03]">
                {/* Chat header */}
                <div className="flex items-center justify-between border-b border-black/[0.05] dark:border-white/[0.06] p-4">
                  <div className="flex items-center gap-3">
                    <div className="flex h-10 w-10 items-center justify-center rounded-full bg-primary/10">
                      <User className="h-5 w-5 text-primary" />
                    </div>
                    <div>
                      <div className="font-semibold text-foreground">
                        {selectedConversationData.customerName}
                      </div>
                      <div className="flex items-center gap-1 text-xs text-muted-foreground">
                        <Phone className="h-3 w-3" />
                        {selectedConversationData.customerPhone}
                      </div>
                    </div>
                  </div>
                  <Badge className={cn("h-5 px-1.5 text-xs", statusTone(selectedConversationData.status))}>
                    {statusLabel(selectedConversationData.status)}
                  </Badge>
                </div>

                {/* Chat messages */}
                <div className="flex-1 space-y-3 overflow-y-auto p-4">
                  {isLoadingConversation ? (
                    <div className="flex items-center justify-center py-8">
                      <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
                    </div>
                  ) : conversationError ? (
                    <div className="flex flex-col items-center justify-center py-8 text-center">
                      <AlertCircle className="h-8 w-8 text-red-500 mb-2" />
                      <p className="text-sm text-muted-foreground">{conversationError}</p>
                    </div>
                  ) : messages.length === 0 ? (
                    <div className="flex flex-col items-center justify-center py-8 text-center">
                      <MessageSquare className="h-8 w-8 text-muted-foreground/50 mb-2" />
                      <p className="text-sm text-muted-foreground">Nenhuma mensagem nesta conversa</p>
                    </div>
                  ) : (
                    messages.map((msg) => (
                      <div
                        key={msg.id}
                        className={cn(
                          "flex max-w-[80%] flex-col gap-1",
                          msg.direction === "inbound" ? "items-start" : "items-end self-end"
                        )}
                      >
                        <div
                          className={cn(
                            "rounded-2xl px-4 py-2 text-sm",
                            msg.direction === "inbound"
                              ? "bg-slate-100 dark:bg-slate-800 text-foreground"
                              : "bg-primary text-primary-foreground",
                            msg.source === "system" && "bg-amber-100 dark:bg-amber-900/30 text-amber-700 dark:text-amber-300"
                          )}
                        >
                          {msg.content}
                        </div>
                        <div className="text-xs text-muted-foreground">
                          {new Date(msg.sentAt).toLocaleTimeString("pt-BR", {
                            hour: "2-digit",
                            minute: "2-digit"
                          })}
                          {msg.source !== "customer" && (
                            <span className="ml-1">
                              · {msg.source === "system" ? "Sistema" : "Atendente"}
                            </span>
                          )}
                        </div>
                      </div>
                    ))
                  )}
                </div>

                {/* Chat input */}
                <div className="border-t border-black/[0.05] dark:border-white/[0.06] p-4">
                  <div className="flex gap-2">
                    <input
                      type="text"
                      value={messageInput}
                      onChange={(e) => setMessageInput(e.target.value)}
                      placeholder="Digite sua mensagem..."
                      className="flex-1 rounded-lg border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] px-4 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary/20"
                    />
                    <Button size="sm" disabled={!messageInput.trim() || isSending} onClick={handleSendMessage}>
                      {isSending ? <RefreshCw className="h-4 w-4 animate-spin" /> : <Send className="h-4 w-4" />}
                    </Button>
                  </div>
                </div>
              </div>
            ) : (
              <div className="flex h-[600px] items-center justify-center rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03]">
                <div className="text-center">
                  <MessageSquare className="mx-auto h-12 w-12 text-muted-foreground/50" />
                  <p className="mt-2 text-sm text-muted-foreground">
                    Selecione uma conversa para começar
                  </p>
                </div>
              </div>
            )}
          </div>

          {/* Right column - Intelligence */}
          <div className="lg:col-span-3">
            {selectedConversationData ? (
              <div className="space-y-4">
                {isLoadingConversation ? (
                  <div className="flex items-center justify-center py-8">
                    <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
                  </div>
                ) : intelligence ? (
                  <>
                    {/* Customer score */}
                    <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4">
                      <div className="flex items-center gap-2 mb-3">
                        <TrendingUp className="h-4 w-4 text-primary" />
                        <h3 className="text-sm font-semibold text-foreground">Score do Cliente</h3>
                      </div>
                      <div className="text-3xl font-bold text-foreground">{intelligence.score}</div>
                      <div className="mt-1 text-xs text-muted-foreground">
                        Pontuação de engajamento e valor
                      </div>
                    </div>

                    {/* Next best action */}
                    <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-br from-primary/10 to-primary/5 dark:from-primary/20 dark:to-primary/10 p-4">
                      <div className="flex items-center gap-2 mb-3">
                        <Sparkles className="h-4 w-4 text-primary" />
                        <h3 className="text-sm font-semibold text-foreground">Sugestão de Resposta</h3>
                      </div>
                      <p className="text-sm text-foreground">{intelligence.nextBestAction}</p>
                      <div className="mt-3 flex gap-2">
                        <Button size="sm" className="flex-1">
                          Usar sugestão
                        </Button>
                        <Button size="sm" variant="outline">
                          Editar
                        </Button>
                      </div>
                    </div>

                    {/* Conversion probability */}
                    <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4">
                      <div className="flex items-center gap-2 mb-3">
                        <CheckCircle className="h-4 w-4 text-emerald-500" />
                        <h3 className="text-sm font-semibold text-foreground">Chance de Conversão</h3>
                      </div>
                      <Badge
                        className={cn(
                          "w-full justify-center py-2",
                          intelligence.conversionProbability === "high"
                            ? "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300"
                            : intelligence.conversionProbability === "medium"
                            ? "bg-amber-500/15 text-amber-700 dark:text-amber-300"
                            : "bg-slate-500/12 text-slate-700 dark:text-slate-300"
                        )}
                      >
                        {intelligence.conversionProbability === "high"
                          ? "Alta (78%)"
                          : intelligence.conversionProbability === "medium"
                          ? "Média (45%)"
                          : "Baixa (20%)"}
                      </Badge>
                    </div>

                    {/* Risk level */}
                    <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4">
                      <div className="flex items-center gap-2 mb-3">
                        <AlertTriangle className="h-4 w-4 text-amber-500" />
                        <h3 className="text-sm font-semibold text-foreground">Nível de Risco</h3>
                      </div>
                      <Badge
                        className={cn(
                          "w-full justify-center py-2",
                          intelligence.riskLevel === "high"
                            ? "bg-red-500/15 text-red-700 dark:text-red-300"
                            : intelligence.riskLevel === "medium"
                            ? "bg-amber-500/15 text-amber-700 dark:text-amber-300"
                            : "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300"
                        )}
                      >
                        {intelligence.riskLevel === "high"
                          ? "Alto risco de churn"
                          : intelligence.riskLevel === "medium"
                          ? "Risco moderado"
                          : "Baixo risco"}
                      </Badge>
                    </div>

                    {/* Quick actions */}
                    <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-4">
                      <h3 className="text-sm font-semibold text-foreground mb-3">Ações Rápidas</h3>
                      <div className="space-y-2">
                        <Button variant="outline" size="sm" className="w-full justify-start">
                          <Sparkles className="h-4 w-4 mr-2" />
                          Aplicar playbook
                        </Button>
                        <Button variant="outline" size="sm" className="w-full justify-start">
                          <CheckCircle className="h-4 w-4 mr-2" />
                          Marcar como resolvido
                        </Button>
                        <Button variant="outline" size="sm" className="w-full justify-start">
                          <User className="h-4 w-4 mr-2" />
                          Ver perfil do cliente
                        </Button>
                      </div>
                    </div>
                  </>
                ) : (
                  <div className="flex flex-col items-center justify-center py-8 text-center">
                    <Sparkles className="h-8 w-8 text-muted-foreground/50 mb-2" />
                    <p className="text-sm text-muted-foreground">Inteligência não disponível</p>
                  </div>
                )}
              </div>
            ) : (
              <div className="flex h-[600px] items-center justify-center rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03]">
                <div className="text-center">
                  <Sparkles className="mx-auto h-12 w-12 text-muted-foreground/50" />
                  <p className="mt-2 text-sm text-muted-foreground">
                    Inteligência disponível ao selecionar conversa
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
