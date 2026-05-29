export type ProdutoTipo = "produto" | "servico";
export type ProdutoCategoriaOptica = "armacao" | "lente" | "lente_contato" | "acessorio" | "outro";
export type ProdutoStatus = "active" | "inactive" | "blocked";

export type ProdutoFiscal = {
  ncm: string;
  cest?: string;
  cfopPadrao: string;
  cstIcms?: string;
  csosn?: string;
  cstPis?: string;
  cstCofins?: string;
  origemProduto: string;
  codigoAnp?: string;
  ibs?: number;
  cbs?: number;
  classificacaoTributariaFutura?: string;
  naturezaOperacao?: string;
  regraFiscalUf?: string;
};

export type ProdutoPrecoCustos = {
  custo: number;
  precoVenda: number;
  margem?: number;
  precoPromocional?: number;
  tabelaPreco?: string;
  comissao?: number;
  precoPorFilial: Array<{ branchName: string; price: number }>;
};

export type ProdutoEstoque = {
  controlaEstoque: boolean;
  branchName: string;
  localizacao?: string;
  estoqueAtual: number;
  estoqueMinimo?: number;
  estoqueMaximo?: number;
  reservado: number;
  emCondicional: number;
  emTransito: number;
  disponivel: number;
};

export type ProdutoMovimentoCanal = "fisico" | "ecommerce";

export type ProdutoMovimentoResumo = {
  date: string; // ISO
  quantity: number;
  channel: ProdutoMovimentoCanal;
  note?: string;
};

export type ProdutoVariacao = {
  sku: string;
  cor?: string;
  tamanho?: string;
  material?: string;
  modelo?: string;
  genero?: string;
  atributosDinamicos?: Record<string, string>;
};

export type ProdutoOpticoArmacao = {
  ponte?: string;
  haste?: string;
  frontal?: string;
  material?: string;
  cor?: string;
};

export type ProdutoOpticoLente = {
  tipoLente?: "mono" | "multi" | "ocupacional" | "outro";
  indice?: string;
  tratamento?: string;
  fotossensivel?: boolean;
  laboratorio?: string;
  prazoDias?: number;
};

export type ProdutoOpticoLenteContato = {
  curvatura?: string;
  diametro?: string;
  grau?: string;
  descarte?: string;
};

export type ProdutoFornecedores = Array<{
  fornecedorNome: string;
  principal?: boolean;
  precoCompra?: number;
  prazoEntregaDias?: number;
  codigoFornecedor?: string;
}>;

export type ProdutoMidia = {
  imagemPrincipalUrl?: string;
  galeriaUrls: string[];
  arquivosTecnicos: Array<{ name: string; url?: string }>;
};

export type ProdutoData = {
  nome: string;
  codigoInterno: string;
  sku: string;
  codigoBarras?: string;
  descricao?: string;
  categoria: string;
  subcategoria?: string;
  marca?: string;
  modelo?: string;
  colecao?: string;
  tipo: ProdutoTipo;
  status: ProdutoStatus;
  categoriaOptica: ProdutoCategoriaOptica;
  fiscal: ProdutoFiscal;
  precoCustos: ProdutoPrecoCustos;
  estoque: ProdutoEstoque;
  variacoes: ProdutoVariacao[];
  opticoArmacao?: ProdutoOpticoArmacao;
  opticoLente?: ProdutoOpticoLente;
  opticoLenteContato?: ProdutoOpticoLenteContato;
  fornecedores: ProdutoFornecedores;
  midia: ProdutoMidia;
  ultimaEntrada?: ProdutoMovimentoResumo;
  ultimaSaida?: ProdutoMovimentoResumo;
  historicoResumo?: string;
};

