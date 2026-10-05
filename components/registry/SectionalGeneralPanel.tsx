import React from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  updateGeneralSchema,
  type UpdateGeneralFormValues
} from "@/features/registry/entities/produtos/sectionalSchemas";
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
import { Check, X, Loader2, Package, Layers } from "lucide-react";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";
import { cleanDisplayString } from "@/lib/utils/productFinancials";

interface SectionalGeneralPanelProps {
  productId: string;
  version: number;
  data: ProdutoData;
  status: string;
  branchName?: string;
  isEditing: boolean;
  onStartEdit: () => void;
  onCancelEdit: () => void;
  onSave: (payload: any) => Promise<void>;
  canEdit: boolean;
}

export const SectionalGeneralPanel: React.FC<SectionalGeneralPanelProps> = ({
  productId,
  version,
  data,
  status,
  branchName = "Matriz",
  isEditing,
  onStartEdit,
  onCancelEdit,
  onSave,
  canEdit
}) => {
  const {
    register,
    handleSubmit,
    setValue,
    watch,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<UpdateGeneralFormValues>({
    resolver: zodResolver(updateGeneralSchema),
    defaultValues: {
      name: data.nome ?? "",
      sku: data.sku || data.codigoInterno || "",
      description: data.descricao || "",
      brandId: data.marcaId || "",
      categoryId: data.categoriaId || "",
      collectionId: data.colecaoId || "",
      status: (status as any) || "active",
      stockControl: data.estoque?.controlaEstoque ?? true,
      productType: (data.categoriaOptica === "armacao" ? "frame" :
                    data.categoriaOptica === "lente" ? "lens" :
                    data.categoriaOptica === "lente_contato" ? "contact_lens" :
                    data.categoriaOptica === "acessorio" ? "accessory" : "frame"),
      version
    }
  });

  // Re-sync form default values whenever record changes or edit mode enters
  React.useEffect(() => {
    reset({
      name: data.nome ?? "",
      sku: data.sku || data.codigoInterno || "",
      description: data.descricao || "",
      brandId: data.marcaId || "",
      categoryId: data.categoriaId || "",
      collectionId: data.colecaoId || "",
      status: (status as any) || "active",
      stockControl: data.estoque?.controlaEstoque ?? true,
      productType: (data.categoriaOptica === "armacao" ? "frame" :
                    data.categoriaOptica === "lente" ? "lens" :
                    data.categoriaOptica === "lente_contato" ? "contact_lens" :
                    data.categoriaOptica === "acessorio" ? "accessory" : "frame"),
      version
    });
  }, [data, status, version, reset]);

  const onSubmit = async (values: UpdateGeneralFormValues) => {
    // Only send specialized /general DTO fields
    const payload = {
      name: values.name.trim(),
      sku: values.sku?.trim() ? values.sku.trim() : null,
      description: values.description?.trim() ? values.description.trim() : null,
      brandId: values.brandId && values.brandId.trim() ? values.brandId : null,
      categoryId: values.categoryId && values.categoryId.trim() ? values.categoryId : null,
      collectionId: values.collectionId && values.collectionId.trim() ? values.collectionId : null,
      status: values.status,
      stockControl: values.stockControl,
      productType: values.productType,
      version
    };
    await onSave(payload);
  };

  if (isEditing) {
    return (
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" data-testid="form-general-editing">
        <div className="flex items-center justify-between border-b border-border/80 pb-3">
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-primary">
            <Package className="h-4 w-4" />
            <span>Editando Identificação & Catálogo Geral</span>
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
                  Salvar Seção
                </>
              )}
            </Button>
          </div>
        </div>

        <div className="grid gap-4 md:grid-cols-2">
          {/* Identificação Card */}
          <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Identificação
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Nome do Produto <span className="text-destructive">*</span>
              </label>
              <Input
                {...register("name")}
                placeholder="Ex: Armação Ray-Ban Aviator RB3025"
                className="h-8 text-xs"
                disabled={isSubmitting}
              />
              {errors.name && (
                <span className="text-[11px] text-destructive mt-0.5 block">
                  {errors.name.message}
                </span>
              )}
            </div>

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="text-xs font-medium text-foreground block mb-1">
                  SKU / Código Interno
                </label>
                <Input
                  {...register("sku")}
                  placeholder="Ex: RB-3025-001"
                  className="h-8 text-xs font-mono"
                  disabled={isSubmitting}
                />
                {errors.sku && (
                  <span className="text-[11px] text-destructive mt-0.5 block">
                    {errors.sku.message}
                  </span>
                )}
              </div>

              <div>
                <label className="text-xs font-medium text-foreground block mb-1">
                  Status
                </label>
                <Select
                  value={watch("status")}
                  onValueChange={(val: any) => setValue("status", val)}
                  disabled={isSubmitting}
                >
                  <SelectTrigger className="h-8 text-xs">
                    <SelectValue placeholder="Selecione o status" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="active">Ativo</SelectItem>
                    <SelectItem value="inactive">Inativo</SelectItem>
                    <SelectItem value="blocked">Bloqueado</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Tipo do Produto (Classificação Técnica)
              </label>
              <Select
                value={watch("productType")}
                onValueChange={(val: any) => setValue("productType", val)}
                disabled={isSubmitting}
              >
                <SelectTrigger className="h-8 text-xs">
                  <SelectValue placeholder="Tipo do produto" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="frame">Armação (Frame)</SelectItem>
                  <SelectItem value="lens">Lente Oftálmica (Lens)</SelectItem>
                  <SelectItem value="contact_lens">Lente de Contato</SelectItem>
                  <SelectItem value="sunglass">Óculos Solar</SelectItem>
                  <SelectItem value="accessory">Acessório</SelectItem>
                  <SelectItem value="service">Serviço</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>

          {/* Catálogo & Descrição Card */}
          <div className="rounded-xl border border-primary/20 bg-primary/[0.01] p-4 space-y-3">
            <div className="text-xs font-bold uppercase tracking-wider text-muted-foreground">
              Catálogo & Detalhes
            </div>

            <div>
              <label className="text-xs font-medium text-foreground block mb-1">
                Descrição Detalhada
              </label>
              <Textarea
                {...register("description")}
                placeholder="Insira detalhes e notas do catálogo..."
                className="text-xs min-h-[90px]"
                disabled={isSubmitting}
              />
            </div>

            <div className="flex items-center gap-2 pt-2">
              <input
                type="checkbox"
                id="stockControl"
                {...register("stockControl")}
                className="rounded border-border text-primary focus:ring-primary h-4 w-4"
                disabled={isSubmitting}
              />
              <label htmlFor="stockControl" className="text-xs font-medium text-foreground cursor-pointer">
                Habilitar controle de estoque no Ledger V2
              </label>
            </div>
          </div>
        </div>
      </form>
    );
  }

  // MODO LEITURA DENSO (Nível Sênior / Padrão B15)
  return (
    <div className="space-y-6" data-testid="section-general-read">
      <div className="flex items-center justify-between border-b border-slate-100 pb-3">
        <div>
          <h3 className="text-sm font-bold text-slate-900 flex items-center gap-2">
            <Package className="h-4 w-4 text-orange-600" />
            <span>Identificação e Classificação do Produto</span>
          </h3>
          <p className="text-xs text-slate-500 mt-0.5">Dados cadastrais, agrupamentos e especificações gerais de catálogo.</p>
        </div>
        {canEdit && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="h-8 text-xs font-semibold gap-1.5 rounded-xl border-slate-200 hover:bg-slate-50"
            onClick={onStartEdit}
          >
            Editar Geral
          </Button>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        {/* Coluna 1: Identificação Básica */}
        <div className="space-y-3">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block border-b border-slate-100 pb-1">
            Identificação
          </span>
          <dl className="space-y-2.5 text-xs">
            <div>
              <dt className="text-slate-500 font-medium">Nome do Produto:</dt>
              <dd className="font-semibold text-slate-900 mt-0.5 text-sm">{cleanDisplayString(data.nome, "—")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">SKU / Código Interno:</dt>
              <dd className="font-mono font-semibold text-slate-800 mt-0.5">{cleanDisplayString(data.sku || data.codigoInterno, "—")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Código de Barras (GTIN/EAN):</dt>
              <dd className="font-mono font-semibold text-slate-800 mt-0.5">
                {data.codigoBarras && data.codigoBarras.trim().length > 0
                  ? cleanDisplayString(data.codigoBarras)
                  : "Nenhum código cadastrado"}
              </dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Tipo do Item:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5 capitalize">{data.tipo === "servico" ? "Serviço" : "Produto"}</dd>
            </div>
          </dl>
        </div>

        {/* Coluna 2: Classificação e Catálogo Canônico */}
        <div className="space-y-3">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block border-b border-slate-100 pb-1">
            Catálogo & Taxonomia
          </span>
          <dl className="space-y-2.5 text-xs">
            <div>
              <dt className="text-slate-500 font-medium">Marca:</dt>
              <dd className="font-semibold text-slate-900 mt-0.5">{cleanDisplayString(data.marca, "Não informada")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Modelo:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString(data.modelo, "—")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Grupo:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString(data.categoria, "Armações")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Categoria:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString(data.subcategoria, "Solar")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Subgrupo:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString((data as any).subgrupo, "—")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Coleção:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString(data.colecao, "—")}</dd>
            </div>
          </dl>
        </div>

        {/* Coluna 3: Registro & Operação */}
        <div className="space-y-3">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block border-b border-slate-100 pb-1">
            Registro & Filial
          </span>
          <dl className="space-y-2.5 text-xs">
            <div>
              <dt className="text-slate-500 font-medium">Filial de Registro:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5">{cleanDisplayString(branchName, "Matriz")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Categoria Óptica:</dt>
              <dd className="font-semibold text-slate-800 mt-0.5 capitalize">{cleanDisplayString(data.categoriaOptica, "Não especializada")}</dd>
            </div>
            <div>
              <dt className="text-slate-500 font-medium">Controle de Estoque:</dt>
              <dd className="font-semibold text-emerald-700 mt-0.5">
                {data.estoque?.controlaEstoque !== false ? "Ativo no Ledger V2" : "Desativado"}
              </dd>
            </div>
          </dl>
        </div>
      </div>

      {/* Observações / Descrição do Catálogo */}
      <div className="rounded-xl border border-slate-100 bg-slate-50/50 p-4">
        <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500 block mb-1">
          Observação / Descrição do Produto
        </span>
        <p className="text-xs text-slate-700 leading-relaxed">
          {cleanDisplayString(data.descricao, "Nenhuma observação ou descrição cadastrada.")}
        </p>
      </div>
    </div>
  );
};
