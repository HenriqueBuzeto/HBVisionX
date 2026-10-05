"use client";

import { useEffect, useState, useCallback } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { 
  Lock, 
  Unlock, 
  CheckCircle2, 
  XCircle, 
  AlertTriangle, 
  Calendar, 
  Building2, 
  RefreshCw, 
  ShieldCheck, 
  FileText, 
  History, 
  ArrowRight,
  ShieldAlert,
  FileSpreadsheet
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/components/ui/dialog";
import { Textarea } from "@/components/ui/textarea";

interface ValidationItem {
  id: string;
  validationCode: string;
  category: 1 | 2; // 1 = BLOCKING, 2 = WARNING
  state: 1 | 2 | 3 | 4; // 1=PENDING, 2=PASSED, 3=ACKNOWLEDGED_WARNING, 4=FAILED
  description: string;
  pendingCount: number;
  pendingAmount: number;
  justification?: string;
}

export default function FinancialPeriodClosePage() {
  const [year, setYear] = useState<number>(2026);
  const [month, setMonth] = useState<number>(8);
  const [loading, setLoading] = useState(false);
  const [statusData, setStatusData] = useState<any>(null);
  const [preCheckData, setPreCheckData] = useState<any>(null);

  // Dialog states
  const [selectedWarning, setSelectedWarning] = useState<ValidationItem | null>(null);
  const [justificationText, setJustificationText] = useState('');
  const [reopenReasonText, setReopenReasonText] = useState('');
  const [reopenDialogOpen, setReopenDialogOpen] = useState(false);

  const fetchStatus = useCallback(async () => {
    setLoading(true);
    try {
      const response = await fetch(`/api/financial/period-close/status?year=${year}&month=${month}`, {
        headers: { 'Authorization': `Bearer ${localStorage.getItem('token') || ''}` }
      });
      if (response.ok) {
        const data = await response.json();
        setStatusData(data);
      }
    } catch (err: any) {
      toast.error("Erro ao verificar status do período.");
    } finally {
      setLoading(false);
    }
  }, [year, month]);

  useEffect(() => {
    fetchStatus();
  }, [fetchStatus]);

  const handleRunPreCheck = async () => {
    setLoading(true);
    try {
      const response = await fetch(`/api/financial/period-close/pre-check?year=${year}&month=${month}`, {
        method: 'POST',
        headers: { 'Authorization': `Bearer ${localStorage.getItem('token') || ''}` }
      });
      if (!response.ok) throw new Error("Falha ao executar pré-check automático.");
      const data = await response.json();
      setPreCheckData(data);
      toast.success("Pré-check automático concluído com sucesso!");
    } catch (err: any) {
      toast.error(err.message);
    } finally {
      setLoading(false);
    }
  };

  const handleJustifyWarning = async () => {
    if (!selectedWarning || !justificationText.trim()) return;
    try {
      const response = await fetch(`/api/financial/period-close/justify`, {
        method: 'POST',
        headers: { 
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}` 
        },
        body: JSON.stringify({
          validationItemId: selectedWarning.id,
          justification: justificationText
        })
      });
      if (!response.ok) throw new Error("Erro ao acatar justificativa.");
      toast.success("Aviso justificado e aceito para este fechamento.");
      setSelectedWarning(null);
      setJustificationText('');
      handleRunPreCheck();
    } catch (err: any) {
      toast.error(err.message);
    }
  };

  const handleClosePeriod = async () => {
    if (!statusData?.id && !preCheckData?.periodCloseId) return;
    setLoading(true);
    try {
      const periodId = preCheckData?.periodCloseId || statusData?.id;
      const response = await fetch(`/api/financial/period-close/close`, {
        method: 'POST',
        headers: { 
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}` 
        },
        body: JSON.stringify({ periodCloseId: periodId })
      });
      if (!response.ok) throw new Error("Falha ao efetivar fechamento da competência.");
      toast.success("Competência encerrada com sucesso! Lançamentos retroativos travados.");
      fetchStatus();
      setPreCheckData(null);
    } catch (err: any) {
      toast.error(err.message);
    } finally {
      setLoading(false);
    }
  };

  const handleReopenPeriod = async () => {
    if (!statusData?.id || !reopenReasonText.trim()) return;
    setLoading(true);
    try {
      const response = await fetch(`/api/financial/period-close/reopen`, {
        method: 'POST',
        headers: { 
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}` 
        },
        body: JSON.stringify({
          periodCloseId: statusData.id,
          reason: reopenReasonText
        })
      });
      if (!response.ok) throw new Error("Erro ao solicitar reabertura sob alçada.");
      toast.success("Competência reaberta sob alçada autorizada!");
      setReopenDialogOpen(false);
      setReopenReasonText('');
      fetchStatus();
    } catch (err: any) {
      toast.error(err.message);
    } finally {
      setLoading(false);
    }
  };

  const getStatusBadge = (statusName: string) => {
    switch (statusName) {
      case 'CLOSED':
        return <Badge className="bg-emerald-600 text-white gap-1"><Lock className="h-3 w-3" /> ENCERRADO / TRAVADO</Badge>;
      case 'READY_TO_CLOSE':
        return <Badge className="bg-blue-600 text-white gap-1"><CheckCircle2 className="h-3 w-3" /> PRONTO PARA FECHAR</Badge>;
      case 'REOPENED':
        return <Badge className="bg-amber-600 text-white gap-1"><Unlock className="h-3 w-3" /> REABERTO SOB ALÇADA</Badge>;
      default:
        return <Badge variant="outline" className="gap-1"><Calendar className="h-3 w-3" /> EM ABERTO</Badge>;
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
              { label: "Fechamento Mensal", href: "/financeiro/fechamento" },
            ]}
          />
          <PageTitle
            title="Fechamento Financeiro Mensal & Governança"
            description="Cockpit de encerramento por competência com pré-check automático, trava de lançamentos retroativos e snapshot imutável."
          />
        </div>

        <div className="flex items-center gap-3">
          <div className="flex items-center gap-2 bg-muted/30 p-1.5 rounded-lg border border-border/60">
            <Select value={month.toString()} onValueChange={(val) => setMonth(parseInt(val))}>
              <SelectTrigger className="w-28 text-xs h-8">
                <SelectValue placeholder="Mês" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="1">Janeiro</SelectItem>
                <SelectItem value="2">Fevereiro</SelectItem>
                <SelectItem value="3">Março</SelectItem>
                <SelectItem value="4">Abril</SelectItem>
                <SelectItem value="5">Maio</SelectItem>
                <SelectItem value="6">Junho</SelectItem>
                <SelectItem value="7">Julho</SelectItem>
                <SelectItem value="8">Agosto</SelectItem>
                <SelectItem value="9">Setembro</SelectItem>
                <SelectItem value="10">Outubro</SelectItem>
                <SelectItem value="11">Novembro</SelectItem>
                <SelectItem value="12">Dezembro</SelectItem>
              </SelectContent>
            </Select>

            <Select value={year.toString()} onValueChange={(val) => setYear(parseInt(val))}>
              <SelectTrigger className="w-24 text-xs h-8">
                <SelectValue placeholder="Ano" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="2025">2025</SelectItem>
                <SelectItem value="2026">2026</SelectItem>
              </SelectContent>
            </Select>
          </div>

          {statusData && getStatusBadge(statusData.statusName)}
        </div>
      </div>

      {/* Main Cockpit Banner */}
      <Card className="border-border/80 shadow-sm">
        <CardHeader className="border-b border-border/60 bg-muted/20 pb-4">
          <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
            <div>
              <h2 className="text-lg font-bold tracking-tight">Competência {month.toString().padStart(2, '0')}/{year}</h2>
              <p className="text-xs text-muted-foreground mt-0.5">
                {statusData?.statusName === 'CLOSED'
                  ? `Encerrado em ${new Date(statusData.closedAt).toLocaleString('pt-BR')} por ${statusData.closedByUserId}`
                  : "Selecione as ações abaixo para rodar a pré-validação ou efetivar o encerramento."}
              </p>
            </div>

            <div className="flex items-center gap-2">
              {statusData?.statusName === 'CLOSED' ? (
                <Dialog open={reopenDialogOpen} onOpenChange={setReopenDialogOpen}>
                  <DialogTrigger asChild>
                    <Button variant="outline" size="sm" className="gap-2 text-xs border-amber-500/40 text-amber-600 hover:bg-amber-500/10 font-semibold">
                      <Unlock className="h-4 w-4" />
                      Solicitar Reabertura (Alçada)
                    </Button>
                  </DialogTrigger>
                  <DialogContent>
                    <DialogHeader>
                      <DialogTitle>Reabertura de Competência Encerrada</DialogTitle>
                      <DialogDescription>
                        Esta ação reabre temporariamente a competência {month}/{year} para lançamentos auditados. Informe o motivo formal obrigatoriamente.
                      </DialogDescription>
                    </DialogHeader>
                    <Textarea
                      placeholder="Motivo detalhado para reabertura sob alçada..."
                      value={reopenReasonText}
                      onChange={(e) => setReopenReasonText(e.target.value)}
                      className="text-xs"
                    />
                    <DialogFooter>
                      <Button variant="ghost" size="sm" onClick={() => setReopenDialogOpen(false)}>Cancelar</Button>
                      <Button variant="default" size="sm" onClick={handleReopenPeriod} disabled={!reopenReasonText.trim()}>Confirmar Reabertura</Button>
                    </DialogFooter>
                  </DialogContent>
                </Dialog>
              ) : (
                <>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={handleRunPreCheck}
                    disabled={loading}
                    className="gap-2 text-xs font-semibold"
                  >
                    <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
                    Rodar Pré-Check Automático
                  </Button>

                  <Button
                    variant="default"
                    size="sm"
                    onClick={handleClosePeriod}
                    disabled={loading || (preCheckData && !preCheckData.canProceedToClosing)}
                    className="gap-2 text-xs font-semibold bg-emerald-600 hover:bg-emerald-700 text-white"
                  >
                    <Lock className="h-4 w-4" />
                    Efetivar Fechamento & Travar
                  </Button>
                </>
              )}
            </div>
          </div>
        </CardHeader>

        <CardContent className="p-6">
          {/* Checklist Table */}
          {preCheckData?.items && preCheckData.items.length > 0 ? (
            <div className="space-y-4">
              <h3 className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
                Checklist de Pré-Validação de Competência
              </h3>

              <div className="overflow-x-auto border border-border/60 rounded-xl">
                <table className="w-full text-xs text-left">
                  <thead className="bg-muted/80 text-muted-foreground uppercase text-[10px] font-bold tracking-wider">
                    <tr>
                      <th className="p-3">Categoria</th>
                      <th className="p-3">Validação</th>
                      <th className="p-3">Descrição</th>
                      <th className="p-3 text-right">Pendências</th>
                      <th className="p-3">Status</th>
                      <th className="p-3 text-right">Ação</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border/40">
                    {preCheckData.items.map((item: ValidationItem) => (
                      <tr key={item.id} className="hover:bg-accent/20 transition-colors">
                        <td className="p-3">
                          {item.category === 1 ? (
                            <Badge variant="destructive" className="text-[9px]">BLOQUEIO DURO</Badge>
                          ) : (
                            <Badge variant="outline" className="text-[9px] border-amber-500/40 text-amber-600">AVISO JUSTIFICÁVEL</Badge>
                          )}
                        </td>
                        <td className="p-3 font-bold">{item.validationCode}</td>
                        <td className="p-3 text-muted-foreground">{item.description}</td>
                        <td className="p-3 text-right font-semibold">
                          {item.pendingCount > 0 ? `${item.pendingCount} pendente(s)` : "-"}
                        </td>
                        <td className="p-3">
                          {item.state === 2 ? (
                            <span className="text-emerald-600 font-bold flex items-center gap-1"><CheckCircle2 className="h-3.5 w-3.5" /> OK</span>
                          ) : item.state === 3 ? (
                            <span className="text-amber-600 font-bold flex items-center gap-1"><ShieldCheck className="h-3.5 w-3.5" /> JUSTIFICADO</span>
                          ) : (
                            <span className="text-rose-600 font-bold flex items-center gap-1"><XCircle className="h-3.5 w-3.5" /> FALHOU</span>
                          )}
                        </td>
                        <td className="p-3 text-right">
                          {item.category === 2 && item.state === 1 && (
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => setSelectedWarning(item)}
                              className="h-7 text-[11px] text-amber-600 hover:text-amber-700 hover:bg-amber-500/10 font-medium"
                            >
                              Justificar
                            </Button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ) : (
            <div className="text-center py-12 border border-dashed border-border/60 rounded-xl">
              <ShieldCheck className="h-10 w-10 text-muted-foreground mx-auto mb-3 opacity-40" />
              <h3 className="text-sm font-semibold">Pronto para Iniciar Pré-Validação</h3>
              <p className="text-xs text-muted-foreground max-w-sm mx-auto mt-1">
                Clique em &quot;Rodar Pré-Check Automático&quot; acima para verificar as pendências técnicas da competência.
              </p>
            </div>
          )}
        </CardContent>
      </Card>

      {/* Justification Dialog */}
      <Dialog open={selectedWarning !== null} onOpenChange={() => setSelectedWarning(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Justificar Aviso de Fechamento</DialogTitle>
            <DialogDescription>
              Insira a justificativa formal para aceitar o aviso <b>{selectedWarning?.validationCode}</b> neste fechamento.
            </DialogDescription>
          </DialogHeader>
          <Textarea
            placeholder="Exemplo: Inadimplência revisada e dentro do limite operacional estabelecido pela diretoria..."
            value={justificationText}
            onChange={(e) => setJustificationText(e.target.value)}
            className="text-xs"
          />
          <DialogFooter>
            <Button variant="ghost" size="sm" onClick={() => setSelectedWarning(null)}>Cancelar</Button>
            <Button variant="default" size="sm" onClick={handleJustifyWarning} disabled={!justificationText.trim()}>Acatar Justificativa</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
