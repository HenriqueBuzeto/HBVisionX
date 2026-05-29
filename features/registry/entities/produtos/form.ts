import type { ProdutoDataValues } from "./schemas";

export const produtoDefaultValues: ProdutoDataValues = {
  nome: "",
  codigoInterno: "",
  sku: "",
  codigoBarras: "",
  descricao: "",
  categoria: "",
  subcategoria: "",
  marca: "",
  modelo: "",
  colecao: "",
  tipo: "produto",
  status: "active",
  categoriaOptica: "outro",
  fiscal: {
    ncm: "",
    cest: "",
    cfopPadrao: "",
    cstIcms: "",
    csosn: "",
    cstPis: "",
    cstCofins: "",
    origemProduto: "",
    codigoAnp: "",
    ibs: undefined,
    cbs: undefined,
    classificacaoTributariaFutura: "",
    naturezaOperacao: "",
    regraFiscalUf: ""
  },
  precoCustos: {
    custo: 0,
    precoVenda: 0,
    margem: undefined,
    precoPromocional: undefined,
    tabelaPreco: "",
    comissao: undefined,
    precoPorFilial: []
  },
  estoque: {
    controlaEstoque: true,
    branchName: "Matriz",
    localizacao: "",
    estoqueAtual: 0,
    estoqueMinimo: 0,
    estoqueMaximo: 0,
    reservado: 0,
    emCondicional: 0,
    emTransito: 0,
    disponivel: 0
  },
  variacoes: [],
  opticoArmacao: {
    ponte: "",
    haste: "",
    frontal: "",
    material: "",
    cor: ""
  },
  opticoLente: {
    tipoLente: undefined,
    indice: "",
    tratamento: "",
    fotossensivel: false,
    laboratorio: "",
    prazoDias: undefined
  },
  opticoLenteContato: {
    curvatura: "",
    diametro: "",
    grau: "",
    descarte: ""
  },
  fornecedores: [],
  midia: {
    imagemPrincipalUrl: "",
    galeriaUrls: [],
    arquivosTecnicos: []
  },
  historicoResumo: ""
};

