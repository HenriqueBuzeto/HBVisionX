"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";
import { produtoDataSchema, type ProdutoDataValues } from "@/features/registry/entities/produtos/schemas";
import { produtoDefaultValues } from "@/features/registry/entities/produtos/form";
import { produtosTabs } from "@/features/registry/entities/produtos/definitions";
import { mockProdutos } from "@/features/registry/entities/produtos/mocks";
import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { TextField } from "@/components/registry/fields/TextField";
import { SelectField } from "@/components/registry/fields/SelectField";
import { NumberField } from "@/components/registry/fields/NumberField";
import { CurrencyField } from "@/components/registry/fields/CurrencyField";
import { TextAreaField } from "@/components/registry/fields/TextAreaField";
import { ToggleField } from "@/components/registry/fields/ToggleField";
import { TagInput } from "@/components/registry/fields/TagInput";
import { Button } from "@/components/ui/button";
import { Calendar, MapPin, Tag } from "lucide-react";
import type { ReactNode } from "react";

const tipoOptions = [
  { value: "produto", label: "Produto" },
  { value: "servico", label: "Serviço" }
];
const statusOptions = [
  { value: "active", label: "Ativo" },
  { value: "inactive", label: "Inativo" },
  { value: "blocked", label: "Bloqueado" }
];
const categoriaOpticaOptions = [
  { value: "armacao", label: "Armação" },
  { value: "lente", label: "Lente" },
  { value: "lente_contato", label: "Lente de Contato" },
  { value: "acessorio", label: "Acessório" },
  { value: "outro", label: "Outro" }
];

