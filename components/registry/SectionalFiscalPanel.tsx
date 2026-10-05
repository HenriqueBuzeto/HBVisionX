import React from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  updateFiscalSchema,
  type UpdateFiscalFormValues
} from "@/features/registry/entities/produtos/sectionalSchemas";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { Check, X, Loader2, ShieldCheck, ShoppingBag } from "lucide-react";
import type { ProdutoFiscal } from "@/features/registry/entities/produtos/types";
import {
  formatOrigemMercadoria,
  ORIGEM_MERCADORIA_MAP
} from "@/lib/utils/productFinancials";

interface SectionalFiscalPanelProps {
  productId: string;
  version: number;
  fiscalData?: ProdutoFiscal | null;
  isEditing: boolean;
  onStartEdit: () => void;
  onCancelEdit: () => void;
  onSave: (payload: any) => Promise<void>;
  canEdit: boolean;
}

export const SectionalFiscalPanel: React.FC<SectionalFiscalPanelProps> = ({
  productId,
  version,
  fiscalData,
  isEditing,
  onStartEdit,
  onCancelEdit,
  onSave,
  canEdit
}) => {
  const originCode = fiscalData?.originCode ?? (fiscalData?.origemProduto ? parseInt(fiscalData.origemProduto, 10) : 0);

  const {
    register,
    handleSubmit,
    setValue,
    watch,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<UpdateFiscalFormValues>({
    resolver: zodResolver(updateFiscalSchema),
    defaultValues: {
      ncm: fiscalData?.ncm || "",
      cest: fiscalData?.cest || "",
      originCode: isNaN(originCode) ? 0 : originCode,
      taxUnit: fiscalData?.taxUnit || "UN",
      cfopSaidaInterna: fiscalData?.cfopSaidaInterna || fiscalData?.cfopPadrao || "5.102",
      version
    }
  });

  React.useEffect(() => {
    const orig = fiscalData?.originCode ?? (fiscalData?.origemProduto ? parseInt(fiscalData.origemProduto, 10) : 0);
    reset({
      ncm: fiscalData?.ncm || "",
      cest: fiscalData?.cest || "",
      originCode: isNaN(orig) ? 0 : orig,
      taxUnit: fiscalData?.taxUnit || "UN",
      cfopSaidaInterna: fiscalData?.cfopSaidaInterna || fiscalData?.cfopPadrao || "5.102",
      version
    });
  }, [fiscalData, version, reset]);

  const onSubmit = async (values: UpdateFiscalFormValues) => {
    const payload = {
      ncm: values.ncm?.trim() || null,
      cest: values.cest?.trim() || null,
      originCode: values.originCode != null ? Number(values.originCode) : 0,
      taxUnit: values.taxUnit?.trim() || "UN",
      cfopSaidaInterna: values.cfopSaidaInterna?.trim() || "5.102",
      version
    };
    await onSave(payload);
  };

  if (isEditing) {
    return (
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" data-testid="form-fiscal-editing">
        <div className="flex items-center justify-between border-b border-border/80 pb-3">
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-primary">
            <ShieldCheck className="h-4 w-4" />
            <span>Editando Classificação Fiscal Permanente</span>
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
                  Salvar Fiscal
                </>
              )}
            </Button>
          </div>
        </div>

        <div className="grid gap-4 md:grid-cols-2">
          {/* Classificação NCM / CEST / CFOP */}
          <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Classificação Tributária
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                NCM (8 dígitos)
              </label>
              <Input
                {...register("ncm")}
                placeholder="Ex: 90031100"
                className="h-8 text-xs font-mono"
                disabled={isSubmitting}
              />
              {errors.ncm && (
                <span className="text-[11px] text-destructive mt-0.5 block">
                  {errors.ncm.message}
                </span>
              )}
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                CEST (7 dígitos)
              </label>
              <Input
                {...register("cest")}
                placeholder="Ex: 2805900"
                className="h-8 text-xs font-mono"
                disabled={isSubmitting}
              />
              {errors.cest && (
                <span className="text-[11px] text-destructive mt-0.5 block">
                  {errors.cest.message}
                </span>
              )}
            </div>

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="text-xs font-medium text-foreground block mb-1">
                  Unidade Tributável
                </label>
                <Input
                  {...register("taxUnit")}
                  placeholder="UN"
                  className="h-8 text-xs font-mono"
                  disabled={isSubmitting}
                />
              </div>

              <div>
                <label className="text-xs font-medium text-foreground block mb-1">
                  CFOP Saída Interna
                </label>
                <Input
                  {...register("cfopSaidaInterna")}
                  placeholder="5.102"
                  className="h-8 text-xs font-mono"
                  disabled={isSubmitting}
                />
              </div>
            </div>
          </div>

          {/* Origem da Mercadoria */}
          <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Origem da Mercadoria (Tabela A)
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Código de Origem
              </label>
              <Select
                value={String(watch("originCode") ?? 0)}
                onValueChange={(val) => setValue("originCode", parseInt(val, 10))}
                disabled={isSubmitting}
              >
                <SelectTrigger className="h-8 text-xs">
                  <SelectValue placeholder="Selecione a origem" />
                </SelectTrigger>
                <SelectContent>
                  {Object.entries(ORIGEM_MERCADORIA_MAP).map(([code, label]) => (
                    <SelectItem key={code} value={code} className="text-xs">
                      {label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <p className="text-[11px] text-muted-foreground leading-relaxed pt-2">
              Classificação obrigatória para determinação de alíquotas interestaduais, ICMS-ST e conformidade fiscal SEFAZ.
            </p>
          </div>
        </div>
      </form>
    );
  }

  // MODO LEITURA DENSO
  return (
    <div className="space-y-4" data-testid="section-fiscal-read">
      <div className="flex items-center justify-between border-b border-black/[0.04] dark:border-white/[0.04] pb-2">
        <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground flex items-center gap-1.5">
          <ShieldCheck className="h-3.5 w-3.5 text-primary" />
          <span>Classificação Fiscal Permanente</span>
        </div>
        {canEdit && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="h-7 text-xs font-semibold gap-1"
            onClick={onStartEdit}
          >
            Editar Fiscal
          </Button>
        )}
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        {/* Classificação */}
        <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4">
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-muted-foreground mb-3">
            <ShieldCheck className="h-4 w-4 text-primary" />
            <span>Classificação Fiscal do Produto</span>
          </div>
          <dl className="space-y-2.5 text-xs">
            <div className="flex items-center justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <dt className="text-muted-foreground">NCM:</dt>
              <dd className="font-bold text-foreground font-mono tabular-nums">{fiscalData?.ncm || "Não informado"}</dd>
            </div>
            <div className="flex items-center justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <dt className="text-muted-foreground">CEST:</dt>
              <dd className="font-semibold text-foreground font-mono tabular-nums">{fiscalData?.cest?.trim() ? fiscalData.cest : "Não informado"}</dd>
            </div>
            <div className="flex items-center justify-between border-b border-black/[0.03] dark:border-white/[0.03] pb-2">
              <dt className="text-muted-foreground">Unidade Tributável:</dt>
              <dd className="font-semibold text-foreground">{fiscalData?.taxUnit || "UN"}</dd>
            </div>
            <div className="flex items-center justify-between">
              <dt className="text-muted-foreground">CFOP Saída Interna:</dt>
              <dd className="font-semibold text-foreground font-mono">{fiscalData?.cfopSaidaInterna || fiscalData?.cfopPadrao || "5.102"}</dd>
            </div>
          </dl>
        </div>

        {/* Origem */}
        <div className="rounded-xl border border-black/[0.06] dark:border-white/[0.08] bg-white/50 dark:bg-white/[0.02] p-4 flex flex-col justify-between">
          <div>
            <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-muted-foreground mb-3">
              <ShoppingBag className="h-4 w-4 text-primary" />
              <span>Origem da Mercadoria (Tabela A)</span>
            </div>
            <div className="rounded-lg bg-black/[0.02] dark:bg-white/[0.02] p-3 border border-black/[0.04] dark:border-white/[0.04]">
              <div className="text-xs font-semibold text-foreground leading-relaxed">
                {formatOrigemMercadoria(fiscalData?.originCode ?? fiscalData?.origemProduto)}
              </div>
            </div>
          </div>
          <p className="mt-3 text-[11px] text-muted-foreground">
            Determina a procedência nacional ou estrangeira do item para cálculo de alíquotas interestaduais e ICMS.
          </p>
        </div>
      </div>
    </div>
  );
};
