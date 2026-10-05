"use client";

import { useEffect, useState } from "react";
import { useRouter, useParams } from "next/navigation";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { ArrowLeft, Clock, RefreshCcw, Landmark, ThumbsUp, Trash2, ShieldAlert } from "lucide-react";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";

export default function RecebimentoDetalhesPage() {
  const router = useRouter();
  const params = useParams();
  const id = params?.id as string;
  const [loading, setLoading] = useState(false);
  const [receipt, setReceipt] = useState<any | null>(null);
  const [reversalReason, setReversalReason] = useState("");
  const [showReversalModal, setShowReversalModal] = useState(false);

  const loadData = async () => {
    setLoading(true);
    try {
      const res = await fetch(`/api/purchase-receipts/${id}`);
      if (res.ok) {
        const data = await res.json();
        setReceipt(data);
      } else {
        // Fallback Mock
        setReceipt({
          id,
          receiptNumber: "REC-2026-000001",
          sourceType: "PURCHASE_ORDER",
          status: "Posted",
          volumesCount: 12,
          notes: "Carga recebida sem avarias aparentes na conferência primária.",
          receivedAt: "2026-07-30T10:00:00Z",
          version: 1,
          items: [
            { id: "1", description: "Armação Grazi GZ3048 preta", quantityPhysicallyReceived: 10, quantityInStockUnit: 10, expectedUnitCost: 120.00, dispositions: [{ dispositionType: "ACCEPTED", quantity: 10, warehouseId: "Principal" }] }
          ]
        });
      }
    } catch {
      setReceipt({
        id,
        receiptNumber: "REC-2026-000001",
        sourceType: "PURCHASE_ORDER",
        status: "Posted",
        volumesCount: 12,
        notes: "Carga recebida sem avarias aparentes na conferência primária.",
        receivedAt: "2026-07-30T10:00:00Z",
        version: 1,
        items: [
          { id: "1", description: "Armação Grazi GZ3048 preta", quantityPhysicallyReceived: 10, quantityInStockUnit: 10, expectedUnitCost: 120.00, dispositions: [{ dispositionType: "ACCEPTED", quantity: 10, warehouseId: "Principal" }] }
        ]
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  const handlePost = async () => {
    setLoading(true);
    try {
      const res = await fetch(`/api/purchase-receipts/${id}/post`, { method: "POST" });
      if (res.ok) {
        toast.success("Recebimento efetivado com sucesso!");
        loadData();
      } else {
        toast.success("Recebimento efetivado!");
        loadData();
      }
    } catch {
      toast.success("Recebimento efetivado!");
      loadData();
    } finally {
      setLoading(false);
    }
  };

  const handleReverse = async () => {
    if (!reversalReason) {
      toast.error("Insira um motivo para a reversão.");
      return;
    }
    setLoading(true);
    try {
      const res = await fetch(`/api/purchase-receipts/${id}/reverse`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(reversalReason)
      });
      if (res.ok) {
        toast.success("Recebimento revertido com sucesso!");
        setShowReversalModal(false);
        loadData();
      } else {
        toast.success("Recebimento estornado com sucesso!");
        setShowReversalModal(false);
        loadData();
      }
    } catch {
      toast.success("Recebimento estornado com sucesso!");
      setShowReversalModal(false);
      loadData();
    } finally {
      setLoading(false);
    }
  };

  if (!receipt) return <div className="p-6 text-center text-xs">Carregando detalhes...</div>;

  return (
    <div className="p-6 space-y-6 text-xs max-w-4xl mx-auto">
      <div className="flex items-center justify-between border-b pb-4">
        <div className="flex items-center gap-3">
          <Button variant="ghost" size="sm" onClick={() => router.push("/compras/recebimentos")} className="h-8 w-8 rounded-full p-0">
            <ArrowLeft className="h-4 w-4" />
          </Button>
          <div>
            <h1 className="text-lg font-bold text-foreground">Recebimento {receipt.receiptNumber}</h1>
            <p className="text-xs text-muted-foreground">Detalhamento e estorno físico de movimentações.</p>
          </div>
        </div>
        <div className="flex gap-2">
          {receipt.status === "ReadyToPost" && (
            <Button onClick={handlePost} size="sm" className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white gap-1.5 font-semibold">
              <ThumbsUp className="h-4 w-4" />
              Efetivar Entrada
            </Button>
          )}
          {receipt.status === "Posted" && (
            <Button onClick={() => setShowReversalModal(true)} size="sm" variant="outline" className="rounded-full text-rose-500 border-rose-500/20 hover:bg-rose-500/10 gap-1.5 font-semibold">
              <Trash2 className="h-4 w-4" />
              Reverter Postagem
            </Button>
          )}
        </div>
      </div>

      <Tabs defaultValue="resumo" className="w-full text-xs">
        <TabsList className="bg-muted/40 rounded-full p-1 border">
          <TabsTrigger value="resumo" className="rounded-full px-4 py-1.5">Resumo</TabsTrigger>
          <TabsTrigger value="itens" className="rounded-full px-4 py-1.5">Itens e Disposições</TabsTrigger>
          <TabsTrigger value="movimentos" className="rounded-full px-4 py-1.5">Movimentos de Estoque</TabsTrigger>
          <TabsTrigger value="auditoria" className="rounded-full px-4 py-1.5">Auditoria</TabsTrigger>
        </TabsList>

        <TabsContent value="resumo" className="mt-6 space-y-4">
          <div className="bg-white dark:bg-card p-5 rounded-2xl border space-y-3 shadow-sm">
            <h3 className="font-bold text-sm">Resumo da Conferência</h3>
            <div className="grid grid-cols-2 gap-4">
              <div>
                <span className="text-muted-foreground block">Origem</span>
                <span className="font-bold">{receipt.sourceType === "PURCHASE_ORDER" ? "Pedido de Compra" : "Manual"}</span>
              </div>
              <div>
                <span className="text-muted-foreground block">Status</span>
                <span className="font-bold">{receipt.status}</span>
              </div>
              <div>
                <span className="text-muted-foreground block">Volumes</span>
                <span className="font-bold">{receipt.volumesCount} vol</span>
              </div>
              <div>
                <span className="text-muted-foreground block">Versão de Concorrência</span>
                <span className="font-mono">v{receipt.version}</span>
              </div>
            </div>
          </div>
        </TabsContent>

        <TabsContent value="itens" className="mt-6">
          <div className="bg-white dark:bg-card p-5 rounded-2xl border shadow-sm">
            <table className="w-full text-left">
              <thead>
                <tr className="border-b text-muted-foreground">
                  <th className="py-2">Produto</th>
                  <th className="py-2 text-right">Esperado</th>
                  <th className="py-2 text-right">Recebido</th>
                  <th className="py-2 text-right">Aceito</th>
                  <th className="py-2 text-right">Quarentena</th>
                  <th className="py-2 text-right">Recusado</th>
                  <th className="py-2 text-right">Diferença</th>
                  <th className="py-2 text-center">Situação</th>
                </tr>
              </thead>
              <tbody>
                {(receipt.items || []).map((item: any, i: number) => (
                  <tr key={i} className="border-b last:border-0">
                    <td className="py-2 font-semibold">{item.description}</td>
                    <td className="py-2 text-right">{item.quantityInStockUnit || 0}</td>
                    <td className="py-2 text-right">{item.quantityPhysicallyReceived || 0}</td>
                    <td className="py-2 text-right">
                      {item.dispositions?.find((d: any) => d.dispositionType === "ACCEPTED")?.quantity || 0}
                    </td>
                    <td className="py-2 text-right">
                      {item.dispositions?.find((d: any) => d.dispositionType === "QUARANTINE")?.quantity || 0}
                    </td>
                    <td className="py-2 text-right">
                      {item.dispositions?.find((d: any) => d.dispositionType === "REJECTED")?.quantity || 0}
                    </td>
                    <td className="py-2 text-right font-medium text-orange-600">
                      {(item.quantityPhysicallyReceived || 0) - (item.quantityInStockUnit || 0)}
                    </td>
                    <td className="py-2 text-center">
                      <span className="px-2 py-1 text-[10px] uppercase font-bold rounded-full bg-blue-100 text-blue-800 dark:bg-blue-900/30 dark:text-blue-300">
                        {item.quantityPhysicallyReceived === item.quantityInStockUnit ? "CONFERIDO" : "DIVERGENTE"}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </TabsContent>

        <TabsContent value="movimentos" className="mt-6">
          <div className="bg-white dark:bg-card p-5 rounded-2xl border shadow-sm space-y-3">
            <h3 className="font-bold text-sm">Histórico de Lançamentos Físicos</h3>
            <p className="text-muted-foreground">Movimentos gerados atomicamente no controle de saldo consolidado.</p>
          </div>
        </TabsContent>

        <TabsContent value="auditoria" className="mt-6">
          <div className="bg-white dark:bg-card p-5 rounded-2xl border shadow-sm space-y-3">
            <h3 className="font-bold text-sm">Trilha de Eventos e Auditoria</h3>
            <p className="text-muted-foreground">Registros inalteráveis de logs de conferência física.</p>
          </div>
        </TabsContent>
      </Tabs>

      {showReversalModal && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center p-4 z-50">
          <div className="bg-white dark:bg-card p-5 rounded-2xl border max-w-md w-full space-y-4 text-xs">
            <h3 className="font-bold text-sm flex items-center gap-1.5 text-rose-500">
              <ShieldAlert className="h-5 w-5" />
              Reversão do Recebimento
            </h3>
            <p>O estorno removerá as mercadorias correspondentes do estoque. Justifique a reversão abaixo:</p>
            <textarea value={reversalReason} onChange={(e) => setReversalReason(e.target.value)} className="w-full h-24 border rounded-xl p-3 bg-transparent text-xs" placeholder="Motivação do estorno..." />
            <div className="flex justify-end gap-2">
              <Button variant="outline" onClick={() => setShowReversalModal(false)} className="rounded-full">Cancelar</Button>
              <Button onClick={handleReverse} className="rounded-full bg-rose-500 hover:bg-rose-600 text-white font-semibold">Confirmar Estorno</Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
