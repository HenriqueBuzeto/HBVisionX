"use client";

import { useEffect, useState, useCallback } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { 
  ShieldCheck, 
  CheckCircle2, 
  XCircle, 
  Clock, 
  AlertTriangle, 
  Building2, 
  RefreshCw, 
  FileText, 
  UserCheck, 
  Inbox, 
  Send, 
  History, 
  AlertOctagon,
  Eye,
  Check,
  X
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Textarea } from "@/components/ui/textarea";
import { Skeleton } from "@/components/ui/skeleton";

type TabType = 'pending-me' | 'requested-by-me' | 'history' | 'execution-failed';

interface ApprovalStep {
  id: string;
  stepOrder: number;
  requiredPermissionCode: string;
  status: number; // 1=PENDING, 2=APPROVED, 3=REJECTED
  decidedByUserId?: string;
  decidedAt?: string;
  decisionComment?: string;
}

interface ApprovalRequest {
  id: string;
  operationType: number;
  sourceEntityType: string;
  sourceEntityId: string;
  sourceNumber?: string;
  requestedAmount: number;
  requestedByUserId: string;
  requestedAt: string;
  reason: string;
  payloadSnapshotJson: string;
  status: number; // 1=PENDING, 2=IN_REVIEW, 3=APPROVED, 5=EXECUTED, 6=REJECTED, 7=EXPIRED, 9=EXECUTION_FAILED
  expiresAt: string;
  executionErrorMessage?: string;
  steps: ApprovalStep[];
  auditLogs: any[];
}

