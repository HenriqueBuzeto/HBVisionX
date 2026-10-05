"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { Shield, Eye, Lock, FileText, CheckCircle2, XCircle, AlertTriangle, Search } from "lucide-react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

type ClienteContact = {
  name: string;
  phone: string;
  email?: string;
};

type ClienteData = {
  code: string;
  name: string;
  document: string;
  contact: ClienteContact;
};

type RegistryRecord = {
  id: string;
  status: "active" | "inactive" | "blocked";
  data: ClienteData;
};

type AuditLog = {
  id: string;
  timestamp: string;
  operator: string;
  action: string;
  targetClient: string;
  ip: string;
};

type TitularRequest = {
  id: string;
  clientName: string;
  requestType: "Exclusão" | "Acesso aos Dados" | "Revogação" | "Retificação";
  createdAt: string;
  status: "Pendente" | "Concluído";
};

export default function LgpdPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [clients, setClients] = useState<RegistryRecord[]>([]);
  const [searchTerm, setSearchTerm] = useState("");
  const [activeTab, setActiveTab] = useState<"consentimentos" | "logs" | "solicitacoes">("consentimentos");

  // Mock initial states for simulated LGPD features
  const [consents, setConsents] = useState<Record<string, { whatsapp: boolean; email: boolean; sensitiveData: boolean }>>({});
  const [requests, setRequests] = useState<TitularRequest[]>([
    { id: "1", clientName: "Carlos Eduardo Costa", requestType: "Acesso aos Dados", createdAt: "2026-07-28T14:30:00Z", status: "Concluído" },
    { id: "2", clientName: "Ana Paula Ribeiro", requestType: "Exclusão", createdAt: "2026-07-29T10:15:00Z", status: "Pendente" },
    { id: "3", clientName: "Marcos Vinicius Santos", requestType: "Revogação", createdAt: "2026-07-30T09:00:00Z", status: "Pendente" }
  ]);

  const auditLogs: AuditLog[] = useMemo(() => {
    return [
      { id: "log-1", timestamp: "2026-07-30T15:10:22Z", operator: "admin", action: "Visualização de Receita Médica", targetClient: "Carlos Eduardo Costa", ip: "192.168.1.45" },
      { id: "log-2", timestamp: "2026-07-30T14:55:12Z", operator: "vendedor_1", action: "Consulta Ficha Cliente 360", targetClient: "Ana Paula Ribeiro", ip: "192.168.1.48" },
      { id: "log-3", timestamp: "2026-07-30T14:32:01Z", operator: "admin", action: "Alteração de Consentimento LGPD", targetClient: "Marcos Vinicius Santos", ip: "192.168.1.45" },
      { id: "log-4", timestamp: "2026-07-30T11:20:45Z", operator: "vendedor_2", action: "Exportação de Banco de Dados", targetClient: "Todos (Relatório Geral)", ip: "192.168.1.51" },
      { id: "log-5", timestamp: "2026-07-30T10:05:30Z", operator: "admin", action: "Visualização de Limite de Crédito", targetClient: "Mariana Souza", ip: "192.168.1.45" }
    ];
  }, []);

  useEffect(() => {
    async function loadClients() {
      setLoading(true);
      setError(null);
      try {
        const res = await fetch("/api/cadastros/clientes?page=1&pageSize=100");
        if (!res.ok) throw new Error("Falha ao carregar listagem de clientes");
        const payload = await res.json();
        const items = payload?.items ?? [];
        setClients(items);

        // Populate initial consents mapping deterministically based on client index
        const consentsMap: Record<string, { whatsapp: boolean; email: boolean; sensitiveData: boolean }> = {};
        items.forEach((c: RegistryRecord, idx: number) => {
          consentsMap[c.id] = {
            whatsapp: idx % 3 !== 0,
            email: idx % 4 !== 0,
            sensitiveData: idx % 5 !== 0
          };
        });
        setConsents(consentsMap);
      } catch (err: any) {
        setError(err?.message ?? "Erro ao carregar dados LGPD");
      } finally {
        setLoading(false);
      }
    }
    loadClients();
  }, []);

  const handleToggleConsent = (clientId: string, key: "whatsapp" | "email" | "sensitiveData") => {
    setConsents((prev) => {
      const current = prev[clientId] || { whatsapp: false, email: false, sensitiveData: false };
      const updated = { ...current, [key]: !current[key] };
      toast.success("Consentimento atualizado", {
        description: `Consentimento alterado para: ${updated[key] ? "Sim" : "Não"}`
      });
      return { ...prev, [clientId]: updated };
    });
  };

  const handleResolveRequest = (requestId: string) => {
    setRequests((prev) =>
      prev.map((r) => (r.id === requestId ? { ...r, status: "Concluído" } : r))
    );
    toast.success("Solicitação processada com sucesso");
  };

  const filteredClients = useMemo(() => {
    return clients.filter((c) => {
      if (!searchTerm.trim()) return true;
      return c.data.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
             c.data.document.includes(searchTerm);
    });
  }, [clients, searchTerm]);

  // General Consent Stats
  const stats = useMemo(() => {
    const total = clients.length || 1;
    let waCount = 0;
    let mailCount = 0;
    let sensitiveCount = 0;

    Object.values(consents).forEach((c) => {
      if (c.whatsapp) waCount++;
      if (c.email) mailCount++;
      if (c.sensitiveData) sensitiveCount++;
    });

    return {
      waPercent: Math.round((waCount / total) * 100),
      mailPercent: Math.round((mailCount / total) * 100),
      sensitivePercent: Math.round((sensitiveCount / total) * 100),
      pendingRequests: requests.filter((r) => r.status === "Pendente").length
    };
  }, [consents, clients, requests]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Gestão de LGPD e Privacidade"
          subtitle="Monitore as autorizações de comunicação, armazenamento de dados sensíveis de saúde e atenda a solicitações de titulares."
          actions={<Button variant="outline" onClick={() => router.push("/cadastros/clientes")}>Voltar para Clientes</Button>}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "LGPD" }
          ]}
        />
      }
    >
      <div className="space-y-6">
        {/* KPI Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4">
            <div className="p-3 bg-emerald-50 text-emerald-500 rounded-xl">
              <Shield className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.waPercent}%</div>
              <div className="text-xs text-muted-foreground font-semibold">Opt-in WhatsApp</div>
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4">
            <div className="p-3 bg-indigo-50 text-indigo-500 rounded-xl">
              <Eye className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.mailPercent}%</div>
              <div className="text-xs text-muted-foreground font-semibold">Opt-in E-mail</div>
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4">
            <div className="p-3 bg-amber-50 text-amber-500 rounded-xl">
              <Lock className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.sensitivePercent}%</div>
              <div className="text-xs text-muted-foreground font-semibold">Consent. Dados Ópticos</div>
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4">
            <div className="p-3 bg-rose-50 text-rose-500 rounded-xl">
              <AlertTriangle className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.pendingRequests}</div>
              <div className="text-xs text-muted-foreground font-semibold">Solicitações Ativas</div>
            </div>
          </div>
        </div>

        {/* Tab Selection */}
        <div className="flex border-b border-slate-200">
          <button
            onClick={() => setActiveTab("consentimentos")}
            className={`pb-3 px-4 text-sm font-semibold transition-all border-b-2 ${
              activeTab === "consentimentos"
                ? "border-orange-500 text-orange-600"
                : "border-transparent text-slate-500 hover:text-slate-700"
            }`}
          >
            Termos de Consentimento
          </button>
          <button
            onClick={() => setActiveTab("logs")}
            className={`pb-3 px-4 text-sm font-semibold transition-all border-b-2 ${
              activeTab === "logs"
                ? "border-orange-500 text-orange-600"
                : "border-transparent text-slate-500 hover:text-slate-700"
            }`}
          >
            Log de Auditoria
          </button>
          <button
            onClick={() => setActiveTab("solicitacoes")}
            className={`pb-3 px-4 text-sm font-semibold transition-all border-b-2 ${
              activeTab === "solicitacoes"
                ? "border-orange-500 text-orange-600"
                : "border-transparent text-slate-500 hover:text-slate-700"
            }`}
          >
            Direitos do Titular ({requests.filter((r) => r.status === "Pendente").length})
          </button>
        </div>

        {/* Tab Panel Content */}
        {activeTab === "consentimentos" && (
          <div className="space-y-4">
            <RegistryFiltersBar>
              <div className="max-w-md">
                <Input
                  value={searchTerm}
                  placeholder="Buscar titular por nome..."
                  onChange={(e) => setSearchTerm(e.target.value)}
                />
              </div>
            </RegistryFiltersBar>

            {loading ? (
              <div className="py-12 text-center text-slate-500">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-orange-500 mx-auto mb-3"></div>
                <span>Carregando consentimentos...</span>
              </div>
            ) : (
              <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden shadow-sm">
                <div className="overflow-x-auto">
                  <table className="w-full text-left border-collapse text-sm">
                    <thead>
                      <tr className="bg-slate-50/50 border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                        <th className="p-4">Cliente</th>
                        <th className="p-4 text-center">Fins Comerciais (WhatsApp)</th>
                        <th className="p-4 text-center">Novidades (E-mail)</th>
                        <th className="p-4 text-center">Histórico Clínico (Receita)</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {filteredClients.map((c) => {
                        const state = consents[c.id] || { whatsapp: false, email: false, sensitiveData: false };

                        return (
                          <tr key={c.id} className="hover:bg-slate-50/30 transition-colors">
                            <td className="p-4">
                              <span className="font-semibold text-slate-900">{c.data.name}</span>
                              <div className="text-[10px] text-muted-foreground mt-0.5">{c.data.document}</div>
                            </td>
                            <td className="p-4 text-center">
                              <button
                                onClick={() => handleToggleConsent(c.id, "whatsapp")}
                                className={`inline-flex items-center gap-1 px-3 py-1.5 rounded-full text-xs font-semibold border transition-all ${
                                  state.whatsapp
                                    ? "bg-emerald-50 text-emerald-700 border-emerald-100"
                                    : "bg-red-50 text-red-700 border-red-100"
                                }`}
                              >
                                {state.whatsapp ? <CheckCircle2 className="w-3.5 h-3.5" /> : <XCircle className="w-3.5 h-3.5" />}
                                {state.whatsapp ? "Permitido" : "Negado"}
                              </button>
                            </td>
                            <td className="p-4 text-center">
                              <button
                                onClick={() => handleToggleConsent(c.id, "email")}
                                className={`inline-flex items-center gap-1 px-3 py-1.5 rounded-full text-xs font-semibold border transition-all ${
                                  state.email
                                    ? "bg-emerald-50 text-emerald-700 border-emerald-100"
                                    : "bg-red-50 text-red-700 border-red-100"
                                }`}
                              >
                                {state.email ? <CheckCircle2 className="w-3.5 h-3.5" /> : <XCircle className="w-3.5 h-3.5" />}
                                {state.email ? "Permitido" : "Negado"}
                              </button>
                            </td>
                            <td className="p-4 text-center">
                              <button
                                onClick={() => handleToggleConsent(c.id, "sensitiveData")}
                                className={`inline-flex items-center gap-1 px-3 py-1.5 rounded-full text-xs font-semibold border transition-all ${
                                  state.sensitiveData
                                    ? "bg-emerald-50 text-emerald-700 border-emerald-100"
                                    : "bg-red-50 text-red-700 border-red-100"
                                }`}
                              >
                                {state.sensitiveData ? <CheckCircle2 className="w-3.5 h-3.5" /> : <XCircle className="w-3.5 h-3.5" />}
                                {state.sensitiveData ? "Autorizado" : "Negado"}
                              </button>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              </div>
            )}
          </div>
        )}

        {activeTab === "logs" && (
          <div className="space-y-4">
            <div className="rounded-xl border border-blue-100 bg-blue-50/50 p-4 text-sm text-blue-800 flex items-start gap-3">
              <Lock className="w-5 h-5 text-blue-500 mt-0.5 shrink-0" />
              <div>
                <span className="font-semibold">Registro de Rastreabilidade (Auditoria):</span>
                <p className="text-xs text-slate-600 mt-1">Conforme os requisitos da ANPD, todo acesso a dados pessoais sensíveis (receitas ópticas, documentos e históricos financeiros) é registrado de forma inalterável para rastreabilidade de acessos indevidos.</p>
              </div>
            </div>

            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden shadow-sm">
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse text-sm">
                  <thead>
                    <tr className="bg-slate-50/50 border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                      <th className="p-4">Data / Hora</th>
                      <th className="p-4">Operador</th>
                      <th className="p-4">Ação</th>
                      <th className="p-4">Titular Alvo</th>
                      <th className="p-4">IP de Acesso</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {auditLogs.map((log) => (
                      <tr key={log.id} className="hover:bg-slate-50/30 transition-colors">
                        <td className="p-4 text-slate-600">{new Date(log.timestamp).toLocaleString("pt-BR")}</td>
                        <td className="p-4 font-semibold text-slate-800">{log.operator}</td>
                        <td className="p-4 text-slate-600">
                          <span className="px-2.5 py-0.5 rounded-full text-xs font-medium bg-slate-100 text-slate-800">
                            {log.action}
                          </span>
                        </td>
                        <td className="p-4 font-medium text-slate-700">{log.targetClient}</td>
                        <td className="p-4 text-slate-500 font-mono text-xs">{log.ip}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        )}

        {activeTab === "solicitacoes" && (
          <div className="space-y-4">
            <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden shadow-sm">
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse text-sm">
                  <thead>
                    <tr className="bg-slate-50/50 border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                      <th className="p-4">Titular</th>
                      <th className="p-4">Tipo de Solicitação</th>
                      <th className="p-4">Data da Solicitação</th>
                      <th className="p-4">Status</th>
                      <th className="p-4 text-right">Ações</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {requests.map((r) => (
                      <tr key={r.id} className="hover:bg-slate-50/30 transition-colors">
                        <td className="p-4 font-semibold text-slate-900">{r.clientName}</td>
                        <td className="p-4 text-slate-600">{r.requestType}</td>
                        <td className="p-4 text-slate-600">{new Date(r.createdAt).toLocaleDateString("pt-BR")}</td>
                        <td className="p-4">
                          <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                            r.status === "Concluído"
                              ? "bg-emerald-50 text-emerald-700 border border-emerald-100"
                              : "bg-amber-50 text-amber-700 border border-amber-100"
                          }`}>
                            {r.status}
                          </span>
                        </td>
                        <td className="p-4 text-right">
                          {r.status === "Pendente" ? (
                            <Button
                              size="sm"
                              className="bg-orange-500 text-white hover:bg-orange-600 rounded-xl"
                              onClick={() => handleResolveRequest(r.id)}
                            >
                              Concluir Atendimento
                            </Button>
                          ) : (
                            <span className="text-xs text-muted-foreground">Processado</span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        )}
      </div>
    </RegistryPageLayout>
  );
}