export default function ProdutoEditPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";
  const adapter = useMemo(() => createRegistryAdapter<ProdutoData>("produtos"), []);
  const [record, setRecord] = useState<RegistryRecord<ProdutoData> | null>(null);
  const [activeTab, setActiveTab] = useState(produtosTabs[0]?.id ?? "geral");
  const [saving, setSaving] = useState(false);

  const form = useForm<ProdutoDataValues>({
    resolver: zodResolver(produtoDataSchema),
    defaultValues: produtoDefaultValues
  });
  const { register, control, handleSubmit, formState, watch, setValue, reset } = form;
  const categoriaOptica = watch("categoriaOptica");
  const historico = watch("historicoResumo");
  const currentNome = watch("nome");
  const currentCodigo = watch("codigoInterno");
  const currentTipo = watch("tipo");
  const currentStatus = watch("status");
  const currentCategoria = watch("categoria");

  useEffect(() => {
    let alive = true;
    adapter
      .getById(id)
      .then((r) => {
        if (!alive) return;
        setRecord(r);
        reset(r.data as ProdutoDataValues);
      })
      .catch(() => {
        const mock = mockProdutos.find((m) => m.id === id) ?? null;
        if (!alive) return;
        setRecord(mock);
        if (mock) reset(mock.data as ProdutoDataValues);
      });
    return () => {
      alive = false;
    };
  }, [adapter, id, reset]);

  const onSubmit = async (values: ProdutoDataValues) => {
    if (!record) return;
    setSaving(true);
    try {
      const updated = await adapter.update({
        id: record.id,
        version: record.version,
        data: values,
        status: values.status,
        notes: values.historicoResumo ?? ""
      });
      setRecord(updated);
      router.push(`/cadastros/produtos/${record.id}`);
    } finally {
      setSaving(false);
    }
  };

  const panels = {
    geral: (
      <SecondScreenCard title="Visão geral" description="Nome, código, status e categoria.">
        <RegistryFormGrid>
          <TextField name="codigoInterno" label="Código interno" register={register} errors={formState.errors} />
          <TextField name="nome" label="Nome" register={register} errors={formState.errors} />
          <SelectField name="status" label="Status" register={register} errors={formState.errors} options={statusOptions} />
          <TextField name="codigoBarras" label="Código de barras" register={register} errors={formState.errors} />
          <SelectField name="tipo" label="Tipo" register={register} errors={formState.errors} options={tipoOptions} />
          <TextField name="categoria" label="Categoria" register={register} errors={formState.errors} />
          <TextField name="subcategoria" label="Subcategoria" register={register} errors={formState.errors} />
          <TextField name="marca" label="Marca" register={register} errors={formState.errors} />
          <TextField name="modelo" label="Modelo" register={register} errors={formState.errors} />
          <TextField name="colecao" label="Coleção" register={register} errors={formState.errors} />
          <SelectField name="categoriaOptica" label="Categoria Óptica" register={register} errors={formState.errors} options={categoriaOpticaOptions} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    fiscal: (
      <SecondScreenCard title="Fiscal" description="NCM/CEST/CFOP e tributos.">
        <RegistryFormGrid>
          <TextField name="fiscal.ncm" label="NCM" register={register} errors={formState.errors} />
          <TextField name="fiscal.cest" label="CEST" register={register} errors={formState.errors} />
          <TextField name="fiscal.cfopPadrao" label="CFOP padrão" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstIcms" label="CST ICMS" register={register} errors={formState.errors} />
          <TextField name="fiscal.csosn" label="CSOSN" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstPis" label="CST PIS" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstCofins" label="CST COFINS" register={register} errors={formState.errors} />
          <TextField name="fiscal.origemProduto" label="Origem produto" register={register} errors={formState.errors} />
          <NumberField name="fiscal.ibs" label="IBS (%)" register={register} errors={formState.errors} step={0.01} />
          <NumberField name="fiscal.cbs" label="CBS (%)" register={register} errors={formState.errors} step={0.01} />
          <TextField name="fiscal.classificacaoTributariaFutura" label="Classificação tributária futura" register={register} errors={formState.errors} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    preco: (
      <SecondScreenCard title="Preço e custos" description="Preço de venda, custo e regras.">
        <RegistryFormGrid>
          <CurrencyField name="precoCustos.custo" label="Custo" register={register} errors={formState.errors} />
          <CurrencyField name="precoCustos.precoVenda" label="Preço venda" register={register} errors={formState.errors} />
          <CurrencyField name="precoCustos.precoPromocional" label="Preço promocional" register={register} errors={formState.errors} />
          <NumberField name="precoCustos.margem" label="Margem (%)" register={register} errors={formState.errors} step={0.01} />
          <TextField name="precoCustos.tabelaPreco" label="Tabela de preço" register={register} errors={formState.errors} />
          <NumberField name="precoCustos.comissao" label="Comissão (%)" register={register} errors={formState.errors} step={0.01} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    estoque: (
      <SecondScreenCard title="Estoque" description="Controle de estoque por filial.">
        <RegistryFormGrid>
          <ToggleField name="estoque.controlaEstoque" label="Controla estoque" register={register} errors={formState.errors} />
          <TextField name="estoque.branchName" label="Filial" register={register} errors={formState.errors} />
          <TextField name="estoque.localizacao" label="Localização" register={register} errors={formState.errors} />
          <NumberField name="estoque.estoqueAtual" label="Estoque atual" register={register} errors={formState.errors} />
          <NumberField name="estoque.estoqueMinimo" label="Estoque mínimo" register={register} errors={formState.errors} />
          <NumberField name="estoque.estoqueMaximo" label="Estoque máximo" register={register} errors={formState.errors} />
          <NumberField name="estoque.reservado" label="Reservado" register={register} errors={formState.errors} />
          <NumberField name="estoque.emCondicional" label="Em condicional" register={register} errors={formState.errors} />
          <NumberField name="estoque.emTransito" label="Em trânsito" register={register} errors={formState.errors} />
          <NumberField name="estoque.disponivel" label="Disponível" register={register} errors={formState.errors} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    variacoes: (
      <SecondScreenCard title="Variações" description="SKU, cor, tamanho e material.">
        <RegistryFormGrid>
          <TagInput name={"midia.galeriaUrls" as any} label="Tags de variação" control={control as any} errors={formState.errors as any} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    optico: (
      <SecondScreenCard title="Óptico / Técnico" description="Campos técnicos de ótica.">
        {categoriaOptica === "armacao" ? (
          <RegistryFormGrid>
            <TextField name="opticoArmacao.ponte" label="Ponte" register={register} errors={formState.errors} />
            <TextField name="opticoArmacao.haste" label="Haste" register={register} errors={formState.errors} />
            <TextField name="opticoArmacao.frontal" label="Frontal" register={register} errors={formState.errors} />
            <TextField name="opticoArmacao.material" label="Material" register={register} errors={formState.errors} />
            <TextField name="opticoArmacao.cor" label="Cor" register={register} errors={formState.errors} />
          </RegistryFormGrid>
        ) : null}
        {categoriaOptica === "lente" ? (
          <RegistryFormGrid>
            <TextField name="opticoLente.tipoLente" label="Tipo de lente" register={register} errors={formState.errors} />
            <TextField name="opticoLente.indice" label="Índice" register={register} errors={formState.errors} />
            <TextField name="opticoLente.tratamento" label="Tratamento" register={register} errors={formState.errors} />
            <ToggleField name="opticoLente.fotossensivel" label="Fotossensível" register={register} errors={formState.errors} />
            <TextField name="opticoLente.laboratorio" label="Laboratório" register={register} errors={formState.errors} />
            <NumberField name="opticoLente.prazoDias" label="Prazo (dias)" register={register} errors={formState.errors} />
          </RegistryFormGrid>
        ) : null}
        {categoriaOptica === "lente_contato" ? (
          <RegistryFormGrid>
            <TextField name="opticoLenteContato.curvatura" label="Curvatura" register={register} errors={formState.errors} />
            <TextField name="opticoLenteContato.diametro" label="Diâmetro" register={register} errors={formState.errors} />
            <TextField name="opticoLenteContato.grau" label="Grau" register={register} errors={formState.errors} />
            <TextField name="opticoLenteContato.descarte" label="Descarte" register={register} errors={formState.errors} />
          </RegistryFormGrid>
        ) : null}
      </SecondScreenCard>
    ),
    fornecedores: (
      <SecondScreenCard title="Fornecedores" description="Fornecedor principal e compra.">
        <RegistryFormGrid>
          <TextField name={"fornecedores.0.fornecedorNome" as any} label="Fornecedor principal" register={register as any} errors={formState.errors as any} />
          <CurrencyField name={"fornecedores.0.precoCompra" as any} label="Preço de compra" register={register as any} errors={formState.errors as any} />
          <NumberField name={"fornecedores.0.prazoEntregaDias" as any} label="Prazo entrega (dias)" register={register as any} errors={formState.errors as any} />
          <TextField name={"fornecedores.0.codigoFornecedor" as any} label="Código fornecedor" register={register as any} errors={formState.errors as any} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    midia: (
      <SecondScreenCard title="Mídia">
        <RegistryFormGrid>
          <TextField name="midia.imagemPrincipalUrl" label="Imagem principal URL" register={register} errors={formState.errors} />
          <TagInput name={"midia.galeriaUrls" as any} label="Galeria URLs" control={control as any} errors={formState.errors as any} />
          <TextField name={"midia.arquivosTecnicos.0.name" as any} label="Arquivo técnico (nome)" register={register as any} errors={formState.errors as any} />
          <TextField name={"midia.arquivosTecnicos.0.url" as any} label="Arquivo técnico (URL)" register={register as any} errors={formState.errors as any} />
        </RegistryFormGrid>
        <div className="mt-4">
          <RegistryAttachmentsPanel
            attachments={record?.attachments ?? []}
            onUpload={async (file) => {
              if (!record) return;
              const updated = await adapter.uploadAttachment({ id: record.id, file, auditNote: "Upload técnico produto" });
              setRecord(updated);
            }}
          />
        </div>
      </SecondScreenCard>
    ),
    historico: (
      <SecondScreenCard title="Histórico">
        <RegistryAuditPanel entries={record?.audit ?? []} />
        <div className="mt-4">
          <RegistryNotesPanel title="Resumo histórico" value={historico ?? ""} onChange={(next) => setValue("historicoResumo", next)} />
        </div>
      </SecondScreenCard>
    )
  } as Record<string, ReactNode>;

  return (
    <SecondScreenLayout
      title="Produtos"
      description="Edição do cadastro ERP · fiscal, estoque, variações e dados técnicos."
      backHref={`/cadastros/produtos/${id}`}
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/produtos" },
        { label: "Produtos" },
        { label: "Editar" }
      ]}
      primaryAction={
        <Button onClick={handleSubmit(onSubmit)} disabled={saving} className="h-10 rounded-xl" type="button">
          {saving ? "Salvando..." : "Salvar"}
        </Button>
      }
    >
      {record ? (
        <SecondScreenCard>
          <div className="relative overflow-hidden rounded-[20px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] shadow-[0_14px_40px_rgba(15,23,42,0.06)] backdrop-blur-md">
            <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-orange-500/[0.08] via-transparent to-transparent" />
            <div className="relative p-5">
              <div className="flex flex-wrap items-start justify-between gap-4">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                    <span className="font-semibold uppercase tracking-[0.14em]">{currentCodigo || record.data.codigoInterno}</span>
                    <span className="h-1 w-1 rounded-full bg-muted-foreground/40" />
                    <span className="font-semibold uppercase tracking-[0.14em]">{record.branchName ?? "—"}</span>
                    {String(currentCategoria ?? record.data.categoria ?? "").trim() ? (
                      <>
                        <span className="h-1 w-1 rounded-full bg-muted-foreground/40" />
                        <span className="inline-flex items-center gap-2 rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.05] px-2.5 py-1 text-[12px] font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.55)]">
                          <Tag className="h-3.5 w-3.5" />
                          {String(currentCategoria ?? record.data.categoria)}
                        </span>
                      </>
                    ) : null}
                  </div>

                  <h2 className="mt-2 text-2xl font-semibold tracking-tight text-foreground leading-tight truncate">
                    {currentNome || record.data.nome}
                  </h2>

                  <div className="mt-3 flex flex-wrap items-center gap-2">
                    <span
                      className={
                        currentStatus === "active"
                          ? "inline-flex items-center rounded-full border border-emerald-500/18 bg-emerald-500/10 px-2.5 py-1 text-xs font-semibold text-emerald-700 dark:text-emerald-300"
                          : currentStatus === "inactive"
                            ? "inline-flex items-center rounded-full border border-black/[0.10] dark:border-white/[0.12] bg-muted/50 px-2.5 py-1 text-xs font-semibold text-muted-foreground"
                            : "inline-flex items-center rounded-full border border-rose-500/18 bg-rose-500/10 px-2.5 py-1 text-xs font-semibold text-rose-700 dark:text-rose-300"
                      }
                    >
                      {currentStatus === "active" ? "Ativo" : currentStatus === "inactive" ? "Inativo" : "Bloqueado"}
                    </span>
                    <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/60 dark:bg-white/[0.05] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.55)]">
                      {currentTipo === "servico" ? "Serviço" : "Produto"}
                    </span>
                    {categoriaOptica ? (
                      <span className="inline-flex items-center gap-2 rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
                        <Tag className="h-3.5 w-3.5" />
                        {String(categoriaOptica).toUpperCase()}
                      </span>
                    ) : null}
                    <span className="inline-flex items-center rounded-full border border-orange-500/18 bg-orange-500/10 px-2.5 py-1 text-xs font-semibold text-orange-700 dark:text-orange-300">
                      Editando
                    </span>
                  </div>

                  <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-sm text-muted-foreground">
                    <span className="inline-flex items-center gap-2">
                      <Calendar className="h-4 w-4" />
                      Criação {record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}
                    </span>
                    <span className="inline-flex items-center gap-2">
                      <Calendar className="h-4 w-4" />
                      Atualização {record.updatedAt ? new Date(record.updatedAt).toLocaleDateString("pt-BR") : "—"}
                    </span>
                    <span className="inline-flex items-center gap-2">
                      <MapPin className="h-4 w-4" />
                      Filial vinculada {record.branchName ?? "—"}
                    </span>
                  </div>
                </div>

                <div className="hidden lg:block rounded-[16px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] px-4 py-3 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">ID</div>
                  <div className="mt-2 text-sm font-semibold text-foreground tabular-nums">{record.id}</div>
                </div>
              </div>
            </div>
          </div>
        </SecondScreenCard>
      ) : null}

      <form onSubmit={handleSubmit(onSubmit)}>
        <SecondScreenTabs items={produtosTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />
      </form>
    </SecondScreenLayout>
  );
}

