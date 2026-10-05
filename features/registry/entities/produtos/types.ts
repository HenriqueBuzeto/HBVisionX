export type ProdutoTipo = "produto" | "servico";
export type ProdutoCategoriaOptica = "armacao" | "lente" | "lente_contato" | "solar" | "acessorio" | "outro";
export type ProdutoStatus = "active" | "inactive" | "blocked";

export type ProdutoBarcodeItem = {
  id?: string;
  barcode: string;
  type?: string;
  isPrimary?: boolean;
};

export type ProdutoFiscal = {
  ncm: string;
  cest?: string;
  cfopPadrao: string;
  cfopSaidaInterna?: string;
  cstIcms?: string;
  csosn?: string;
  cstPis?: string;
  cstCofins?: string;
  origemProduto?: string;
  origemMercadoria?: number | string;
  originCode?: number;
  taxUnit?: string;
  codigoAnp?: string;
  ibs?: number;
  cbs?: number;
  classificacaoTributariaFutura?: string;
  naturezaOperacao?: string;
  regraFiscalUf?: string;
};

export type FiscalData = ProdutoFiscal;

export type ProdutoPrecoCustos = {
  custo: number;
  precoVenda: number;
  margem?: number;
  markup?: number;
  precoPromocional?: number;
  tabelaPreco?: string;
  comissao?: number;
  precoPorFilial: Array<{ branchId?: string; branchName: string; price: number; cost?: number }>;
};

export type ProdutoEstoqueFilial = {
  branchId?: string;
  branchName: string;
  balance: number;
  reserved: number;
  available: number;
  minStock?: number;
  maxStock?: number;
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
  balancesByBranch?: ProdutoEstoqueFilial[];
};

export type EstoqueData = ProdutoEstoque;

export type ProdutoMovimentoCanal = "fisico" | "ecommerce";

export type ProdutoMovimentoResumo = {
  id?: string;
  date: string; // ISO
  movementType?: string;
  quantity: number;
  unitCost?: number;
  channel?: ProdutoMovimentoCanal;
  branchName?: string;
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
  ponte?: string; // DBL mm
  haste?: string; // Temple mm
  frontal?: string; // EyeSize / Aro A mm
  medidaB?: string; // Vertical B mm
  ed?: string; // Diagonal Efetiva mm
  material?: string;
  cor?: string;
  formato?: string;
  genero?: string;
  codigoFabricante?: string;
  codigoInterno?: string;
  // Master Data Canônicos
  shapeId?: string;
  shapeName?: string;
  genderId?: string;
  genderName?: string;
  mountTypeId?: string;
  mountTypeName?: string;
  primaryColorId?: string;
  primaryColorName?: string;
  materials?: Array<{ id: string; name: string; code?: string | null; isActive?: boolean }>;
};

export type ProdutoOpticoLente = {
  fabricante?: string;
  linha?: string;
  tipoLente?: "monofocal" | "multifocal" | "bifocal" | "ocupacional" | "outro";
  indice?: string;
  material?: string;
  luzAzul?: boolean | null;
  fotossensivel?: boolean | null;
  polarizada?: boolean | null;
  antirreflexo?: boolean | null;
  garantiaMeses?: number;
  laboratorio?: string;
  prazoDias?: number;
  // Master Data Canônicos
  manufacturerId?: string;
  manufacturerName?: string;
  lineId?: string;
  lineName?: string;
  designId?: string;
  designName?: string;
  materialId?: string;
  materialName?: string;
  refractiveIndexId?: string;
  refractiveIndexValue?: number;
  refractiveIndexLabel?: string;
  treatments?: Array<{ id: string; name: string; category?: string; isActive?: boolean }>;
};

export type ProdutoOpticoLenteContato = {
  curvatura?: string;
  diametro?: string;
  grau?: string;
  descarte?: string;
  material?: string;
  hidratacao?: string;
};

export type ProdutoFornecedorItem = {
  id?: string;
  supplierId?: string;
  fornecedorNome: string;
  principal?: boolean;
  precoCompra?: number;
  prazoEntregaDias?: number;
  codigoFornecedor?: string;
  referenciaFornecedor?: string;
  observacoes?: string;
};

export type ProdutoFornecedores = ProdutoFornecedorItem[];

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
  barcodes?: ProdutoBarcodeItem[];
  descricao?: string;
  categoria: string;
  categoriaId?: string;
  subcategoria?: string;
  marca?: string;
  marcaId?: string;
  modelo?: string;
  modeloId?: string;
  colecao?: string;
  colecaoId?: string;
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
  historicoMovimentos?: ProdutoMovimentoResumo[];
  historicoResumo?: string;
  // Lookups enriquecidos do backend
  brandLookup?: { id: string; name: string; code?: string | null; isActive: boolean; version: number };
  modelLookup?: { id: string; brandId: string; name: string; code: string; isActive: boolean; version: number };
  categoryLookup?: { id: string; name: string; code?: string | null; nodeType: "GROUP" | "CATEGORY" | "SUBGROUP"; parentId?: string | null; isActive: boolean; version: number };
  collectionLookup?: { id: string; name: string };
};