export default function FinancialApprovalCockpitPage() {
  const [activeTab, setActiveTab] = useState<TabType>('pending-me');
  const [loading, setLoading] = useState(false);
  const [requests, setRequests] = useState<ApprovalRequest[]>([]);
  const [selectedRequest, setSelectedRequest] = useState<ApprovalRequest | null>(null);

  // Decision state
  const [decisionComment, setDecisionComment] = useState('');
  const [isRejecting, setIsRejecting] = useState(false);

  const fetchRequests = useCallback(async () => {
    setLoading(true);
    try {
      let endpoint = `/api/v1/branches/default/financial/approvals/pending-for-me`;
      if (activeTab === 'requested-by-me') {
        endpoint = `/api/v1/branches/default/financial/approvals/requests`;
      } else if (activeTab === 'history') {
        endpoint = `/api/v1/branches/default/financial/approvals/requests?status=EXECUTED`;
      } else if (activeTab === 'execution-failed') {
        endpoint = `/api/v1/branches/default/financial/approvals/requests?status=EXECUTION_FAILED`;
      }

      const response = await fetch(endpoint, {
        headers: { 'Authorization': `Bearer ${localStorage.getItem('token') || ''}` }
      });
      if (response.ok) {
        const data = await response.json();
        setRequests(Array.isArray(data) ? data : []);
      }
    } catch (err) {
      toast.error("Erro ao carregar solicitações de alçada.");
    } finally {
      setLoading(false);
    }
  }, [activeTab]);

  useEffect(() => {
    fetchRequests();
  }, [fetchRequests]);

  const handleDecision = async (approve: boolean) => {
    if (!selectedRequest) return;
    
    // Find next pending step
    const pendingStep = selectedRequest.steps?.find(s => s.status === 1);
    if (!pendingStep) {
      toast.error("Nenhum passo pendente encontrado.");
      return;
    }

    if (!approve && !decisionComment.trim()) {
      toast.error("É obrigatório informar o motivo ao rejeitar.");
      return;
    }

    try {
      const response = await fetch(`/api/v1/branches/default/financial/approvals/requests/${selectedRequest.id}/decision`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}`
        },
        body: JSON.stringify({
          stepId: pendingStep.id,
          approve: approve,
          comment: decisionComment
        })
      });

      if (response.status === 409) {
        toast.error("Conflito de Concorrência! Outra decisão foi tomada simultaneamente. Atualizando dados...");
        setSelectedRequest(null);
        fetchRequests();
        return;
      }

      if (!response.ok) {
        const err = await response.json();
        throw new Error(err.detail || "Erro ao registrar decisão.");
      }

      toast.success(approve ? "Aprovação realizada com sucesso!" : "Solicitação rejeitada.");
      setSelectedRequest(null);
      setDecisionComment('');
      fetchRequests();
    } catch (err: any) {
      toast.error(err.message);
    }
  };

  const getOperationLabel = (opType: number) => {
    switch (opType) {
      case 1: return "Estorno de Recebível";
      case 2: return "Cancelamento de Venda";
      case 3: return "Desconto Acima da Alçada";
      case 4: return "Reabertura de Competência";
      case 5: return "Ajuste Manual de Caixa";
      default: return "Operação Financeira Crítica";
    }
  };

  const getStatusBadge = (status: number) => {
    switch (status) {
      case 1:
      case 2:
        return <Badge variant="outline" className="border-amber-500/40 text-amber-600 bg-amber-500/10">PENDENTE</Badge>;
      case 3:
      case 5:
        return <Badge className="bg-emerald-600 text-white">APROVADO / EXECUTADO</Badge>;
      case 6:
        return <Badge variant="destructive">REJEITADO</Badge>;
      case 9:
        return <Badge className="bg-rose-700 text-white">FALHA NA EXECUÇÃO</Badge>;
      default:
        return <Badge variant="secondary">EXPIRADO</Badge>;
    }
  };

  return (
    <div className="space-y-6 pb-12">
      {/* Header */}
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Financeiro", href: "/financeiro" },
              { label: "Governança & Alçadas", href: "/financeiro/alcadas" },
            ]}
          />
          <PageTitle
            title="Cockpit de Governança Financeira & Alçadas"
            description="Central de aprovação de operações críticas (estornos, cancelamentos, reabertura) com Maker-Checker e trilha imutável."
          />
        </div>

        <Button variant="outline" size="sm" onClick={fetchRequests} disabled={loading} className="gap-2 text-xs font-semibold">
          <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
          Atualizar Fila
        </Button>
      </div>

      {/* Tabs Bar */}
      <div className="flex items-center gap-2 border-b border-border/60 pb-2">
        <Button
          variant={activeTab === 'pending-me' ? 'default' : 'ghost'}
          size="sm"
          onClick={() => setActiveTab('pending-me')}
          className="gap-2 text-xs font-semibold"
        >
          <Inbox className="h-4 w-4" />
          Minha Fila de Decisão
        </Button>

        <Button
          variant={activeTab === 'requested-by-me' ? 'default' : 'ghost'}
          size="sm"
          onClick={() => setActiveTab('requested-by-me')}
          className="gap-2 text-xs font-semibold"
        >
          <Send className="h-4 w-4" />
          Solicitadas por Mim
        </Button>

        <Button
          variant={activeTab === 'history' ? 'default' : 'ghost'}
          size="sm"
          onClick={() => setActiveTab('history')}
          className="gap-2 text-xs font-semibold"
        >
          <History className="h-4 w-4" />
          Histórico Concluído
        </Button>

        <Button
          variant={activeTab === 'execution-failed' ? 'default' : 'ghost'}
          size="sm"
          onClick={() => setActiveTab('execution-failed')}
          className="gap-2 text-xs font-semibold text-rose-600"
        >
          <AlertOctagon className="h-4 w-4" />
          Falhas de Execução
        </Button>
      </div>

      {/* Requests List */}
      <div className="grid grid-cols-1 gap-4">
        {loading ? (
          <div className="space-y-3">
            <Skeleton className="h-20 w-full rounded-xl" />
            <Skeleton className="h-20 w-full rounded-xl" />
          </div>
        ) : requests.length > 0 ? (
          requests.map((req) => (
            <Card key={req.id} className="border-border/60 hover:border-primary/40 transition-colors">
              <CardContent className="p-4 flex flex-col md:flex-row md:items-center justify-between gap-4">
                <div className="space-y-1">
                  <div className="flex items-center gap-2">
                    <Badge variant="outline" className="font-semibold text-xs">{req.sourceEntityType}</Badge>
                    <span className="font-bold text-sm">{getOperationLabel(req.operationType)}</span>
                    {getStatusBadge(req.status)}
                  </div>
                  <p className="text-xs text-muted-foreground">
                    <b>Origem:</b> {req.sourceNumber || req.sourceEntityId} | <b>Solicitante:</b> {req.requestedByUserId} | <b>Data:</b> {new Date(req.requestedAt).toLocaleString('pt-BR')}
                  </p>
                  <p className="text-xs text-foreground italic mt-1">&quot;{req.reason}&quot;</p>
                </div>

                <div className="flex items-center gap-4 shrink-0">
                  <div className="text-right">
                    <span className="text-[10px] uppercase font-semibold text-muted-foreground block">Valor Solicitado</span>
                    <span className="text-base font-bold text-foreground">
                      {req.requestedAmount > 0 ? `R$ ${req.requestedAmount.toLocaleString('pt-BR', { minimumFractionDigits: 2 })}` : "-"}
                    </span>
                  </div>

                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={() => setSelectedRequest(req)}
                    className="gap-2 text-xs font-semibold"
                  >
                    <Eye className="h-4 w-4" />
                    Analisar & Decidir
                  </Button>
                </div>
              </CardContent>
            </Card>
          ))
        ) : (
          <div className="text-center py-12 border border-dashed border-border/60 rounded-xl">
            <UserCheck className="h-10 w-10 text-muted-foreground mx-auto mb-3 opacity-40" />
            <h3 className="text-sm font-semibold">Nenhuma solicitação pendente nesta fila</h3>
            <p className="text-xs text-muted-foreground max-w-sm mx-auto mt-1">
              Todas as alçadas para a sua alçada foram processadas.
            </p>
          </div>
        )}
      </div>

      {/* Drill-down Decision Modal */}
      <Dialog open={selectedRequest !== null} onOpenChange={() => setSelectedRequest(null)}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <ShieldCheck className="h-5 w-5 text-primary" />
              Análise de Alçada: {selectedRequest && getOperationLabel(selectedRequest.operationType)}
            </DialogTitle>
            <DialogDescription>
              Confira os detalhes congelados da solicitação e registre a sua decisão formal.
            </DialogDescription>
          </DialogHeader>

          {selectedRequest && (
            <div className="space-y-4 py-2">
              <div className="grid grid-cols-2 gap-3 bg-accent/30 p-3 rounded-lg border border-border/50 text-xs">
                <div><b>Origem:</b> {selectedRequest.sourceNumber || selectedRequest.sourceEntityId}</div>
                <div><b>Solicitante:</b> {selectedRequest.requestedByUserId}</div>
                <div><b>Valor:</b> R$ {selectedRequest.requestedAmount.toLocaleString('pt-BR', { minimumFractionDigits: 2 })}</div>
                <div><b>Expira em:</b> {new Date(selectedRequest.expiresAt).toLocaleString('pt-BR')}</div>
              </div>

              <div>
                <h4 className="text-xs font-bold uppercase text-muted-foreground mb-1">Motivo Declarado</h4>
                <p className="text-xs bg-muted/30 p-2.5 rounded-md border border-border/40">{selectedRequest.reason}</p>
              </div>

              <div>
                <h4 className="text-xs font-bold uppercase text-muted-foreground mb-1">Payload Snapshot (Estado Congelado)</h4>
                <pre className="text-[10px] bg-slate-950 text-emerald-400 p-2.5 rounded-md overflow-x-auto max-h-32 font-mono">
                  {JSON.stringify(JSON.parse(selectedRequest.payloadSnapshotJson || '{}'), null, 2)}
                </pre>
              </div>

              {activeTab === 'pending-me' && (
                <div className="space-y-2 pt-2 border-t border-border/40">
                  <h4 className="text-xs font-bold uppercase text-muted-foreground">Parecer da Decisão</h4>
                  <Textarea
                    placeholder="Comentário justificando a aprovação ou motivo obrigatório da rejeição..."
                    value={decisionComment}
                    onChange={(e) => setDecisionComment(e.target.value)}
                    className="text-xs"
                  />
                </div>
              )}
            </div>
          )}

          <DialogFooter className="gap-2">
            <Button variant="ghost" size="sm" onClick={() => setSelectedRequest(null)}>Fechar</Button>
            {activeTab === 'pending-me' && (
              <>
                <Button
                  variant="destructive"
                  size="sm"
                  onClick={() => handleDecision(false)}
                  className="gap-1 text-xs"
                >
                  <X className="h-4 w-4" />
                  Rejeitar Solicitação
                </Button>

                <Button
                  variant="default"
                  size="sm"
                  onClick={() => handleDecision(true)}
                  className="gap-1 text-xs bg-emerald-600 hover:bg-emerald-700 text-white"
                >
                  <Check className="h-4 w-4" />
                  Aprovar & Autorizar
                </Button>
              </>
            )}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
