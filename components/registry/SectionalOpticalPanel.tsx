import React, { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  updateOpticalSpecificationSchema,
  type UpdateOpticalSpecificationFormValues
} from "@/features/registry/entities/produtos/sectionalSchemas";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Check, X, Loader2, Glasses, Eye, ShieldCheck } from "lucide-react";
import type {
  ProdutoData,
  ProdutoOpticoArmacao,
  ProdutoOpticoLente
} from "@/features/registry/entities/produtos/types";
import { OpticalFrameTechnicalPanel } from "@/components/optical/OpticalFrameTechnicalPanel";
import { OpticalLensTechnicalPanel } from "@/components/optical/OpticalLensTechnicalPanel";

interface SectionalOpticalPanelProps {
  productId: string;
  version: number;
  data: ProdutoData;
  isEditing: boolean;
  onStartEdit: () => void;
  onCancelEdit: () => void;
  onSave: (payload: any) => Promise<void>;
  canEdit: boolean;
}

export const SectionalOpticalPanel: React.FC<SectionalOpticalPanelProps> = ({
  productId,
  version,
  data,
  isEditing,
  onStartEdit,
  onCancelEdit,
  onSave,
  canEdit
}) => {
  const isFrame = data.categoriaOptica === "armacao" || (!data.categoriaOptica && data.opticoArmacao);
  const isLens = data.categoriaOptica === "lente" || (!data.categoriaOptica && data.opticoLente);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<UpdateOpticalSpecificationFormValues>({
    resolver: zodResolver(updateOpticalSpecificationSchema),
    defaultValues: {
      productType: data.categoriaOptica === "armacao" ? "frame" : (data.categoriaOptica === "lente" ? "lens" : "frame"),
      version,
      frame: isFrame ? {
        model: data.opticoArmacao?.codigoFabricante || data.modelo || "",
        color: data.opticoArmacao?.cor || "",
        material: data.opticoArmacao?.material || "",
        gender: data.opticoArmacao?.genero || "",
        shape: data.opticoArmacao?.formato || "",
        eyeSize: data.opticoArmacao?.frontal ? Number(data.opticoArmacao.frontal) : null,
        bridge: data.opticoArmacao?.ponte ? Number(data.opticoArmacao.ponte) : null,
        temple: data.opticoArmacao?.haste ? Number(data.opticoArmacao.haste) : null,
        measureB: data.opticoArmacao?.medidaB ? Number(data.opticoArmacao.medidaB) : null,
        ed: data.opticoArmacao?.ed ? Number(data.opticoArmacao.ed) : null,
        manufacturerCode: data.opticoArmacao?.codigoFabricante || "",
        internalCode: data.opticoArmacao?.codigoInterno || ""
      } : null,
      lens: isLens ? {
        manufacturer: data.opticoLente?.fabricante || "",
        line: data.opticoLente?.linha || "",
        lensType: data.opticoLente?.tipoLente || "",
        index: data.opticoLente?.indice ? Number(data.opticoLente.indice) : null,
        material: data.opticoLente?.material || "",
        blueLight: Boolean(data.opticoLente?.luzAzul),
        photosensitive: Boolean(data.opticoLente?.fotossensivel),
        polarized: Boolean(data.opticoLente?.polarizada),
        antiReflective: Boolean(data.opticoLente?.antirreflexo),
        warrantyMonths: data.opticoLente?.garantiaMeses ?? null
      } : null
    }
  });

  React.useEffect(() => {
    reset({
      productType: data.categoriaOptica === "armacao" ? "frame" : (data.categoriaOptica === "lente" ? "lens" : "frame"),
      version,
      frame: isFrame ? {
        model: data.opticoArmacao?.codigoFabricante || data.modelo || "",
        color: data.opticoArmacao?.cor || "",
        material: data.opticoArmacao?.material || "",
        gender: data.opticoArmacao?.genero || "",
        shape: data.opticoArmacao?.formato || "",
        eyeSize: data.opticoArmacao?.frontal ? Number(data.opticoArmacao.frontal) : null,
        bridge: data.opticoArmacao?.ponte ? Number(data.opticoArmacao.ponte) : null,
        temple: data.opticoArmacao?.haste ? Number(data.opticoArmacao.haste) : null,
        measureB: data.opticoArmacao?.medidaB ? Number(data.opticoArmacao.medidaB) : null,
        ed: data.opticoArmacao?.ed ? Number(data.opticoArmacao.ed) : null,
        manufacturerCode: data.opticoArmacao?.codigoFabricante || "",
        internalCode: data.opticoArmacao?.codigoInterno || ""
      } : null,
      lens: isLens ? {
        manufacturer: data.opticoLente?.fabricante || "",
        line: data.opticoLente?.linha || "",
        lensType: data.opticoLente?.tipoLente || "",
        index: data.opticoLente?.indice ? Number(data.opticoLente.indice) : null,
        material: data.opticoLente?.material || "",
        blueLight: Boolean(data.opticoLente?.luzAzul),
        photosensitive: Boolean(data.opticoLente?.fotossensivel),
        polarized: Boolean(data.opticoLente?.polarizada),
        antiReflective: Boolean(data.opticoLente?.antirreflexo),
        warrantyMonths: data.opticoLente?.garantiaMeses ?? null
      } : null
    });
  }, [data, version, isFrame, isLens, reset]);

  const onSubmit = async (values: UpdateOpticalSpecificationFormValues) => {
    const payload: any = {
      productType: values.productType,
      version
    };

    if (isFrame && values.frame) {
      payload.frame = {
        model: values.frame.model?.trim() || null,
        color: values.frame.color?.trim() || null,
        material: values.frame.material?.trim() || null,
        gender: values.frame.gender?.trim() || null,
        shape: values.frame.shape?.trim() || null,
        eyeSize: values.frame.eyeSize != null && !isNaN(values.frame.eyeSize) ? values.frame.eyeSize : null,
        bridge: values.frame.bridge != null && !isNaN(values.frame.bridge) ? values.frame.bridge : null,
        temple: values.frame.temple != null && !isNaN(values.frame.temple) ? values.frame.temple : null,
        measureB: values.frame.measureB != null && !isNaN(values.frame.measureB) ? values.frame.measureB : null,
        ed: values.frame.ed != null && !isNaN(values.frame.ed) ? values.frame.ed : null,
        manufacturerCode: values.frame.manufacturerCode?.trim() || null,
        internalCode: values.frame.internalCode?.trim() || null
      };
    } else if (isLens && values.lens) {
      payload.lens = {
        manufacturer: values.lens.manufacturer?.trim() || null,
        line: values.lens.line?.trim() || null,
        lensType: values.lens.lensType?.trim() || null,
        index: values.lens.index != null && !isNaN(values.lens.index) ? values.lens.index : null,
        material: values.lens.material?.trim() || null,
        blueLight: Boolean(values.lens.blueLight),
        photosensitive: Boolean(values.lens.photosensitive),
        polarized: Boolean(values.lens.polarized),
        antiReflective: Boolean(values.lens.antiReflective),
        warrantyMonths: values.lens.warrantyMonths != null && !isNaN(values.lens.warrantyMonths) ? values.lens.warrantyMonths : null
      };
    }

    await onSave(payload);
  };

  if (isEditing) {
    return (
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" data-testid="form-optical-editing">
        <div className="flex items-center justify-between border-b border-border/80 pb-3">
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-primary">
            {isFrame ? <Glasses className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
            <span>Editando Especificação Óptica Técnica ({isFrame ? "Armação" : "Lente"})</span>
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
                  Salvar Óptico
                </>
              )}
            </Button>
          </div>
        </div>

        {isFrame ? (
          <div className="grid gap-4 md:grid-cols-2">
            {/* Medidas ISO Boxing */}
            <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
                Cotas Técnicas ISO Boxing (mm)
              </div>
              <div className="grid grid-cols-2 gap-2 text-xs">
                <div>
                  <label className="text-muted-foreground block mb-1">Aro A (Frontal)</label>
                  <Input
                    type="number"
                    step="0.1"
                    {...register("frame.eyeSize", { valueAsNumber: true })}
                    placeholder="Ex: 54"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Ponte (DBL)</label>
                  <Input
                    type="number"
                    step="0.1"
                    {...register("frame.bridge", { valueAsNumber: true })}
                    placeholder="Ex: 18"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Altura (B)</label>
                  <Input
                    type="number"
                    step="0.1"
                    {...register("frame.measureB", { valueAsNumber: true })}
                    placeholder="Ex: 40"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Diagonal (ED)</label>
                  <Input
                    type="number"
                    step="0.1"
                    {...register("frame.ed", { valueAsNumber: true })}
                    placeholder="Ex: 58"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div className="col-span-2">
                  <label className="text-muted-foreground block mb-1">Haste (Temple)</label>
                  <Input
                    type="number"
                    step="0.1"
                    {...register("frame.temple", { valueAsNumber: true })}
                    placeholder="Ex: 145"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
              </div>
            </div>

            {/* Atributos Estruturais */}
            <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
                Atributos & Design
              </div>
              <div className="grid grid-cols-2 gap-2 text-xs">
                <div>
                  <label className="text-muted-foreground block mb-1">Material</label>
                  <Input
                    {...register("frame.material")}
                    placeholder="Ex: Acetato / Titânio"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Cor</label>
                  <Input
                    {...register("frame.color")}
                    placeholder="Ex: Preto Fosco"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Formato</label>
                  <Input
                    {...register("frame.shape")}
                    placeholder="Ex: Retangular"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Gênero</label>
                  <Input
                    {...register("frame.gender")}
                    placeholder="Ex: Unissex"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Cód. Fabricante</label>
                  <Input
                    {...register("frame.manufacturerCode")}
                    placeholder="Ex: RB3025-L0205"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Cód. Interno</label>
                  <Input
                    {...register("frame.internalCode")}
                    placeholder="Ex: 00129"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
              </div>
            </div>
          </div>
        ) : isLens ? (
          <div className="grid gap-4 md:grid-cols-2">
            {/* Especificação da Lente */}
            <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
                Especificação e Índice
              </div>
              <div className="grid grid-cols-2 gap-2 text-xs">
                <div>
                  <label className="text-muted-foreground block mb-1">Fabricante</label>
                  <Input
                    {...register("lens.manufacturer")}
                    placeholder="Ex: Essilor / Zeiss / Hoya"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Linha</label>
                  <Input
                    {...register("lens.line")}
                    placeholder="Ex: Varilux Physio"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Tipo de Lente</label>
                  <Input
                    {...register("lens.lensType")}
                    placeholder="Ex: multifocal / monofocal"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Índice de Refração</label>
                  <Input
                    type="number"
                    step="0.01"
                    {...register("lens.index", { valueAsNumber: true })}
                    placeholder="Ex: 1.67"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Material</label>
                  <Input
                    {...register("lens.material")}
                    placeholder="Ex: Policarbonato / Resina"
                    className="h-8 text-xs"
                    disabled={isSubmitting}
                  />
                </div>
                <div>
                  <label className="text-muted-foreground block mb-1">Garantia (Meses)</label>
                  <Input
                    type="number"
                    {...register("lens.warrantyMonths", { valueAsNumber: true })}
                    placeholder="Ex: 12"
                    className="h-8 text-xs font-mono"
                    disabled={isSubmitting}
                  />
                </div>
              </div>
            </div>

            {/* Tratamentos */}
            <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
                Tratamentos Ópticos
              </div>
              <div className="space-y-2 text-xs">
                <div className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    id="blueLight"
                    {...register("lens.blueLight")}
                    className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                    disabled={isSubmitting}
                  />
                  <label htmlFor="blueLight" className="cursor-pointer">Filtro de Luz Azul (Blue Light)</label>
                </div>
                <div className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    id="photosensitive"
                    {...register("lens.photosensitive")}
                    className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                    disabled={isSubmitting}
                  />
                  <label htmlFor="photosensitive" className="cursor-pointer">Fotossensível (Transitions / Photochromic)</label>
                </div>
                <div className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    id="polarized"
                    {...register("lens.polarized")}
                    className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                    disabled={isSubmitting}
                  />
                  <label htmlFor="polarized" className="cursor-pointer">Polarizada</label>
                </div>
                <div className="flex items-center gap-2">
                  <input
                    type="checkbox"
                    id="antiReflective"
                    {...register("lens.antiReflective")}
                    className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                    disabled={isSubmitting}
                  />
                  <label htmlFor="antiReflective" className="cursor-pointer">Tratamento Antirreflexo (AR)</label>
                </div>
              </div>
            </div>
          </div>
        ) : (
          <div className="rounded-xl border border-dashed border-border/80 bg-muted/20 p-8 text-center text-sm text-muted-foreground">
            Selecione a categoria óptica adequada no painel Geral para editar os atributos técnicos especializados.
          </div>
        )}
      </form>
    );
  }

  // MODO LEITURA DENSO COM PAINEL TÉCNICO COMPLETO DA ETAPA 3
  return (
    <div className="space-y-6" data-testid="section-optical-read">
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border bg-muted/20 p-3.5 text-xs">
        <div className="flex items-center gap-2">
          <span className="text-muted-foreground">Classificação Óptica:</span>
          <span className="font-bold uppercase tracking-wider text-foreground">
            {data.categoriaOptica ?? "Geral / Não especializada"}
          </span>
        </div>
        <div className="flex items-center gap-2">
          <span className="text-[11px] text-muted-foreground hidden sm:inline">
            Padrão técnico para ordenação de laboratório e compatibilidade clínica
          </span>
          {canEdit && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              className="h-7 text-xs font-semibold gap-1"
              onClick={onStartEdit}
            >
              Editar Óptico
            </Button>
          )}
        </div>
      </div>

      {data.categoriaOptica === "armacao" || !data.categoriaOptica || data.opticoArmacao ? (
        <OpticalFrameTechnicalPanel data={data.opticoArmacao} />
      ) : data.categoriaOptica === "lente" || data.opticoLente ? (
        <OpticalLensTechnicalPanel data={data.opticoLente} />
      ) : data.categoriaOptica === "lente_contato" ? (
        data.opticoLenteContato ? (
          <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm space-y-3">
            <div className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
              Lente de Contato
            </div>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 text-xs">
              <div className="rounded-lg border border-slate-100 bg-slate-50 p-2.5">
                <span className="text-slate-500 block text-[11px]">Curvatura Base</span>
                <span className="font-semibold text-slate-800">{data.opticoLenteContato.curvatura || "Não informada"}</span>
              </div>
              <div className="rounded-lg border border-slate-100 bg-slate-50 p-2.5">
                <span className="text-slate-500 block text-[11px]">Diâmetro</span>
                <span className="font-semibold text-slate-800">{data.opticoLenteContato.diametro || "Não informado"}</span>
              </div>
              <div className="rounded-lg border border-slate-100 bg-slate-50 p-2.5">
                <span className="text-slate-500 block text-[11px]">Descarte</span>
                <span className="font-semibold text-slate-800">{data.opticoLenteContato.descarte || "Não informado"}</span>
              </div>
            </div>
          </div>
        ) : (
          <div className="rounded-xl border border-dashed border-slate-200 bg-slate-50/50 p-8 text-center">
            <p className="text-sm font-medium text-slate-500">
              Especificação de lente de contato não cadastrada.
            </p>
          </div>
        )
      ) : (
        <OpticalFrameTechnicalPanel data={data.opticoArmacao} />
      )}
    </div>
  );
};
