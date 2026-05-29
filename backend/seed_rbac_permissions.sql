-- ============================================
-- SEED RBAC - PERMISSÕES E PERFIS PADRÃO
-- ============================================
-- Execute este script manualmente no banco de dados PostgreSQL
-- Comando: psql -U seu_usuario -d otica_saas -f seed_rbac_permissions.sql

-- Criar os 5 perfis padrão
INSERT INTO public.profiles (id, tenant_id, name, description, status, type, hierarchy_level, is_system, requires_approval_for_sensitive_actions, created_at, updated_at)
VALUES
('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000000', 'Administrador', 'Acesso total a todo o sistema', 'active', 'system', 1, true, false, now(), now()),
('00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000000', 'Gerente', 'Acesso quase total, exceto configurações do sistema', 'active', 'system', 2, true, true, now(), now()),
('00000000-0000-0000-0000-000000000003', '00000000-0000-0000-0000-000000000000', 'Vendedor', 'Foco em comercial, óptica e clientes', 'active', 'system', 3, true, false, now(), now()),
('00000000-0000-0000-0000-000000000004', '00000000-0000-0000-0000-000000000000', 'Financeiro', 'Foco em financeiro, fiscal e relatórios', 'active', 'system', 3, true, false, now(), now()),
('00000000-0000-0000-0000-000000000005', '00000000-0000-0000-0000-000000000000', 'Operacional', 'Foco em estoque, compras e ordens de serviço', 'active', 'system', 3, true, false, now(), now())
ON CONFLICT (id) DO NOTHING;

