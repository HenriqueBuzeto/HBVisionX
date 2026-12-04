"use client";

import { useState, use } from "react";
import { useRouter } from "next/navigation";
import { useSalesOrder, useUpdateSalesOrder, useConvertSalesOrderToSale, useCancelSalesOrder } from "@/features/commercial/sales-orders/api";
import { Button } from "@/components/ui/button";
import { ArrowLeft, Trash2, CheckCircle } from "lucide-react";
import { SalesOrderForm } from "@/features/commercial/sales-orders/components/SalesOrderForm";
import { Badge } from "@/components/ui/badge";
import { SalesOrderStatusMap } from "@/features/commercial/constants/statusMappings";

export default function EditSalesOrderPage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  const router = useRouter();
  const { id } = params;

  const { data: order, isLoading, isError } = useSalesOrder(id);
  const updateMutation = useUpdateSalesOrder();
  const convertMutation = useConvertSalesOrderToSale();
  const cancelMutation = useCancelSalesOrder();

  if (isLoading) return <div className="p-8 text-center text-muted-foreground">Carregando pedido...</div>;
  if (isError || !order) return <div className="p-8 text-center text-destructive">Erro ao carregar pedido.</div>;

  const handleSave = async (data: any) => {
    try {
      await updateMutation.mutateAsync({ id, payload: { ...data, version: order.version } });
      router.push("/comercial/pedidos");
    } catch (e) {
      // erro tratado no hook
    }
  };

  const handleConvert = async () => {
    if (!confirm("Deseja realmente converter este pedido em uma venda?")) return;
    try {
      const saleId = await convertMutation.mutateAsync({ id, version: order.version });
      router.push(`/comercial/vendas/${saleId}`);
    } catch (e) { }
  };

  const handleCancel = async () => {
    const reason = prompt("Motivo do cancelamento:");
    if (!reason) return;
    try {
      await cancelMutation.mutateAsync({ id, reason });
      router.push("/comercial/pedidos");
    } catch (e) { }
  };

  const statusMapping = SalesOrderStatusMap[order.status.toLowerCase()] || { label: order.status, variant: "outline" };

  return (
    <div className="flex flex-col h-full bg-muted/20">
      <header className="flex h-14 lg:h-[60px] items-center gap-4 border-b bg-background px-6">
        <Button variant="ghost" size="icon" onClick={() => router.back()}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex flex-col">
          <h1 className="font-semibold text-lg flex items-center gap-2">
            Pedido #{order.orderNumber}
            <Badge variant={statusMapping.variant}>{statusMapping.label}</Badge>
          </h1>
        </div>
        <div className="ml-auto flex items-center gap-2">
          {order.status === "draft" && (
            <Button variant="destructive" onClick={handleCancel} disabled={cancelMutation.isPending}>
              <Trash2 className="mr-2 h-4 w-4" />
              Cancelar
            </Button>
          )}
          {order.status === "confirmed" && (
            <Button onClick={handleConvert} disabled={convertMutation.isPending}>
              <CheckCircle className="mr-2 h-4 w-4" />
              Converter em Venda
            </Button>
          )}
        </div>
      </header>

      <main className="flex-1 p-6 overflow-auto">
        <div className="max-w-5xl mx-auto">
          <SalesOrderForm 
            initialData={order} 
            onSubmit={handleSave} 
            isSubmitting={updateMutation.isPending} 
            onCancel={() => router.back()} 
            readOnly={order.status !== "draft"}
          />
        </div>
      </main>
    </div>
  );
}
