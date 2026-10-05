import React, { useEffect, useState } from "react";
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
import { Checkbox } from "@/components/ui/checkbox";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { toast } from "sonner";

export interface AddProductSupplierDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  productId: string;
  productName: string;
  canViewCost?: boolean;
  onSuccess: () => void;
}

export const AddProductSupplierDialog: React.FC<AddProductSupplierDialogProps> = ({
  open,
  onOpenChange,
  productId,
  productName,
  canViewCost = true,
  onSuccess
}) => {
  const [suppliers, setSuppliers] = useState<Array<{ id: string; name: string }>>([]);
  const [supplierId, setSupplierId] = useState<string>("");
  const [supplierProductCode, setSupplierProductCode] = useState<string>("");
  const [supplierReference, setSupplierReference] = useState<string>("");
  const [lastCost, setLastCost] = useState<string>("");
  const [leadTimeDays, setLeadTimeDays] = useState<string>("7");
  const [isPreferred, setIsPreferred] = useState<boolean>(false);
  const [notes, setNotes] = useState<string>("");
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [loadingSuppliers, setLoadingSuppliers] = useState<boolean>(false);

  useEffect(() => {
    if (open) {
      setLoadingSuppliers(true);
      fetch("/api/cadastros/fornecedores?pageSize=100")
        .then((res) => (res.ok ? res.json() : { items: [] }))
        .then((data) => {
          const list = data.items || data || [];
          setSuppliers(list.map((s: any) => ({ id: s.id, name: s.data?.razaoSocial || s.data?.nomeFantasia || s.nome || s.name || "Fornecedor" })));
        })
        .catch(() => setSuppliers([]))
        .finally(() => setLoadingSuppliers(false));
    }
  }, [open]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!supplierId) {
      toast.error("Selecione o fornecedor");
      return;
    }

    const costNum = lastCost ? Number(lastCost.replace(",", ".")) : null;
    const leadTimeNum = leadTimeDays ? parseInt(leadTimeDays, 10) : null;

    setIsSubmitting(true);
    try {
      const res = await fetch(`/api/cadastros/produtos/${encodeURIComponent(productId)}/suppliers`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          supplierId,
          supplierProductCode: supplierProductCode.trim() || undefined,
          supplierReference: supplierReference.trim() || undefined,
          lastCost: costNum,
          leadTimeDays: leadTimeNum,
          isPreferred,
          notes: notes.trim() || undefined
        })
      });

      const data = await res.json().catch(() => null);

      if (!res.ok) {
        throw new Error(data?.message || `Erro ${res.status}: Não foi possível vincular fornecedor`);
      }

      toast.success("Fornecedor vinculado com sucesso!");
      onOpenChange(false);
      setSupplierId("");
      setSupplierProductCode("");
      setSupplierReference("");
      setLastCost("");
      onSuccess();
    } catch (err: any) {
      toast.error("Falha ao vincular fornecedor", {
        description: err?.message || "Ocorreu um erro ao salvar o relacionamento"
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
            <DialogTitle>Vincular Fornecedor Homologado</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1">
              Homologação de fornecedor parceiro para{" "}
              <strong className="text-foreground">{productName}</strong>.
            </DialogDescription>
          </DialogHeader>

          <div className="mt-4 space-y-3.5 text-xs">
            <div>
              <label className="font-semibold text-foreground block mb-1">Parceiro Fornecedor</label>
              <Select value={supplierId} onValueChange={setSupplierId} disabled={isSubmitting || loadingSuppliers}>
                <SelectTrigger className="h-9">
                  <SelectValue placeholder={loadingSuppliers ? "Carregando parceiros..." : "Selecione o fornecedor"} />
                </SelectTrigger>
                <SelectContent>
                  {suppliers.map((s) => (
                    <SelectItem key={s.id} value={s.id}>
                      {s.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="font-semibold text-foreground block mb-1">Cód. no Fornecedor (SKU)</label>
                <Input
                  placeholder="Ex.: FORN-1234"
                  value={supplierProductCode}
                  onChange={(e) => setSupplierProductCode(e.target.value)}
                  disabled={isSubmitting}
                  className="h-9 font-mono"
                />
              </div>

              <div>
                <label className="font-semibold text-foreground block mb-1">Lead Time (Dias)</label>
                <Input
                  type="number"
                  min="0"
                  placeholder="Ex.: 7"
                  value={leadTimeDays}
                  onChange={(e) => setLeadTimeDays(e.target.value)}
                  disabled={isSubmitting}
                  className="h-9"
                />
              </div>
            </div>

            {canViewCost ? (
              <div>
                <label className="font-semibold text-foreground block mb-1">Último Custo de Compra (R$)</label>
                <Input
                  type="number"
                  step="0.01"
                  min="0"
                  placeholder="0,00"
                  value={lastCost}
                  onChange={(e) => setLastCost(e.target.value)}
                  disabled={isSubmitting}
                  className="h-9 font-mono"
                />
              </div>
            ) : null}

            <div>
              <label className="font-semibold text-foreground block mb-1">Referência / Catálogo (Opcional)</label>
              <Input
                placeholder="Ex.: Catálogo 2026 / Linha Premium"
                value={supplierReference}
                onChange={(e) => setSupplierReference(e.target.value)}
                disabled={isSubmitting}
                className="h-9"
              />
            </div>

            <div className="flex items-center space-x-2 pt-1">
              <Checkbox
                id="isPreferred"
                checked={isPreferred}
                onCheckedChange={(checked) => setIsPreferred(Boolean(checked))}
                disabled={isSubmitting}
              />
              <label htmlFor="isPreferred" className="text-xs font-medium leading-none cursor-pointer">
                Definir como fornecedor preferencial deste produto
              </label>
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
              {isSubmitting ? "Vinculando..." : "Salvar Fornecedor"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};
