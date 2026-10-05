"use client";

import { useRouter } from "next/navigation";
import { useCreateSalesOrder } from "@/features/commercial/sales-orders/api";
import { Button } from "@/components/ui/button";
import { ArrowLeft } from "lucide-react";
import { SalesOrderForm } from "@/features/commercial/sales-orders/components/SalesOrderForm";

export default function NewSalesOrderPage() {
  const router = useRouter();
  const createMutation = useCreateSalesOrder();

  const handleSave = async (data: any) => {
    try {
      await createMutation.mutateAsync(data);
      router.push("/comercial/pedidos");
    } catch (e) {
      // erro tratado no hook
    }
  };

  return (
    <div className="flex flex-col h-full bg-muted/20">
      <header className="flex h-14 lg:h-[60px] items-center gap-4 border-b bg-background px-6">
        <Button variant="ghost" size="icon" onClick={() => router.back()}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <h1 className="font-semibold text-lg">Novo Pedido</h1>
      </header>

      <main className="flex-1 p-6 overflow-auto">
        <div className="max-w-5xl mx-auto">
          <SalesOrderForm 
            onSubmit={handleSave} 
            isSubmitting={createMutation.isPending} 
            onCancel={() => router.back()} 
          />
        </div>
      </main>
    </div>
  );
}
