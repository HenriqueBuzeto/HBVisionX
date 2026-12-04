import { z } from "zod";

const ncmRegex = /^\d{8}$/;
const cestRegex = /^\d{7}$/;

export const produtoFiscalSchema = z.object({
  ncm: z.string().regex(ncmRegex, "NCM deve ter 8 dígitos"),
  cest: z.string().optional().refine((v) => !v || cestRegex.test(v), "CEST deve ter 7 dígitos"),
  cfopPadrao: z.string().min(4, "CFOP obrigatório"),
  cstIcms: z.string().optional().default(""),
  csosn: z.string().optional().default(""),
  cstPis: z.string().optional().default(""),
  cstCofins: z.string().optional().default(""),
  origemProduto: z.string().min(1, "Origem obrigatória"),
  codigoAnp: z.string().optional().default(""),
  ibs: z.number().min(0).max(100).optional(),
  cbs: z.number().min(0).max(100).optional(),
  classificacaoTributariaFutura: z.string().optional().default(""),
  naturezaOperacao: z.string().optional().default(""),
  regraFiscalUf: z.string().optional().default("")
});

export const produtoPrecoCustosSchema = z.object({
  custo: z.number().min(0, "Custo inválido"),
  precoVenda: z.number().min(0, "Preço inválido"),
  margem: z.number().min(0).max(1000).optional(),
  precoPromocional: z.number().min(0).optional(),
  tabelaPreco: z.string().optional().default(""),
  comissao: z.number().min(0).max(100).optional(),
  precoPorFilial: z.array(z.object({ branchName: z.string().min(1), price: z.number().min(0) })).default([])
});

export const produtoEstoqueSchema = z.object({
  controlaEstoque: z.boolean(),
  branchName: z.string().min(1),
  localizacao: z.string().optional().default(""),
  estoqueAtual: z.number().min(0),
  estoqueMinimo: z.number().min(0).optional(),
  estoqueMaximo: z.number().min(0).optional(),
  reservado: z.number().min(0).default(0),
  emCondicional: z.number().min(0).default(0),
  emTransito: z.number().min(0).default(0),
  disponivel: z.number().min(0).default(0)
});

export const produtoVariacaoSchema = z.object({
  sku: z.string().min(1),
  cor: z.string().optional().default(""),
  tamanho: z.string().optional().default(""),
  material: z.string().optional().default(""),
  modelo: z.string().optional().default(""),
  genero: z.string().optional().default(""),
  atributosDinamicos: z.record(z.string(), z.string()).optional().default({})
});

export const produtoMovimentoResumoSchema = z.object({
  date: z.string().min(1),
  quantity: z.number().min(0.000001),
  channel: z.enum(["fisico", "ecommerce"]),
  note: z.string().optional().default("")
});

export const produtoDataSchema = z.object({
  nome: z.string().min(2, "Nome obrigatório"),
  codigoInterno: z.string().min(2, "Código interno obrigatório"),
  sku: z.string().min(2, "SKU obrigatório"),
  codigoBarras: z.string().optional().default(""),
  descricao: z.string().optional().default(""),
  categoria: z.string().min(1, "Categoria obrigatória"),
  subcategoria: z.string().optional().default(""),
  marca: z.string().optional().default(""),
  modelo: z.string().optional().default(""),
  colecao: z.string().optional().default(""),
  tipo: z.enum(["produto", "servico"]),
  status: z.enum(["active", "inactive", "blocked"]),
  categoriaOptica: z.enum(["armacao", "lente", "lente_contato", "acessorio", "outro"]),
  fiscal: produtoFiscalSchema,
  precoCustos: produtoPrecoCustosSchema,
  estoque: produtoEstoqueSchema,
  variacoes: z.array(produtoVariacaoSchema).default([]),
  opticoArmacao: z
    .object({
      ponte: z.string().optional().default(""),
      haste: z.string().optional().default(""),
      frontal: z.string().optional().default(""),
      material: z.string().optional().default(""),
      cor: z.string().optional().default("")
    })
    .optional(),
  opticoLente: z
    .object({
      tipoLente: z.enum(["monofocal", "multifocal", "bifocal", "ocupacional", "outro", "mono", "multi"]).optional(),
      indice: z.string().optional().default(""),
      tratamento: z.string().optional().default(""),
      fotossensivel: z.boolean().optional(),
      laboratorio: z.string().optional().default(""),
      prazoDias: z.number().min(0).optional()
    })
    .optional(),
  opticoLenteContato: z
    .object({
      curvatura: z.string().optional().default(""),
      diametro: z.string().optional().default(""),
      grau: z.string().optional().default(""),
      descarte: z.string().optional().default("")
    })
    .optional(),
  fornecedores: z
    .array(
      z.object({
        fornecedorNome: z.string().min(1),
        principal: z.boolean().optional(),
        precoCompra: z.number().min(0).optional(),
        prazoEntregaDias: z.number().min(0).optional(),
        codigoFornecedor: z.string().optional().default("")
      })
    )
    .default([]),
  midia: z
    .object({
      imagemPrincipalUrl: z.string().optional().default(""),
      galeriaUrls: z.array(z.string()).default([]),
      arquivosTecnicos: z.array(z.object({ name: z.string().min(1), url: z.string().optional().default("") })).default([])
    })
    .default({ imagemPrincipalUrl: "", galeriaUrls: [], arquivosTecnicos: [] }),
  ultimaEntrada: produtoMovimentoResumoSchema.optional(),
  ultimaSaida: produtoMovimentoResumoSchema.optional(),
  historicoResumo: z.string().optional().default("")
});

export type ProdutoDataValues = z.infer<typeof produtoDataSchema>;

