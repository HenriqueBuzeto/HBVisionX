import React, { useState } from "react";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { toast } from "sonner";

export interface StockAdjustmentDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  productId: string;
  productName: string;
  sku?: string;
  branches: Array<{ id: string; name: string }>;
  onSuccess: () => void;
}

const REASON_OPTIONS = [
  { value: "INVENTORY_COUNT", label: "Contagem de Inventário" },
  { value: "DAMAGED", label: "Avaria / Quebra" },
  { value: "EXPIRED", label: "Vencimento / Validade" },
  { value: "INTERNAL_USE", label: "Consumo Interno / Mostruário" },
  { value: "CORRECTION", label: "Correção de Lançamento" },
  { value: "OTHER", label: "Outros" }
];

export const StockAdjustmentDialog: React.FC<StockAdjustmentDialogProps> = ({
  open,
  onOpenChange,
  productId,
  productName,
  sku,
  branches,
  onSuccess
}) => {
  const [branchId, setBranchId] = useState<string>(branches[0]?.id || "");
  const [targetPhysicalQty, setTargetPhysicalQty] = useState<string>("");
  const [reasonCode, setReasonCode] = useState<string>("INVENTORY_COUNT");
  const [notes, setNotes] = useState<string>("");
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);

  // Sync default branch
  React.useEffect(() => {
    if (branches.length > 0 && !branchId) {
      setBranchId(branches[0].id);
    }
  }, [branches, branchId]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!branchId) {
      toast.error("Selecione a filial");
      return;
    }

    const qty = Number(String(targetPhysicalQty).replace(",", "."));
    if (!Number.isFinite(qty) || qty < 0) {
      toast.error("Informe uma quantidade física válida (>= 0)");
      return;
    }

    if (!reasonCode) {
      toast.error("Selecione o motivo do ajuste");
      return;
    }

    setIsSubmitting(true);
    try {
      const res = await fetch("/api/stock/adjustments", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          branchId,
          warehouseId: branchId, // Standard primary warehouse per branch in v1/v2
          productId,
          targetPhysicalQuantity: qty,
          reasonCode,
          notes: notes.trim() || undefined
        })
      });

      const data = await res.json().catch(() => null);

      if (!res.ok) {
        throw new Error(data?.message || `Erro ${res.status}: Não foi possível processar o ajuste`);
      }

      toast.success("Ajuste de estoque lançado com sucesso!");
      onOpenChange(false);
      setTargetPhysicalQty("");
      setNotes("");
      onSuccess();
    } catch (err: any) {
      toast.error("Falha ao criar ajuste", {
        description: err?.message || "Ocorreu um erro ao comunicar com o Ledger V2"
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(v) => !isSubmitting && onOpenChange(v)}>
      <DialogContent className="max-w-md">
        <form onSubmit={handleSubmit}>
          <DialogHeader>
            <DialogTitle>Novo Ajuste de Estoque</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1">
              Lançamento oficial via Ledger V2 para{" "}
              <strong className="text-foreground">{productName}</strong>
              {sku ? ` (${sku})` : ""}.
            </DialogDescription>
          </DialogHeader>

          <div className="mt-4 space-y-3.5 text-xs">
            <div>
              <label className="font-semibold text-foreground block mb-1">Filial / Depósito</label>
              <Select value={branchId} onValueChange={setBranchId} disabled={isSubmitting}>
                <SelectTrigger className="h-9">
                  <SelectValue placeholder="Selecione a filial" />
                </SelectTrigger>
                <SelectContent>
                  {branches.map((b) => (
                    <SelectItem key={b.id} value={b.id}>
                      {b.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div>
              <label className="font-semibold text-foreground block mb-1">
                Nova Quantidade Física Alvo (Saldo Real Contado)
              </label>
              <Input
                type="number"
                step="any"
                min="0"
                placeholder="Ex.: 10"
                value={targetPhysicalQty}
                onChange={(e) => setTargetPhysicalQty(e.target.value)}
                disabled={isSubmitting}
                className="h-9 font-mono"
                required
              />
              <span className="text-[10px] text-muted-foreground mt-0.5 block">
                O Ledger calculará o delta automaticamente em relação ao saldo atual.
              </span>
            </div>

            <div>
              <label className="font-semibold text-foreground block mb-1">Motivo / Razão do Ajuste</label>
              <Select value={reasonCode} onValueChange={setReasonCode} disabled={isSubmitting}>
                <SelectTrigger className="h-9">
                  <SelectValue placeholder="Selecione o motivo" />
                </SelectTrigger>
                <SelectContent>
                  {REASON_OPTIONS.map((r) => (
                    <SelectItem key={r.value} value={r.value}>
                      {r.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div>
              <label className="font-semibold text-foreground block mb-1">
                Justificativa / Observações (Opcional)
              </label>
              <Textarea
                placeholder="Detalhes ou número do documento de conferência..."
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                disabled={isSubmitting}
                className="text-xs min-h-[60px]"
              />
            </div>
          </div>

          <DialogFooter className="mt-5 flex items-center justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={isSubmitting}
              onClick={() => onOpenChange(false)}
            >
              Cancelar
            </Button>
            <Button type="submit" size="sm" disabled={isSubmitting}>
              {isSubmitting ? "Gravando no Ledger..." : "Confirmar Ajuste"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};
