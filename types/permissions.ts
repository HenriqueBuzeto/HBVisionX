// RBAC Permission Types

export type PermissionAction = 'visualizar' | 'criar' | 'editar' | 'excluir' | 'aprovar' | 'exportar';

export interface Permission {
  id: string;
  code: string; // "modulo.submodulo.acao" (camelCase)
  description: string;
  module: string; // "cadastros", "comercial", etc.
  resource: string; // "clientes", "pedidos", etc. (com underscores)
  action: PermissionAction;
  displayName: string;
  sortOrder: number;
}

export interface Profile {
  id: string;
  tenantId: string;
  name: string;
  description: string;
  status: string;
  type: string;
  hierarchyLevel: number;
  isSystem: boolean;
  requiresApprovalForSensitiveActions: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface ProfilePermission {
  tenantId: string;
  profileId: string;
  permissionId: string;
  accessMode: 'allow' | 'deny';
}

export interface UserPermissionOverride {
  id: string;
  tenantId: string;
  userId: string;
  permissionId: string;
  granted: boolean;
  grantedByUserId: string | null;
  reason: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface ModuleConfig {
  module: string;
  displayName: string;
  submodules: SubmoduleConfig[];
}

export interface SubmoduleConfig {
  resource: string; // com underscores (ex: "pedidos_compra")
  displayName: string;
}

export interface UserPermissionState {
  selectedRoleId: string;
  rolePermissions: Record<string, boolean>; // base do perfil
  overrides: Record<string, boolean>; // customizações
  isDirty: boolean;
}

// Chave de permissão: "modulo.submodulo.acao"
// Ex: "financeiro.caixa.visualizar"

export const PERMISSION_ACTIONS: PermissionAction[] = [
  'visualizar',
  'criar',
  'editar',
  'excluir',
  'aprovar',
  'exportar',
];

export const MODULE_CONFIGS: ModuleConfig[] = [
  {
    module: 'cadastros',
    displayName: 'Cadastros',
    submodules: [
      { resource: 'clientes', displayName: 'Clientes' },
      { resource: 'fornecedores', displayName: 'Fornecedores' },
      { resource: 'medicos', displayName: 'Médicos' },
      { resource: 'laboratorios', displayName: 'Laboratórios' },
      { resource: 'usuarios', displayName: 'Usuários' },
      { resource: 'cargos', displayName: 'Cargos' },
      { resource: 'produtos', displayName: 'Produtos' },
    ],
  },
  {
    module: 'dashboard',
    displayName: 'Dashboard',
    submodules: [
      { resource: 'dashboard', displayName: 'Visão geral' },
      { resource: 'indicadores', displayName: 'Indicadores' },
      { resource: 'agenda', displayName: 'Agenda do dia' },
      { resource: 'pedidos_pendentes', displayName: 'Pedidos pendentes' },
      { resource: 'alertas', displayName: 'Alertas' },
      { resource: 'resumo_financeiro', displayName: 'Resumo financeiro' },
    ],
  },
  {
    module: 'comercial',
    displayName: 'Comercial',
    submodules: [
      { resource: 'orcamentos', displayName: 'Orçamentos' },
      { resource: 'pedidos', displayName: 'Pedidos' },
      { resource: 'prevendas', displayName: 'Pré-vendas' },
      { resource: 'vendas', displayName: 'Vendas' },
      { resource: 'pdv', displayName: 'PDV' },
      { resource: 'trocas', displayName: 'Trocas e devoluções' },
      { resource: 'comissoes', displayName: 'Comissões' },
      { resource: 'metas', displayName: 'Metas de vendedores' },
      { resource: 'convenios', displayName: 'Convênios' },
      { resource: 'vale_presente', displayName: 'Vale presente' },
    ],
  },
  {
    module: 'ordens',
    displayName: 'Ordens e Laboratório',
    submodules: [
      { resource: 'ordens_servico', displayName: 'Ordens de serviço' },
      { resource: 'itens_ordem', displayName: 'Itens da ordem' },
      { resource: 'pedidos_laboratorio', displayName: 'Pedidos ao laboratório' },
      { resource: 'acompanhamento', displayName: 'Acompanhamento' },
      { resource: 'status_producao', displayName: 'Status de produção' },
      { resource: 'fila_montagem', displayName: 'Fila de montagem' },
      { resource: 'remessas', displayName: 'Remessas' },
      { resource: 'entregas', displayName: 'Entregas' },
    ],
  },
  {
    module: 'estoque',
    displayName: 'Estoque',
    submodules: [
      { resource: 'estoque_geral', displayName: 'Estoque geral' },
      { resource: 'estoque_filial', displayName: 'Estoque por filial' },
      { resource: 'movimentacoes', displayName: 'Movimentações' },
      { resource: 'ajustes', displayName: 'Ajustes' },
      { resource: 'transferencias', displayName: 'Transferências' },
      { resource: 'inventario', displayName: 'Inventário' },
      { resource: 'estoque_minimo', displayName: 'Estoque mínimo' },
      { resource: 'giro_estoque', displayName: 'Giro de estoque' },
    ],
  },
  {
    module: 'compras',
    displayName: 'Compras',
    submodules: [
      { resource: 'pedido_compra', displayName: 'Pedido de compra' },
      { resource: 'entrada_mercadorias', displayName: 'Entrada de mercadorias' },
      { resource: 'importacao_xml', displayName: 'Importação XML' },
      { resource: 'conferencia_nota', displayName: 'Conferência de nota' },
      { resource: 'devolucao_fornecedor', displayName: 'Devolução ao fornecedor' },
      { resource: 'historico_compras', displayName: 'Histórico de compras' },
    ],
  },
  {
    module: 'optica',
    displayName: 'Óptica',
    submodules: [
      { resource: 'receitas', displayName: 'Receitas oftalmológicas' },
      { resource: 'historico_receitas', displayName: 'Histórico de receitas' },
      { resource: 'medidas_cliente', displayName: 'Medidas do cliente' },
      { resource: 'simulacao_lentes', displayName: 'Simulação de lentes' },
      { resource: 'adaptacao_lentes', displayName: 'Adaptação de lentes' },
      { resource: 'garantias', displayName: 'Garantias' },
      { resource: 'retornos', displayName: 'Retornos' },
    ],
  },
  {
    module: 'financeiro',
    displayName: 'Financeiro',
    submodules: [
      { resource: 'caixa', displayName: 'Caixa' },
      { resource: 'mensalidades', displayName: 'Mensalidades' },
      { resource: 'contas_receber', displayName: 'Contas a receber' },
      { resource: 'contas_pagar', displayName: 'Contas a pagar' },
      { resource: 'fluxo_caixa', displayName: 'Fluxo de caixa' },
      { resource: 'plano_contas', displayName: 'Plano de contas' },
      { resource: 'centro_custos', displayName: 'Centro de custos' },
      { resource: 'conciliacao_bancaria', displayName: 'Conciliação bancária' },
      { resource: 'dre_simplificado', displayName: 'DRE' },
    ],
  },
  {
    module: 'fiscal',
    displayName: 'Fiscal',
    submodules: [
      { resource: 'configuracao_fiscal', displayName: 'Config. fiscal' },
      { resource: 'natureza_operacao', displayName: 'Natureza de operação' },
      { resource: 'cfop', displayName: 'CFOP' },
      { resource: 'ncm', displayName: 'NCM' },
      { resource: 'regras_tributarias', displayName: 'Regras tributárias' },
      { resource: 'nfce', displayName: 'NFC-e' },
      { resource: 'nfe', displayName: 'NF-e' },
      { resource: 'cancelamentos', displayName: 'Cancelamentos' },
      { resource: 'xml_emitidos', displayName: 'XML emitidos' },
      { resource: 'certificado_digital', displayName: 'Certificado digital' },
    ],
  },
  {
    module: 'crm',
    displayName: 'CRM / Pós-Venda',
    submodules: [
      { resource: 'carteira_clientes', displayName: 'Carteira de clientes' },
      { resource: 'historico_cliente', displayName: 'Histórico do cliente' },
      { resource: 'campanhas', displayName: 'Campanhas' },
      { resource: 'lembretes_retorno', displayName: 'Lembretes de retorno' },
      { resource: 'fidelidade', displayName: 'Fidelidade' },
      { resource: 'pos_venda', displayName: 'Pós-venda' },
      { resource: 'pesquisa_satisfacao', displayName: 'Pesquisa de satisfação' },
    ],
  },
  {
    module: 'sistema',
    displayName: 'Sistema',
    submodules: [
      { resource: 'relatorios', displayName: 'Relatórios' },
      { resource: 'ecommerce', displayName: 'E-commerce' },
      { resource: 'configuracoes', displayName: 'Configurações' },
      { resource: 'ajuda', displayName: 'Ajuda' },
    ],
  },
];
