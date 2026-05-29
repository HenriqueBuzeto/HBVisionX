"use client";

import { useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { createRegistryAdapter, type RegistryEntityStatus } from "@/features/registry/adapters";
import { produtoDataSchema, type ProdutoDataValues } from "@/features/registry/entities/produtos/schemas";
import { produtoDefaultValues } from "@/features/registry/entities/produtos/form";
import { produtosTabs } from "@/features/registry/entities/produtos/definitions";
import {
  SecondScreenCard,
  SecondScreenLayout,
  SecondScreenTabs,
} from "@/components/second-screen";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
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

const origemProdutoOptions = [
  { value: "0", label: "0 - Nacional" },
  { value: "1", label: "1 - Estrangeira Importação Direta" },
  { value: "2", label: "2 - Estrangeira Adquirida no Mercado Interno" }
];

export default function ProdutosCreatePage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<ProdutoDataValues>("produtos"), []);
  const [activeTab, setActiveTab] = useState(produtosTabs[0]?.id ?? "geral");
  const [saving, setSaving] = useState(false);

  const form = useForm<ProdutoDataValues>({
    resolver: zodResolver(produtoDataSchema),
    defaultValues: produtoDefaultValues
  });
  const { register, control, handleSubmit, formState, watch, setValue } = form;
  const categoriaOptica = watch("categoriaOptica");
  const historico = watch("historicoResumo");

  const onSubmit = async (values: ProdutoDataValues) => {
    setSaving(true);
    try {
      const created = await adapter.create({
        data: values,
        status: values.status as RegistryEntityStatus
      });
      router.push(`/cadastros/produtos/${created.id}`);
    } finally {
      setSaving(false);
    }
  };

  const panels = {
    geral: (
      <SecondScreenCard title="Dados Gerais">
        <RegistryFormGrid>
          <TextField name="nome" label="Nome do produto" register={register} errors={formState.errors} />
          <TextField name="codigoInterno" label="Código interno" register={register} errors={formState.errors} />
          <TextField name="sku" label="SKU" register={register} errors={formState.errors} />
          <TextField name="codigoBarras" label="Código de barras" register={register} errors={formState.errors} />
          <SelectField name="tipo" label="Tipo" register={register} errors={formState.errors} options={tipoOptions} />
          <SelectField name="status" label="Status" register={register} errors={formState.errors} options={statusOptions} />
          <TextField name="categoria" label="Categoria" register={register} errors={formState.errors} />
          <TextField name="subcategoria" label="Subcategoria" register={register} errors={formState.errors} />
          <TextField name="marca" label="Marca" register={register} errors={formState.errors} />
          <TextField name="modelo" label="Modelo" register={register} errors={formState.errors} />
          <TextField name="colecao" label="Coleção" register={register} errors={formState.errors} />
          <SelectField
            name="categoriaOptica"
            label="Categoria Óptica"
            register={register}
            errors={formState.errors}
            options={categoriaOpticaOptions}
          />
        </RegistryFormGrid>
        <div className="mt-4">
          <TextAreaField name="descricao" label="Descrição" register={register} errors={formState.errors} />
        </div>
      </SecondScreenCard>
    ),
    fiscal: (
      <SecondScreenCard title="Fiscal Brasil + Reforma">
        <RegistryFormGrid>
          <TextField name="fiscal.ncm" label="NCM" register={register} errors={formState.errors} placeholder="8 dígitos" />
          <TextField name="fiscal.cest" label="CEST" register={register} errors={formState.errors} placeholder="7 dígitos" />
          <TextField name="fiscal.cfopPadrao" label="CFOP padrão" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstIcms" label="CST ICMS" register={register} errors={formState.errors} />
          <TextField name="fiscal.csosn" label="CSOSN" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstPis" label="CST PIS" register={register} errors={formState.errors} />
          <TextField name="fiscal.cstCofins" label="CST COFINS" register={register} errors={formState.errors} />
          <SelectField
            name="fiscal.origemProduto"
            label="Origem do produto"
            register={register}
            errors={formState.errors}
            options={origemProdutoOptions}
          />
          <TextField name="fiscal.codigoAnp" label="Código ANP" register={register} errors={formState.errors} />
          <NumberField name="fiscal.ibs" label="IBS (%)" register={register} errors={formState.errors} step={0.01} />
          <NumberField name="fiscal.cbs" label="CBS (%)" register={register} errors={formState.errors} step={0.01} />
          <TextField name="fiscal.classificacaoTributariaFutura" label="Classificação tributária futura" register={register} errors={formState.errors} />
          <TextField name="fiscal.naturezaOperacao" label="Natureza de operação" register={register} errors={formState.errors} />
          <TextField name="fiscal.regraFiscalUf" label="Regra fiscal por UF" register={register} errors={formState.errors} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    preco: (
      <SecondScreenCard title="Preço e Custos">
        <RegistryFormGrid>
          <CurrencyField name="precoCustos.custo" label="Custo" register={register} errors={formState.errors} />
          <CurrencyField name="precoCustos.precoVenda" label="Preço de venda" register={register} errors={formState.errors} />
          <NumberField name="precoCustos.margem" label="Margem (%)" register={register} errors={formState.errors} step={0.01} />
          <CurrencyField name="precoCustos.precoPromocional" label="Preço promocional" register={register} errors={formState.errors} />
          <TextField name="precoCustos.tabelaPreco" label="Tabela de preço" register={register} errors={formState.errors} />
          <NumberField name="precoCustos.comissao" label="Comissão (%)" register={register} errors={formState.errors} step={0.01} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    estoque: (
      <SecondScreenCard title="Estoque Multi-filial">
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
      <SecondScreenCard title="Variações Dinâmicas">
        <p className="mb-4 text-sm text-muted-foreground">
          Cadastre atributos como cor, tamanho, material, modelo e gênero. Esta estrutura está pronta para evoluir para grid de variações por SKU.
        </p>
        <TagInput name={"midia.galeriaUrls" as any} label="Tags de variação (ex.: cor:preto, tamanho:52)" control={control as any} errors={formState.errors as any} />
      </SecondScreenCard>
    ),
    optico: (
      <SecondScreenCard title="Óptico / Técnico">
        <p className="mb-4 text-sm text-muted-foreground">
          Campos dinâmicos por tipo óptico selecionado.
        </p>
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
            <SelectField
              name="opticoLente.tipoLente"
              label="Tipo de lente"
              register={register}
              errors={formState.errors}
              options={[
                { value: "mono", label: "Monofocal" },
                { value: "multi", label: "Multifocal" },
                { value: "ocupacional", label: "Ocupacional" },
                { value: "outro", label: "Outro" }
              ]}
            />
            <TextField name="opticoLente.indice" label="Índice" register={register} errors={formState.errors} />
            <TextField name="opticoLente.tratamento" label="Tratamento (AR, Blue...)" register={register} errors={formState.errors} />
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
      <SecondScreenCard title="Fornecedores">
        <RegistryFormGrid>
          <TextField name={"fornecedores.0.fornecedorNome" as any} label="Fornecedor principal" register={register as any} errors={formState.errors as any} />
          <CurrencyField name={"fornecedores.0.precoCompra" as any} label="Preço de compra" register={register as any} errors={formState.errors as any} />
          <NumberField name={"fornecedores.0.prazoEntregaDias" as any} label="Prazo de entrega (dias)" register={register as any} errors={formState.errors as any} />
          <TextField name={"fornecedores.0.codigoFornecedor" as any} label="Código fornecedor" register={register as any} errors={formState.errors as any} />
        </RegistryFormGrid>
      </SecondScreenCard>
    ),
    midia: (
      <SecondScreenCard title="Mídia">
        <RegistryFormGrid>
          <TextField name="midia.imagemPrincipalUrl" label="Imagem principal (URL)" register={register} errors={formState.errors} />
          <TagInput name={"midia.galeriaUrls" as any} label="Galeria (URLs)" control={control as any} errors={formState.errors as any} />
          <TextField name={"midia.arquivosTecnicos.0.name" as any} label="Arquivo técnico (nome)" register={register as any} errors={formState.errors as any} />
          <TextField name={"midia.arquivosTecnicos.0.url" as any} label="Arquivo técnico (URL)" register={register as any} errors={formState.errors as any} />
        </RegistryFormGrid>
        <div className="mt-4">
          <RegistryAttachmentsPanel attachments={[]} title="Anexos técnicos (upload no detalhamento/edição)" />
        </div>
      </SecondScreenCard>
    ),
    historico: (
      <SecondScreenCard title="Histórico">
        <RegistryNotesPanel
          title="Resumo histórico"
          value={historico ?? ""}
          onChange={(next) => setValue("historicoResumo", next)}
          placeholder="Movimentações, vendas, condicionais e alterações relevantes..."
        />
      </SecondScreenCard>
    )
  } as Record<string, ReactNode>;

  return (
    <SecondScreenLayout
      title="Novo Produto"
      description="Cadastro ERP de produto para ótica (fiscal, estoque, variações e técnico)."
      backHref="/cadastros/produtos"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/produtos" },
        { label: "Produtos" },
        { label: "Novo" },
      ]}
      secondaryActions={
        <Button variant="outline" type="button" onClick={() => router.push("/cadastros/produtos")}>
          Cancelar
        </Button>
      }
      primaryAction={
        <Button
          type="submit"
          form="produto-create-form"
          disabled={saving}
          className="bg-orange-500 hover:bg-orange-600"
        >
          Salvar
        </Button>
      }
      footer={
        <div className="text-xs text-slate-500">
          Pronto para integração NF-e/NFC-e e multi-filial.
        </div>
      }
    >
      <form id="produto-create-form" onSubmit={handleSubmit(onSubmit)}>
        <SecondScreenTabs
          items={produtosTabs}
          value={activeTab}
          onValueChange={setActiveTab}
          panels={panels}
        />
      </form>
    </SecondScreenLayout>
  );
}

