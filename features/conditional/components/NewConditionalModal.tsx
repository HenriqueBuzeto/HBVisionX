"use client";

import { useState, useCallback } from "react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { useConditional } from "../ConditionalContext";
import { Plus, Trash2 } from "lucide-react";

type NewConditionalModalProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function NewConditionalModal({ open, onOpenChange }: NewConditionalModalProps) {
  const { branches, customers, users, products, createOrder } = useConditional();
  const [originBranchId, setOriginBranchId] = useState("");
  const [destinationBranchId, setDestinationBranchId] = useState("");
  const [customerId, setCustomerId] = useState("");
  const [dueDate, setDueDate] = useState("");
  const [notes, setNotes] = useState("");
  const [responsibleUserId, setResponsibleUserId] = useState("");
  const [items, setItems] = useState<Array<{ productId: string; quantity: number }>>([]);
  const [selectedProductId, setSelectedProductId] = useState("");
  const [selectedQuantity, setSelectedQuantity] = useState(1);

  const reset = useCallback(() => {
    setOriginBranchId("");
    setDestinationBranchId("");
    setCustomerId("");
    setDueDate("");
    setNotes("");
    setResponsibleUserId("");
    setItems([]);
    setSelectedProductId("");
    setSelectedQuantity(1);
  }, []);

  const handleAddItem = () => {
    if (!selectedProductId || selectedQuantity < 1) return;
    const existing = items.find((i) => i.productId === selectedProductId);
    if (existing) {
      setItems((prev) =>
        prev.map((i) =>
          i.productId === selectedProductId
            ? { ...i, quantity: i.quantity + selectedQuantity }
            : i
        )
      );
    } else {
      setItems((prev) => [...prev, { productId: selectedProductId, quantity: selectedQuantity }]);
    }
    setSelectedProductId("");
    setSelectedQuantity(1);
  };

  const handleRemoveItem = (productId: string) => {
    setItems((prev) => prev.filter((i) => i.productId !== productId));
  };

  const handleSubmit = () => {
    if (!originBranchId || !destinationBranchId || !responsibleUserId || items.length === 0) return;
    createOrder({
      originBranchId,
      destinationBranchId,
      customerId: customerId || undefined,
      dueDate: dueDate || undefined,
      notes: notes || undefined,
      responsibleUserId,
      items,
    });
    reset();
    onOpenChange(false);
  };

  const selectClass =
    "h-10 w-full rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring";
  const inputClass =
    "h-10 w-full rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring";

  return (
    <Dialog open={open} onOpenChange={(o) => { if (!o) reset(); onOpenChange(o); }}>
      <DialogContent className="max-h-[90vh] max-w-2xl overflow-y-auto">
        <DialogHeader>
          <DialogTitle>Novo Condicional</DialogTitle>
          <DialogDescription>
            Preencha os dados para criar um novo condicional entre filiais. Os itens serão
            reservados na filial de origem.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-foreground">
                Filial origem *
              </label>
              <select
                value={originBranchId}
                onChange={(e) => setOriginBranchId(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione</option>
                {branches.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-sm font-medium text-foreground">
                Filial destino *
              </label>
              <select
                value={destinationBranchId}
                onChange={(e) => setDestinationBranchId(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione</option>
                {branches.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-foreground">Cliente</label>
              <select
                value={customerId}
                onChange={(e) => setCustomerId(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione</option>
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-sm font-medium text-foreground">
                Responsável *
              </label>
              <select
                value={responsibleUserId}
                onChange={(e) => setResponsibleUserId(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione</option>
                {users.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.name}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-foreground">
                Prazo de retorno
              </label>
              <input
                type="date"
                value={dueDate}
                onChange={(e) => setDueDate(e.target.value)}
                className={inputClass}
              />
            </div>
          </div>

          <div>
            <label className="mb-1 block text-sm font-medium text-foreground">Observações</label>
            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              rows={2}
              className="w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
              placeholder="Motivo, previsão, etc."
            />
          </div>

          <div className="rounded-lg border border-border p-4">
            <p className="mb-3 text-sm font-medium text-foreground">Itens do condicional *</p>
            <div className="flex gap-2">
              <select
                value={selectedProductId}
                onChange={(e) => setSelectedProductId(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione produto</option>
                {products.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.code} — {p.name} — R$ {p.saleValue.toFixed(2)}
                  </option>
                ))}
              </select>
              <input
                type="number"
                min={1}
                value={selectedQuantity}
                onChange={(e) => setSelectedQuantity(parseInt(e.target.value, 10) || 1)}
                className="h-10 w-20 rounded-lg border border-input bg-background px-3 text-sm"
              />
              <Button type="button" variant="outline" onClick={handleAddItem}>
                <Plus className="h-4 w-4" />
              </Button>
            </div>
            {items.length > 0 && (
              <ul className="mt-3 space-y-2">
                {items.map((item) => {
                  const product = products.find((p) => p.id === item.productId);
                  return (
                    <li
                      key={item.productId}
                      className="flex items-center justify-between rounded-lg bg-muted/50 px-3 py-2 text-sm"
                    >
                      <span>
                        {product?.code} — {product?.name} × {item.quantity}
                      </span>
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon"
                        onClick={() => handleRemoveItem(item.productId)}
                      >
                        <Trash2 className="h-4 w-4 text-destructive" />
                      </Button>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            Cancelar
          </Button>
          <Button
            onClick={handleSubmit}
            disabled={
              !originBranchId ||
              !destinationBranchId ||
              !responsibleUserId ||
              items.length === 0
            }
          >
            Criar condicional
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
