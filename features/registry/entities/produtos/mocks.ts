import type { RegistryRecord } from "@/features/registry/adapters";
import type { ProdutoData } from "./types";

const now = new Date().toISOString();

export const mockProdutos: RegistryRecord<ProdutoData>[] = [
  {
    id: "prd_1001",
    version: 1,
    status: "active",
    createdAt: now,
    updatedAt: now,
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "",
    audit: [{ id: "audit_prd_1001", date: now, userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: { vendas: 12, condicionais: 2 },
    data: {
      nome: "Armação Titanium Prime 52",
      codigoInterno: "ARM-1001",
      sku: "ARM-TIT-52-BLK",
      codigoBarras: "7891234567890",
      descricao: "Armação premium em titânio",
      categoria: "Armações",
      subcategoria: "Metal",
      marca: "VisionLux",
      modelo: "Prime 52",
      colecao: "2026",
      tipo: "produto",
      status: "active",
      categoriaOptica: "armacao",
      fiscal: {
        ncm: "90031100",
        cest: "2800400",
        cfopPadrao: "5102",
        cstIcms: "00",
        cstPis: "01",
        cstCofins: "01",
        origemProduto: "0",
        ibs: 10,
        cbs: 8
      },
      precoCustos: {
        custo: 220,
        precoVenda: 490,
        margem: 122.73,
        precoPromocional: 459,
        tabelaPreco: "Varejo Premium",
        comissao: 3.5,
        precoPorFilial: [
          { branchName: "Matriz", price: 490 },
          { branchName: "Unidade Centro", price: 510 }
        ]
      },
      estoque: {
        controlaEstoque: true,
        branchName: "Matriz",
        localizacao: "A1-03",
        estoqueAtual: 32,
        estoqueMinimo: 8,
        estoqueMaximo: 90,
        reservado: 3,
        emCondicional: 2,
        emTransito: 5,
        disponivel: 22
      },
      variacoes: [
        { sku: "ARM-TIT-52-BLK", cor: "Preto", tamanho: "52", material: "Titânio", genero: "Unissex" },
        { sku: "ARM-TIT-52-BRN", cor: "Marrom", tamanho: "52", material: "Titânio", genero: "Unissex" }
      ],
      opticoArmacao: { ponte: "18", haste: "145", frontal: "52", material: "Titânio", cor: "Preto" },
      fornecedores: [
        { fornecedorNome: "Ótica Distribuidora Sul", principal: true, precoCompra: 220, prazoEntregaDias: 7, codigoFornecedor: "F-3321" }
      ],
      midia: { imagemPrincipalUrl: "", galeriaUrls: [], arquivosTecnicos: [] },
      ultimaEntrada: {
        date: now,
        quantity: 10,
        channel: "fisico",
        note: "Reposição (PDV)"
      },
      ultimaSaida: {
        date: now,
        quantity: 2,
        channel: "ecommerce",
        note: "Pedido #EC-1021"
      },
      historicoResumo: "Produto com alto giro no PDV e integração NFC-e ativa."
    }
  }
];

