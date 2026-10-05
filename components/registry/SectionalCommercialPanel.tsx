import React, { useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  updateCommercialSchema,
  type UpdateCommercialFormValues
} from "@/features/registry/entities/produtos/sectionalSchemas";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Check, X, Loader2, DollarSign, Percent, TrendingUp } from "lucide-react";
import type { ProdutoPrecoCustos } from "@/features/registry/entities/produtos/types";
import {
  calculateProductFinancials,
  formatBrlCurrency
} from "@/lib/utils/productFinancials";

interface SectionalCommercialPanelProps {
  productId: string;
  version: number;
  pricingData?: ProdutoPrecoCustos | null;
  isEditing: boolean;
  onStartEdit: () => void;
  onCancelEdit: () => void;
  onSave: (payload: any) => Promise<void>;
  canManagePricing: boolean;
  canViewCost: boolean;
}

export const SectionalCommercialPanel: React.FC<SectionalCommercialPanelProps> = ({
  productId,
  version,
  pricingData,
  isEditing,
  onStartEdit,
  onCancelEdit,
  onSave,
  canManagePricing,
  canViewCost
}) => {
  const currentPrice = pricingData?.precoVenda ?? 0;
  const currentCost = canViewCost ? (pricingData?.custo ?? null) : null;

  const {
    register,
    handleSubmit,
    watch,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<UpdateCommercialFormValues>({
    resolver: zodResolver(updateCommercialSchema),
    defaultValues: {
      price: currentPrice,
      cost: currentCost,
      version
    }
  });

  React.useEffect(() => {
    reset({
      price: currentPrice,
      cost: currentCost,
      version
    });
  }, [currentPrice, currentCost, version, reset]);

  // Real-time live recalculation during form editing
  const watchedPrice = watch("price");
  const watchedCost = watch("cost");

  const liveFinancials = useMemo(() => {
    return calculateProductFinancials({
      price: typeof watchedPrice === "number" && !isNaN(watchedPrice) ? watchedPrice : 0,
      cost: canViewCost && typeof watchedCost === "number" && !isNaN(watchedCost) ? watchedCost : null,
      canViewCost
    });
  }, [watchedPrice, watchedCost, canViewCost]);

  const readFinancials = useMemo(() => {
    return calculateProductFinancials({
      price: currentPrice,
      cost: currentCost,
      canViewCost
    });
  }, [currentPrice, currentCost, canViewCost]);

  const onSubmit = async (values: UpdateCommercialFormValues) => {
    const payload: any = {
      price: values.price,
      version
    };
    if (canViewCost && values.cost != null && !isNaN(values.cost)) {
      payload.cost = values.cost;
    }
    await onSave(payload);
  };

  if (isEditing) {
    return (
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" data-testid="form-commercial-editing">
        <div className="flex items-center justify-between border-b border-border/80 pb-3">
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-primary">
            <DollarSign className="h-4 w-4" />
            <span>Editando Preço e Custos Comerciais</span>
          </div>
          <div className="flex items-center gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              className="h-8 gap-1 text-xs"
              onClick={() => {
                reset();
                onCancelEdit();
              }}
              disabled={isSubmitting}
            >
              <X className="h-3.5 w-3.5" />
              Cancelar
            </Button>
            <Button
              type="submit"
              size="sm"
              className="h-8 gap-1 text-xs font-semibold"
              disabled={isSubmitting}
            >
              {isSubmitting ? (
                <>
                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                  Salvando...
                </>
              ) : (
                <>
                  <Check className="h-3.5 w-3.5" />
                  Salvar Comercial
                </>
              )}
            </Button>
          </div>
        </div>

        <div className="grid gap-4 md:grid-cols-2">
          {/* Entradas de Preço e Custo */}
          <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Formação de Valores (R$)
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Preço de Venda (Balcão) <span className="text-destructive">*</span>
              </label>
              <Input
                type="number"
                step="0.01"
                {...register("price", { valueAsNumber: true })}
                placeholder="0.00"
                className="h-8 text-xs font-mono font-bold"
                disabled={isSubmitting}
              />
              {errors.price && (
                <span className="text-[11px] text-destructive mt-0.5 block">
                  {errors.price.message}
                </span>
              )}
            </div>

            {canViewCost ? (
              <div>
                <label className="text-xs font-medium text-foreground block mb-1">
                  Custo de Reposição / Aquisição
                </label>
                <Input
                  type="number"
                  step="0.01"
                  {...register("cost", { valueAsNumber: true })}
                  placeholder="Deixe em branco se não informado"
                  className="h-8 text-xs font-mono"
                  disabled={isSubmitting}
                />
                {errors.cost && (
                  <span className="text-[11px] text-destructive mt-0.5 block">
                    {errors.cost.message}
                  </span>
                )}
              </div>
            ) : (
              <div className="rounded-lg border border-border bg-muted/20 p-2.5 text-xs text-muted-foreground">
                Custo de aquisição protegido por permissão de acesso comercial (RBAC).
              </div>
            )}
          </div>

          {/* Live Preview dos Indicadores Recalculados */}
          <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Simulação de Margem & Retorno
            </div>

            <div className="grid grid-cols-2 gap-3 text-xs">
              <div className="rounded-lg border border-border/60 bg-muted/20 p-2.5">
                <span className="text-muted-foreground block text-[10px] uppercase font-bold">Margem de Lucro</span>
                <span className="text-base font-bold text-foreground tabular-nums">
                  {liveFinancials.marginFormatted}
                </span>
                <span className="text-[10px] text-muted-foreground block mt-0.5">
                  Lucro Bruto: {liveFinancials.profitFormatted}
                </span>
              </div>

              <div className="rounded-lg border border-border/60 bg-muted/20 p-2.5">
                <span className="text-muted-foreground block text-[10px] uppercase font-bold">Markup</span>
                <span className="text-base font-bold text-foreground tabular-nums">
                  {liveFinancials.markupFormatted}
                </span>
                <span className="text-[10px] text-muted-foreground block mt-0.5">
                  Sobre o custo de compra
                </span>
              </div>
            </div>
          </div>
        </div>
      </form>
    );
  }

  // MODO LEITURA DENSO
  return (
    <div className="space-y-4" data-testid="section-commercial-read">
      <div className="flex items-center justify-between border-b border-black/[0.04] dark:border-white/[0.04] pb-2">
        <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground flex items-center gap-1.5">
          <DollarSign className="h-3.5 w-3.5 text-primary" />
          <span>Formação de Preço e Margens Comerciais</span>
        </div>
        {canManagePricing && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="h-7 text-xs font-semibold gap-1"
            onClick={onStartEdit}
          >
            Editar Comercial
          </Button>
        )}
      </div>

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {/* Card Preço Venda */}
        <div className="rounded-xl border border-emerald-500/20 bg-emerald-500/[0.02] p-4">
          <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-emerald-600 dark:text-emerald-400">
            <span>Preço de Venda</span>
            <TrendingUp className="h-4 w-4" />
          </div>
          <div className="mt-2 text-2xl font-black text-foreground tracking-tight tabular-nums">
            {readFinancials.priceFormatted}
          </div>
          <p className="mt-1 text-[10px] text-muted-foreground">Preço base de tabela praticado no balcão.</p>
        </div>

        {/* Card Custo */}
        <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4">
          <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
            <span>Custo de Aquisição</span>
            <DollarSign className="h-4 w-4 text-muted-foreground" />
          </div>
          <div className="mt-2 text-2xl font-black text-foreground tracking-tight tabular-nums">
            {readFinancials.costFormatted}
          </div>
          <p className="mt-1 text-[10px] text-muted-foreground">Custo autorizado de reposição do cadastro.</p>
        </div>

        {/* Card Margem */}
        <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4">
          <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
            <span>Margem de Lucro</span>
            <Percent className="h-4 w-4 text-muted-foreground" />
          </div>
          <div className="mt-2 text-2xl font-black text-foreground tracking-tight tabular-nums">
            {readFinancials.marginFormatted}
          </div>
          <p className="mt-1 text-[10px] text-muted-foreground">Lucro bruto: {readFinancials.profitFormatted}</p>
        </div>

        {/* Card Markup */}
        <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4">
          <div className="flex items-center justify-between text-[10px] font-bold uppercase tracking-wider text-muted-foreground">
            <span>Markup Multiplicador</span>
            <Percent className="h-4 w-4 text-muted-foreground" />
          </div>
          <div className="mt-2 text-2xl font-black text-foreground tracking-tight tabular-nums">
            {readFinancials.markupFormatted}
          </div>
          <p className="mt-1 text-[10px] text-muted-foreground">Fator sobre o custo de compra.</p>
        </div>
      </div>
    </div>
  );
};
