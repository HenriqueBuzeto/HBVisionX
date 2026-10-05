"use client";

import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Plus, Trash2 } from "lucide-react";
import type { SalesOrderDetails } from "../types";
import { CustomerSelect } from "./CustomerSelect";
import { SellerSelect } from "@/features/commercial/quotes/components/SellerSelect";

interface SalesOrderFormProps {
  initialData?: SalesOrderDetails;
  onSubmit: (data: any) => void;
  isSubmitting: boolean;
  onCancel: () => void;
  readOnly?: boolean;
}

export function SalesOrderForm({ initialData, onSubmit, isSubmitting, onCancel, readOnly }: SalesOrderFormProps) {
  const [notes, setNotes] = useState(initialData?.notes || "");
  const [customerId, setCustomerId] = useState(initialData?.customerId || ""); // Mocking customer id usage
  const [items, setItems] = useState<any[]>(initialData?.items || []);

  const addItem = () => {
    if (readOnly) return;
    setItems([...items, { itemType: "PRODUCT", description: "", quantity: 1, unitPrice: 0 }]);
  };

  const updateItem = (index: number, field: string, value: any) => {
    if (readOnly) return;
    const newItems = [...items];
    newItems[index] = { ...newItems[index], [field]: value };
    setItems(newItems);
  };

  const removeItem = (index: number) => {
    if (readOnly) return;
    setItems(items.filter((_, i) => i !== index));
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    onSubmit({
      branchId: "00000000-0000-0000-0000-000000000000", // mock branch
      customerId: customerId || null,
      notes,
      items
    });
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      <Card>
        <CardHeader>
          <CardTitle>Dados Gerais</CardTitle>
        </CardHeader>
        <CardContent className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label>Cliente</Label>
              <CustomerSelect 
                value={customerId} 
                onValueChange={setCustomerId} 
                disabled={readOnly}
              />
            </div>
            <div className="space-y-2">
              <Label>Observações</Label>
              <Textarea 
                value={notes} 
                onChange={(e) => setNotes(e.target.value)} 
                disabled={readOnly}
                placeholder="Observações do pedido" 
              />
            </div>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader className="flex flex-row items-center justify-between">
          <CardTitle>Itens do Pedido</CardTitle>
          {!readOnly && (
            <Button type="button" variant="outline" size="sm" onClick={addItem}>
              <Plus className="mr-2 h-4 w-4" />
              Adicionar Item
            </Button>
          )}
        </CardHeader>
        <CardContent>
          {items.length === 0 ? (
            <div className="text-center text-muted-foreground p-4">Nenhum item adicionado.</div>
          ) : (
            <div className="space-y-4">
              {items.map((item, index) => (
                <div key={index} className="flex gap-4 items-end border p-4 rounded-lg bg-muted/10">
                  <div className="flex-1 space-y-2">
                    <Label>Descrição</Label>
                    <Input 
                      value={item.description} 
                      onChange={(e) => updateItem(index, "description", e.target.value)} 
                      disabled={readOnly}
                      required
                    />
                  </div>
                  <div className="w-24 space-y-2">
                    <Label>Qtd</Label>
                    <Input 
                      type="number" 
                      min="1" 
                      value={item.quantity} 
                      onChange={(e) => updateItem(index, "quantity", Number(e.target.value))} 
                      disabled={readOnly}
                      required
                    />
                  </div>
                  <div className="w-32 space-y-2">
                    <Label>Preço Unit.</Label>
                    <Input 
                      type="number" 
                      step="0.01" 
                      value={item.unitPrice} 
                      onChange={(e) => updateItem(index, "unitPrice", Number(e.target.value))} 
                      disabled={readOnly}
                      required
                    />
                  </div>
                  {!readOnly && (
                    <Button type="button" variant="ghost" size="icon" className="text-destructive" onClick={() => removeItem(index)}>
                      <Trash2 className="h-4 w-4" />
                    </Button>
                  )}
                </div>
              ))}
            </div>
          )}
        </CardContent>
      </Card>

      <div className="flex justify-end gap-2">
        <Button type="button" variant="outline" onClick={onCancel}>
          Voltar
        </Button>
        {!readOnly && (
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? "Salvando..." : "Salvar Pedido"}
          </Button>
        )}
      </div>
    </form>
  );
}
