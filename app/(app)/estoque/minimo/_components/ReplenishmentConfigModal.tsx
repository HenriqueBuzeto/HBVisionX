"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import * as z from "zod";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { ReplenishmentItem, UpsertPolicyInput } from "@/hooks/useStockReplenishment";
import { toast } from "sonner";
import { useEffect } from "react";

const policySchema = z.object({
  method: z.enum(["MANUAL", "MIN_MAX", "REORDER_POINT", "ON_DEMAND"]),
  minimumStock: z.coerce.number().min(0, "Estoque mínimo deve ser >= 0"),
  maximumStock: z.coerce.number().min(0, "Estoque máximo deve ser >= 0"),
  safetyStock: z.coerce.number().min(0, "Estoque de segurança deve ser >= 0"),
  reorderPoint: z.coerce.number().min(0, "Ponto de pedido deve ser >= 0"),
  leadTimeDays: z.coerce.number().int().min(1, "Lead time deve ser de no mínimo 1 dia"),
  reviewPeriodDays: z.coerce.number().int().min(1, "Prazo de revisão deve ser >= 1"),
  minLotSize: z.coerce.number().min(1, "Lote mínimo deve ser >= 1"),
  multipleLotSize: z.coerce.number().min(1, "Múltiplo deve ser >= 1"),
  notes: z.string().optional(),
}).refine((data) => data.maximumStock === 0 || data.maximumStock >= data.minimumStock, {
  message: "Estoque máximo não pode ser menor que o estoque mínimo",
  path: ["maximumStock"],
});

type PolicyFormData = z.infer<typeof policySchema>;

interface Props {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  item: ReplenishmentItem | null;
  onSave: (input: UpsertPolicyInput) => Promise<any>;
}

export function ReplenishmentConfigModal({ open, onOpenChange, item, onSave }: Props) {
  const {
    register,
    handleSubmit,
    setValue,
    watch,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<PolicyFormData>({
    resolver: zodResolver(policySchema),
    defaultValues: {
      method: "MIN_MAX",
      minimumStock: 0,
      maximumStock: 0,
      safetyStock: 0,
      reorderPoint: 0,
      leadTimeDays: 7,
      reviewPeriodDays: 30,
      minLotSize: 1,
      multipleLotSize: 1,
      notes: "",
    },
  });

  const method = watch("method");

  useEffect(() => {
    if (item) {
      reset({
        method: item.method || "MIN_MAX",
        minimumStock: item.minimumStock || 0,
        maximumStock: item.maximumStock || 0,
        safetyStock: item.safetyStock || 0,
        reorderPoint: item.reorderPoint || 0,
        leadTimeDays: item.leadTimeDays || 7,
        reviewPeriodDays: 30,
        minLotSize: item.minLotSize || 1,
        multipleLotSize: item.multipleLotSize || 1,
        notes: "",
      });
    }
  }, [item, reset]);

  const onSubmit = async (data: PolicyFormData) => {
    if (!item) return;
    try {
      await onSave({
        branchId: item.branchId,
        productId: item.productId,
        method: data.method,
        minimumStock: data.minimumStock,
        maximumStock: data.maximumStock,
        safetyStock: data.safetyStock,
        reorderPoint: data.reorderPoint,
        leadTimeDays: data.leadTimeDays,
        reviewPeriodDays: data.reviewPeriodDays,
        minLotSize: data.minLotSize,
        multipleLotSize: data.multipleLotSize,
        preferredSupplierId: item.preferredSupplierId,
        notes: data.notes,
        expectedVersion: item.policyVersion,
      });
      toast.success("Política de reposição salva com sucesso!");
      onOpenChange(false);
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar política de reposição");
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[650px] p-0 overflow-hidden bg-background">
        <DialogHeader className="px-6 py-4 border-b bg-muted/20">
          <DialogTitle className="text-lg font-semibold">Configurar Política de Reposição</DialogTitle>
          <p className="text-xs text-muted-foreground mt-1">
            Produto: <span className="font-medium text-foreground">{item?.productName}</span> ({item?.productSku || "Sem SKU"})
          </p>
        </DialogHeader>

        <form onSubmit={handleSubmit(onSubmit)} className="p-6 space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="method">Método de Reposição</Label>
              <Select
                value={method}
                onValueChange={(val: any) => setValue("method", val)}
              >
                <SelectTrigger id="method">
                  <SelectValue placeholder="Selecione o método" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="MIN_MAX">Mínimo / Máximo (Sugerir até o teto ao atingir mínimo)</SelectItem>
                  <SelectItem value="REORDER_POINT">Ponto de Pedido (Demanda × Lead Time + Segurança)</SelectItem>
                  <SelectItem value="MANUAL">Manual (Parâmetros operacionais manuais)</SelectItem>
                  <SelectItem value="ON_DEMAND">Sob Encomenda (Compra vinculada a ordens de serviço)</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="minimumStock">Estoque Mínimo</Label>
              <Input
                id="minimumStock"
                type="number"
                step="any"
                {...register("minimumStock")}
              />
              {errors.minimumStock && <p className="text-xs text-destructive">{errors.minimumStock.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="maximumStock">Estoque Máximo</Label>
              <Input
                id="maximumStock"
                type="number"
                step="any"
                {...register("maximumStock")}
              />
              {errors.maximumStock && <p className="text-xs text-destructive">{errors.maximumStock.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="safetyStock">Estoque de Segurança</Label>
              <Input
                id="safetyStock"
                type="number"
                step="any"
                {...register("safetyStock")}
              />
              {errors.safetyStock && <p className="text-xs text-destructive">{errors.safetyStock.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="reorderPoint">Ponto de Pedido (Gatilho)</Label>
              <Input
                id="reorderPoint"
                type="number"
                step="any"
                {...register("reorderPoint")}
              />
              {errors.reorderPoint && <p className="text-xs text-destructive">{errors.reorderPoint.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="leadTimeDays">Lead Time (Dias de Entrega)</Label>
              <Input
                id="leadTimeDays"
                type="number"
                {...register("leadTimeDays")}
              />
              {errors.leadTimeDays && <p className="text-xs text-destructive">{errors.leadTimeDays.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="reviewPeriodDays">Prazo de Revisão (Dias)</Label>
              <Input
                id="reviewPeriodDays"
                type="number"
                {...register("reviewPeriodDays")}
              />
              {errors.reviewPeriodDays && <p className="text-xs text-destructive">{errors.reviewPeriodDays.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="minLotSize">Lote Mínimo de Compra</Label>
              <Input
                id="minLotSize"
                type="number"
                step="any"
                {...register("minLotSize")}
              />
              {errors.minLotSize && <p className="text-xs text-destructive">{errors.minLotSize.message}</p>}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="multipleLotSize">Múltiplo de Embalagem</Label>
              <Input
                id="multipleLotSize"
                type="number"
                step="any"
                {...register("multipleLotSize")}
              />
              {errors.multipleLotSize && <p className="text-xs text-destructive">{errors.multipleLotSize.message}</p>}
            </div>

            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="notes">Anotações Internas de Suprimentos</Label>
              <Textarea
                id="notes"
                placeholder="Ex: Fornecedor só despacha caixas com 5 unidades nas terças-feiras..."
                rows={2}
                {...register("notes")}
              />
            </div>
          </div>

          <DialogFooter className="pt-4 border-t">
            <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
              Cancelar
            </Button>
            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? "Salvando..." : "Salvar Política"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
