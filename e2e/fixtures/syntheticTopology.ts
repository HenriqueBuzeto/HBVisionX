/**
 * HB Vision X — Constantes e Mapeamentos dos Tenants Sintéticos (Gate 09-B / 09-C)
 * Alinhado estritamente com Gate09SyntheticTopology.cs
 */

export const GATE09_TOPOLOGY = {
  // Ótica A — Visão Nobre
  TenantA: {
    id: "a0000000-9999-4444-8888-000000000001",
    name: "Ótica Visão Nobre",
    branchId: "a0000000-9999-4444-8888-000000000011",
    users: {
      gerente: {
        email: "gerente.visao@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Gerente Geral",
      },
      vendedor: {
        email: "vendedor.visao@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Vendedor Óptico",
      },
      caixa: {
        email: "caixa.visao@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Operador de Caixa",
      },
      restrito: {
        email: "restrito.visao@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Operador Restrito (Sem Financeiro)",
      },
    },
    customers: {
      comCredito: {
        id: "a0000000-cccc-4444-8888-000000000001",
        name: "Marcos Vinicius de Souza",
        cpf: "11122233344",
        creditLimit: 3000.0,
      },
      semCredito: {
        id: "a0000000-cccc-4444-8888-000000000002",
        name: "Fernanda Lima de Oliveira",
        cpf: "22233344455",
        creditLimit: 0.0,
      },
    },
    products: {
      armacaoRayBan: {
        id: "a0000000-dddd-4444-8888-000000000001",
        code: "SKU-VN-RB-01",
        name: "Armação Ray-Ban Aviator",
        price: 550.0,
      },
      lenteEssilor: {
        id: "a0000000-dddd-4444-8888-000000000002",
        code: "SKU-VN-LEN-01",
        name: "Lente Essilor Crizal 1.67",
        price: 800.0,
      },
    },
  },

  // Ótica B — Rede Cristal
  TenantB: {
    id: "b0000000-9999-4444-8888-000000000002",
    name: "Rede Cristal de Óticas",
    matrizBranchId: "b0000000-9999-4444-8888-000000000011",
    shoppingBranchId: "b0000000-9999-4444-8888-000000000012",
    users: {
      diretor: {
        email: "diretor.cristal@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Diretor Geral (Acesso Rede)",
      },
      gerenteMatriz: {
        email: "gerente.matriz.cristal@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Gerente Matriz",
      },
      gerenteShopping: {
        email: "gerente.shopping.cristal@test.example",
        password: "Gate09!SyntheticPassword#2026",
        role: "Gerente Shopping (Restrito à Filial 2)",
      },
    },
    products: {
      armacaoPrada: {
        id: "b0000000-dddd-4444-8888-000000000001",
        code: "SKU-RC-PRD-01",
        name: "Armação Prada Cinema",
        price: 1850.0,
      },
    },
  },
};

