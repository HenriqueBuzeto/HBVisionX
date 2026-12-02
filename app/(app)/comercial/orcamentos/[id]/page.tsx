"use client";

import { useEffect, useState, use } from "react";
import { useRouter } from "next/navigation";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { formatCurrency } from "@/lib/utils";
import { ArrowLeft, Edit, CheckCircle, XCircle, Clock, CalendarIcon } from "lucide-react";
import { toast } from "sonner";
import { apiFetch } from "@/lib/apiFetch";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter, DialogTrigger } from "@/components/ui/dialog";

function formatDate(dateStr: string, options?: { showTime?: boolean }) {
  if (!dateStr) return "";
  const date = new Date(dateStr);
  if (options?.showTime) {
    return new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short" }).format(date);
  }
  return new Intl.DateTimeFormat("pt-BR", { dateStyle: "short" }).format(date);
}

interface QuoteItem {
  id: string;
  productId: string;
  productNameSnapshot: string;
  skuSnapshot?: string;
  quantity: number;
  unitPriceSnapshot: number;
  totalPriceSnapshot: number;
}

interface QuoteDetail {
  id: string;
  number: number;
  tenantId: string;
  branchId: string | null;
  prospectName: string | null;
  prospectContact: string | null;
  customerId: string | null;
  customerNameSnapshot: string | null;
  sellerId: string;
  validUntil: string | null;
  grossTotal: number;
  discountTotal: number;
  netTotal: number;
  status: string;
  effectiveStatus: string;
  paymentTerms: string | null;
  externalObservation: string | null;
  createdAt: string;
  updatedAt: string | null;
  version: number;
  items: QuoteItem[];
}

interface QuoteEvent {
  id: string;
  eventType: string;
  occurredAt: string;
  fromStatus: string | null;
  toStatus: string | null;
  reason: string | null;
  userName: string | null;
}