-- Vamos criar as permissões por módulo
-- CADASTROS
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'cadastros.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'cadastros',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('clientes', 'clientes', 'Clientes'),
    ('fornecedores', 'fornecedores', 'Fornecedores'),
    ('medicos', 'medicos', 'Médicos'),
    ('laboratorios', 'laboratorios', 'Laboratórios'),
    ('usuarios', 'usuarios', 'Usuários'),
    ('cargos', 'cargos', 'Cargos'),
    ('empresas', 'empresas', 'Empresas'),
    ('filiais', 'filiais', 'Filiais'),
    ('produtos', 'produtos', 'Produtos')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- DASHBOARD
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'dashboard.' || a.action,
    'Dashboard - ' || a.action,
    'dashboard',
    'dashboard',
    a.action,
    'Dashboard - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- COMERCIAL
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'comercial.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'comercial',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('orcamentos', 'orcamentos', 'Orçamentos'),
    ('pedidos', 'pedidos', 'Pedidos'),
    ('prevendas', 'prevendas', 'Pré-vendas'),
    ('vendas', 'vendas', 'Vendas'),
    ('pdv', 'pdv', 'PDV'),
    ('trocas', 'trocas', 'Trocas e devoluções'),
    ('comissoes', 'comissoes', 'Comissões'),
    ('metas', 'metas', 'Metas de vendedores'),
    ('convenios', 'convenios', 'Convênios'),
    ('valepresente', 'vale_presente', 'Vale presente')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- ORDENS E LABORATÓRIO
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'ordens.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'ordens',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('ordensservico', 'ordens_servico', 'Ordens de serviço'),
    ('itensordem', 'itens_ordem', 'Itens da ordem'),
    ('pedidoslaboratorio', 'pedidos_laboratorio', 'Pedidos ao laboratório'),
    ('acompanhamento', 'acompanhamento', 'Acompanhamento laboratório'),
    ('statusproducao', 'status_producao', 'Status de produção'),
    ('filamontagem', 'fila_montagem', 'Fila de montagem'),
    ('remessas', 'remessas', 'Remessas'),
    ('conferencia', 'conferencia', 'Conferência'),
    ('entregas', 'entregas', 'Entregas')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- ESTOQUE
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'estoque.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'estoque',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('estoquegeral', 'estoque_geral', 'Estoque geral'),
    ('estoquefilial', 'estoque_filial', 'Estoque por filial'),
    ('movimentacoes', 'movimentacoes', 'Movimentações'),
    ('ajustes', 'ajustes', 'Ajustes'),
    ('transferencias', 'transferencias', 'Transferências'),
    ('reservas', 'reservas', 'Reservas'),
    ('inventario', 'inventario', 'Inventário'),
    ('condicional', 'condicional', 'Condicional'),
    ('consignacao', 'consignacao', 'Consignação'),
    ('estoqueminimo', 'estoque_minimo', 'Estoque mínimo'),
    ('produtosparados', 'produtos_parados', 'Produtos parados'),
    ('giroestoque', 'giro_estoque', 'Giro de estoque'),
    ('alertas', 'alertas', 'Alertas'),
    ('auditoria', 'auditoria', 'Auditoria')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- COMPRAS
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'compras.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'compras',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('pedidocompra', 'pedido_compra', 'Pedido de compra'),
    ('entradamercadorias', 'entrada_mercadorias', 'Entrada de mercadorias'),
    ('importacaoxml', 'importacao_xml', 'Importação XML'),
    ('conferencianota', 'conferencia_nota', 'Conferência de nota'),
    ('devolucaofornecedor', 'devolucao_fornecedor', 'Devolução ao fornecedor'),
    ('historicocompras', 'historico_compras', 'Histórico de compras')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- ÓPTICA
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'optica.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'optica',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('receitas', 'receitas', 'Receitas oftalmológicas'),
    ('historicoreceitas', 'historico_receitas', 'Histórico de receitas'),
    ('medidascliente', 'medidas_cliente', 'Medidas do cliente'),
    ('simulacaolentes', 'simulacao_lentes', 'Simulação de lentes'),
    ('adaptacaolentes', 'adaptacao_lentes', 'Adaptação de lentes'),
    ('garantias', 'garantias', 'Garantias'),
    ('retornos', 'retornos', 'Retornos')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- FINANCEIRO
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'financeiro.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'financeiro',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('caixa', 'caixa', 'Caixa'),
    ('mensalidades', 'mensalidades', 'Mensalidades'),
    ('contasreceber', 'contas_receber', 'Contas a receber'),
    ('contaspagar', 'contas_pagar', 'Contas a pagar'),
    ('fluxocaixa', 'fluxo_caixa', 'Fluxo de caixa'),
    ('planocontas', 'plano_contas', 'Plano de contas'),
    ('centrocustos', 'centro_custos', 'Centro de custos'),
    ('conciliacaobancaria', 'conciliacao_bancaria', 'Conciliação bancária'),
    ('dresimplificado', 'dre_simplificado', 'DRE simplificado')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- FISCAL
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'fiscal.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'fiscal',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('configuracaofiscal', 'configuracao_fiscal', 'Configuração fiscal'),
    ('naturezaoperacao', 'natureza_operacao', 'Natureza de operação'),
    ('cfop', 'cfop', 'CFOP'),
    ('ncm', 'ncm', 'NCM'),
    ('regrastributarias', 'regras_tributarias', 'Regras tributárias'),
    ('nfce', 'nfce', 'NFC-e'),
    ('nfe', 'nfe', 'NF-e'),
    ('cancelamentos', 'cancelamentos', 'Cancelamentos'),
    ('cartacorrecao', 'carta_correcao', 'Carta de correção'),
    ('inutilizacao', 'inutilizacao', 'Inutilização'),
    ('xmlemitidos', 'xml_emitidos', 'XML emitidos'),
    ('xmlrecebidos', 'xml_recebidos', 'XML recebidos'),
    ('certificadodigital', 'certificado_digital', 'Certificado digital')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- CRM / PÓS-VENDA
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'crm.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'crm',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('carteiraclientes', 'carteira_clientes', 'Carteira de clientes'),
    ('historicocliente', 'historico_cliente', 'Histórico do cliente'),
    ('campanhas', 'campanhas', 'Campanhas'),
    ('lembretesretorno', 'lembretes_retorno', 'Lembretes de retorno'),
    ('aniversariantes', 'aniversariantes', 'Aniversariantes'),
    ('fidelidade', 'fidelidade', 'Fidelidade'),
    ('indicacoes', 'indicacoes', 'Indicações'),
    ('posvenda', 'pos_venda', 'Pós-venda'),
    ('pesquisasatisfacao', 'pesquisa_satisfacao', 'Pesquisa de satisfação')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- SISTEMA
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order)
SELECT
    gen_random_uuid(),
    'sistema.' || r.code || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'sistema',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions)
FROM (VALUES
    ('relatorios', 'relatorios', 'Relatórios'),
    ('ecommerce', 'ecommerce', 'E-commerce'),
    ('configuracoes', 'configuracoes', 'Configurações'),
    ('ajuda', 'ajuda', 'Ajuda')
) AS r(code, resource, display_name)
CROSS JOIN (VALUES
    ('visualizar', 'Visualizar'),
    ('criar', 'Criar'),
    ('editar', 'Editar'),
    ('excluir', 'Excluir'),
    ('aprovar', 'Aprovar'),
    ('exportar', 'Exportar')
) AS a(action, display_name)
ON CONFLICT DO NOTHING;