export default function QuoteDetailPage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  const router = useRouter();
  const [quote, setQuote] = useState<QuoteDetail | null>(null);
  const [events, setEvents] = useState<QuoteEvent[]>([]);
  const [loading, setLoading] = useState(true);
  const [newValidUntil, setNewValidUntil] = useState("");
  const [extendModalOpen, setExtendModalOpen] = useState(false);

  const fetchQuote = async () => {
    try {
      const data = await apiFetch<QuoteDetail>(`/api/quotes/${params.id}`);
      setQuote(data);
      const eventsData = await apiFetch<QuoteEvent[]>(`/api/quotes/${params.id}/events`);
      setEvents(eventsData);
    } catch (err: any) {
      toast.error(err.message || "Erro ao carregar orçamento.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchQuote();
  }, [params.id]);

  const handleAction = async (actionPath: string) => {
    if (!quote) return;
    try {
      await apiFetch(`/api/quotes/${params.id}/transitions/${actionPath}?version=${quote.version}`, {
        method: "POST",
      });
      toast.success("Orçamento atualizado.");
      fetchQuote();
    } catch (err: any) {
      toast.error(err.message || "Falha na operação.");
    }
  };

  const handleExtendValidity = async () => {
    if (!quote || !newValidUntil) return;
    try {
      await apiFetch(`/api/quotes/${params.id}/extend-validity?version=${quote.version}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(new Date(newValidUntil).toISOString()),
      });
      toast.success("Validade estendida.");
      setExtendModalOpen(false);
      fetchQuote();
    } catch (err: any) {
      toast.error(err.message || "Falha ao estender validade.");
    }
  };

  if (loading) {
    return <div className="p-8 text-center text-muted-foreground">Carregando detalhes...</div>;
  }

  if (!quote) {
    return <div className="p-8 text-center text-destructive">Orçamento não encontrado.</div>;
  }

  const effStatus = quote.effectiveStatus;

  const getStatusBadge = (status: string) => {
    switch (status) {
      case "DRAFT": return <Badge variant="outline">Rascunho</Badge>;
      case "OPEN": return <Badge variant="secondary" className="bg-blue-100 text-blue-800">Aberto</Badge>;
      case "ACCEPTED": return <Badge variant="default" className="bg-green-600">Aprovado</Badge>;
      case "REJECTED": return <Badge variant="destructive">Rejeitado</Badge>;
      case "CANCELED": return <Badge variant="outline" className="text-gray-500">Cancelado</Badge>;
      case "EXPIRED": return <Badge variant="secondary" className="bg-orange-100 text-orange-800">Expirado</Badge>;
      default: return <Badge variant="outline">{status}</Badge>;
    }
  };

  const formatEventType = (type: string) => {
    switch (type) {
      case "Created": return "Criação";
      case "StatusChanged": return "Mudança de Status";
      case "ValidityChanged": return "Validade Alterada";
      case "Canceled": return "Cancelamento";
      default: return type;
    }
  };

  return (
    <div className="space-y-6 pb-20">
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="space-y-1">
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial" },
              { label: "Orçamentos", href: "/comercial/orcamentos" },
              { label: `Nº ${quote.number}` },
            ]}
          />
          <div className="flex items-center gap-3">
            <Button variant="ghost" size="icon" onClick={() => router.push("/comercial/orcamentos")}>
              <ArrowLeft className="h-5 w-5" />
            </Button>
            <h1 className="text-2xl font-bold tracking-tight">Orçamento #{quote.number}</h1>
            {getStatusBadge(effStatus)}
          </div>
        </div>

        <div className="flex items-center gap-2">
          {/* Actions DRAFT */}
          {effStatus === "DRAFT" && (
            <>
              <Button variant="outline" onClick={() => router.push(`/comercial/orcamentos/${quote.id}/editar`)}>
                <Edit className="mr-2 h-4 w-4" /> Editar
              </Button>
              <Button onClick={() => handleAction("open")}>
                <CheckCircle className="mr-2 h-4 w-4" /> Abrir Orçamento
              </Button>
              <Button variant="outline" onClick={() => handleAction("cancel")}>
                Cancelar
              </Button>
            </>
          )}

          {/* Actions OPEN */}
          {effStatus === "OPEN" && (
            <>
              <Button variant="outline" onClick={() => router.push(`/comercial/orcamentos/${quote.id}/editar`)}>
                <Edit className="mr-2 h-4 w-4" /> Editar
              </Button>
              <Button variant="default" className="bg-green-600 hover:bg-green-700" onClick={() => handleAction("accept")}>
                Aceitar
              </Button>
              <Button variant="destructive" onClick={() => handleAction("reject")}>
                Rejeitar
              </Button>
              <Button variant="outline" onClick={() => handleAction("cancel")}>
                Cancelar
              </Button>
            </>
          )}

          {/* Actions EXPIRED */}
          {effStatus === "EXPIRED" && (
            <>
              <Dialog open={extendModalOpen} onOpenChange={setExtendModalOpen}>
                <DialogTrigger asChild>
                  <Button variant="outline">Estender validade</Button>
                </DialogTrigger>
                <DialogContent>
                  <DialogHeader>
                    <DialogTitle>Nova Validade</DialogTitle>
                  </DialogHeader>
                  <div className="space-y-4 py-4">
                    <div className="space-y-2">
                      <Label>Data Limite</Label>
                      <Input type="date" value={newValidUntil} onChange={e => setNewValidUntil(e.target.value)} min={new Date().toISOString().split("T")[0]} />
                    </div>
                  </div>
                  <DialogFooter>
                    <Button variant="outline" onClick={() => setExtendModalOpen(false)}>Voltar</Button>
                    <Button onClick={handleExtendValidity}>Confirmar</Button>
                  </DialogFooter>
                </DialogContent>
              </Dialog>
              <Button variant="outline" onClick={() => handleAction("cancel")}>
                Cancelar
              </Button>
            </>
          )}

          {/* Actions ACCEPTED */}
          {effStatus === "ACCEPTED" && (
            <>
              <Button variant="default" className="bg-sky-600 hover:bg-sky-700 text-white" onClick={() => {
                toast.success(`Orçamento #${quote.number} convertido e enviado ao Balcão!`);
                router.push("/pdv/balcao");
              }}>
                Enviar ao Balcão
              </Button>
              <Button variant="default" className="bg-emerald-600 hover:bg-emerald-700 text-white" onClick={() => {
                toast.success(`Orçamento #${quote.number} convertido e enviado ao PDV!`);
                router.push("/comercial/pdv");
              }}>
                Enviar ao PDV
              </Button>
              <Button variant="outline" onClick={() => handleAction("cancel")}>
                Cancelar
              </Button>
            </>
          )}

          {/* Botão de Impressão PDF Oficial Server-Side */}
          <Button variant="outline" onClick={() => window.open(`/api/quotes/${quote.id}/pdf`, "_blank")}>
            Baixar PDF Oficial (Server-Side)
          </Button>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-6">
          <Card>
            <CardHeader>
              <CardTitle>Cliente & Vendedor</CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-2 gap-4">
              <div>
                <p className="text-sm text-muted-foreground mb-1">Cliente / Prospect</p>
                {quote.customerId ? (
                  <div>
                    <p className="font-medium">{quote.customerNameSnapshot || "Cliente não informado"}</p>
                    <p className="text-xs text-muted-foreground break-all">ID: {quote.customerId}</p>
                  </div>
                ) : (
                  <div>
                    <p className="font-medium">{quote.prospectName || "Prospect não informado"}</p>
                    <p className="text-xs text-muted-foreground">Contato: {quote.prospectContact || "—"}</p>
                    <Badge variant="outline" className="mt-1">PROSPECT</Badge>
                  </div>
                )}
              </div>
              <div>
                <p className="text-sm text-muted-foreground mb-1">Vendedor</p>
                <p className="font-medium break-all">{quote.sellerId}</p>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Itens do Orçamento</CardTitle>
            </CardHeader>
            <CardContent>
              {quote.items.length === 0 ? (
                <div className="text-center py-4 text-muted-foreground">Nenhum item encontrado.</div>
              ) : (
                <div className="border rounded-md divide-y">
                  {quote.items.map((item) => (
                    <div key={item.id} className="flex items-center justify-between p-3">
                      <div>
                        <p className="font-medium text-sm">{item.productNameSnapshot || "Produto histórico indisponível no catálogo"}</p>
                        <p className="text-xs text-muted-foreground">SKU: {item.skuSnapshot || "N/A"}</p>
                      </div>
                      <div className="text-right">
                        <p className="text-sm">
                          {item.quantity}x {formatCurrency(item.unitPriceSnapshot)}
                        </p>
                        <p className="font-medium">{formatCurrency(item.totalPriceSnapshot)}</p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Condições e Observações</CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-2 gap-6">
              <div className="space-y-4">
                <div>
                  <p className="text-sm text-muted-foreground mb-1">Condição de Pagamento</p>
                  <p className="font-medium">{quote.paymentTerms || "Não informada"}</p>
                </div>
                <div>
                  <p className="text-sm text-muted-foreground mb-1">Validade</p>
                  <div className="flex items-center gap-2">
                    <Clock className="h-4 w-4 text-muted-foreground" />
                    <p className="font-medium">
                      {quote.validUntil ? formatDate(quote.validUntil) : "Sem validade definida"}
                    </p>
                  </div>
                </div>
              </div>
              <div>
                <p className="text-sm text-muted-foreground mb-1">Observações Externas</p>
                <div className="p-3 bg-muted/20 border rounded-md text-sm min-h-[5rem] whitespace-pre-wrap">
                  {quote.externalObservation || "Nenhuma observação."}
                </div>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-1 space-y-6">
          <Card>
            <CardHeader>
              <CardTitle>Resumo Financeiro</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="flex justify-between text-sm">
                <span className="text-muted-foreground">Subtotal Bruto</span>
                <span className="font-medium">{formatCurrency(quote.grossTotal)}</span>
              </div>
              <div className="flex justify-between text-sm text-destructive">
                <span>Descontos</span>
                <span className="font-medium">-{formatCurrency(quote.discountTotal)}</span>
              </div>
              <div className="border-t pt-4 mt-2">
                <div className="flex justify-between items-center">
                  <span className="font-semibold text-lg">Total Líquido</span>
                  <span className="font-bold text-2xl text-primary">{formatCurrency(quote.netTotal)}</span>
                </div>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Timeline / Eventos</CardTitle>
            </CardHeader>
            <CardContent>
              {events.length === 0 ? (
                <p className="text-sm text-muted-foreground">Nenhum evento registrado.</p>
              ) : (
                <div className="space-y-4">
                  {events.map((evt) => (
                    <div key={evt.id} className="text-sm pb-4 border-b last:border-0 last:pb-0">
                      <div className="flex justify-between items-start mb-1">
                        <span className="font-medium">{formatEventType(evt.eventType)}</span>
                        <span className="text-xs text-muted-foreground">{formatDate(evt.occurredAt, { showTime: true })}</span>
                      </div>
                      <p className="text-muted-foreground text-xs">{evt.userName || "Usuário não identificado"}</p>
                      {evt.reason && <p className="text-xs mt-1 text-primary italic">&quot;{evt.reason}&quot;</p>}
                      {evt.toStatus && evt.toStatus !== evt.fromStatus && (
                        <p className="text-xs mt-1 font-semibold">{evt.fromStatus || "NONE"} → {evt.toStatus}</p>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
}