-- Agora vamos atribuir as permissões padrão para cada perfil
-- ADMINISTRADOR: Todas as permissões
INSERT INTO public.profile_permissions (tenant_id, profile_id, permission_id, access_mode)
SELECT
    '00000000-0000-0000-0000-000000000000',
    '00000000-0000-0000-0000-000000000001',
    p.id,
    'allow'
FROM public.permissions p
ON CONFLICT (tenant_id, profile_id, permission_id) DO NOTHING;

-- GERENTE: Acesso quase total, exceto configurações do sistema
INSERT INTO public.profile_permissions (tenant_id, profile_id, permission_id, access_mode)
SELECT
    '00000000-0000-0000-0000-000000000000',
    '00000000-0000-0000-0000-000000000002',
    p.id,
    CASE WHEN p.module = 'sistema' AND p.resource = 'configuracoes' THEN 'deny' ELSE 'allow' END
FROM public.permissions p
ON CONFLICT (tenant_id, profile_id, permission_id) DO NOTHING;

-- VENDEDOR: Foco em comercial, óptica e clientes
INSERT INTO public.profile_permissions (tenant_id, profile_id, permission_id, access_mode)
SELECT
    '00000000-0000-0000-0000-000000000000',
    '00000000-0000-0000-0000-000000000003',
    p.id,
    CASE 
        WHEN p.module IN ('comercial', 'optica', 'cadastros') AND p.resource IN ('clientes', 'medicos', 'laboratorios') THEN 'allow'
        WHEN p.module = 'comercial' AND p.action IN ('visualizar', 'criar') THEN 'allow'
        WHEN p.module = 'optica' AND p.action IN ('visualizar', 'criar') THEN 'allow'
        ELSE 'deny'
    END
FROM public.permissions p
ON CONFLICT (tenant_id, profile_id, permission_id) DO NOTHING;

-- FINANCEIRO: Foco em financeiro, fiscal e relatórios
INSERT INTO public.profile_permissions (tenant_id, profile_id, permission_id, access_mode)
SELECT
    '00000000-0000-0000-0000-000000000000',
    '00000000-0000-0000-0000-000000000004',
    p.id,
    CASE 
        WHEN p.module IN ('financeiro', 'fiscal', 'sistema') AND p.resource IN ('relatorios', 'caixa', 'contas_receber', 'contas_pagar', 'fluxo_caixa') THEN 'allow'
        WHEN p.module = 'financeiro' AND p.action IN ('visualizar', 'criar', 'editar') THEN 'allow'
        WHEN p.module = 'fiscal' AND p.action IN ('visualizar', 'exportar') THEN 'allow'
        WHEN p.module = 'sistema' AND p.resource = 'relatorios' AND p.action = 'visualizar' THEN 'allow'
        ELSE 'deny'
    END
FROM public.permissions p
ON CONFLICT (tenant_id, profile_id, permission_id) DO NOTHING;

-- OPERACIONAL: Foco em estoque, compras e ordens de serviço
INSERT INTO public.profile_permissions (tenant_id, profile_id, permission_id, access_mode)
SELECT
    '00000000-0000-0000-0000-000000000000',
    '00000000-0000-0000-0000-000000000005',
    p.id,
    CASE 
        WHEN p.module IN ('estoque', 'compras', 'ordens') THEN 'allow'
        WHEN p.module = 'estoque' AND p.action IN ('visualizar', 'criar', 'editar') THEN 'allow'
        WHEN p.module = 'compras' AND p.action IN ('visualizar', 'criar') THEN 'allow'
        WHEN p.module = 'ordens' AND p.action IN ('visualizar', 'criar', 'editar') THEN 'allow'
        ELSE 'deny'
    END
FROM public.permissions p
ON CONFLICT (tenant_id, profile_id, permission_id) DO NOTHING;

-- Verificar resultado
SELECT 
    p.name as perfil,
    COUNT(pp.permission_id) as total_permissoes
FROM public.profiles p
LEFT JOIN public.profile_permissions pp ON p.id = pp.profile_id
WHERE p.id IN (
    '00000000-0000-0000-0000-000000000001',
    '00000000-0000-0000-0000-000000000002',
    '00000000-0000-0000-0000-000000000003',
    '00000000-0000-0000-0000-000000000004',
    '00000000-0000-0000-0000-000000000005'
)
GROUP BY p.name, p.hierarchy_level
ORDER BY p.hierarchy_level;
