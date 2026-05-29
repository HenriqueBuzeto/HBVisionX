-- Seed permissions for all modules
-- Esta migration popula as permissões de todos os módulos do sistema óptica

-- Primeiro, vamos criar os 5 perfis padrão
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'cadastros.' || r.resource || '.' || a.action,
    r.resource || ' - ' || a.action,
    'cadastros',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('clientes', 'Clientes'),
    ('fornecedores', 'Fornecedores'),
    ('medicos', 'Médicos'),
    ('laboratorios', 'Laboratórios'),
    ('usuarios', 'Usuários'),
    ('cargos', 'Cargos'),
    ('empresas', 'Empresas'),
    ('filiais', 'Filiais'),
    ('produtos', 'Produtos')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'dashboard.' || a.action,
    'Dashboard - ' || a.action,
    'dashboard',
    'dashboard',
    a.action,
    'Dashboard - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'comercial.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'comercial',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('orcamentos', 'Orçamentos'),
    ('pedidos', 'Pedidos'),
    ('prevendas', 'Pré-vendas'),
    ('vendas', 'Vendas'),
    ('pdv', 'PDV'),
    ('trocas', 'Trocas e devoluções'),
    ('comissoes', 'Comissões'),
    ('metas', 'Metas de vendedores'),
    ('convenios', 'Convênios'),
    ('vale_presente', 'Vale presente')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'ordens.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'ordens',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('ordens_servico', 'Ordens de serviço'),
    ('itens_ordem', 'Itens da ordem'),
    ('pedidos_laboratorio', 'Pedidos ao laboratório'),
    ('acompanhamento', 'Acompanhamento laboratório'),
    ('status_producao', 'Status de produção'),
    ('fila_montagem', 'Fila de montagem'),
    ('remessas', 'Remessas'),
    ('conferencia', 'Conferência'),
    ('entregas', 'Entregas')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'estoque.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'estoque',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('estoque_geral', 'Estoque geral'),
    ('estoque_filial', 'Estoque por filial'),
    ('movimentacoes', 'Movimentações'),
    ('ajustes', 'Ajustes'),
    ('transferencias', 'Transferências'),
    ('reservas', 'Reservas'),
    ('inventario', 'Inventário'),
    ('condicional', 'Condicional'),
    ('consignacao', 'Consignação'),
    ('estoque_minimo', 'Estoque mínimo'),
    ('produtos_parados', 'Produtos parados'),
    ('giro_estoque', 'Giro de estoque'),
    ('alertas', 'Alertas'),
    ('auditoria', 'Auditoria')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'compras.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'compras',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('pedido_compra', 'Pedido de compra'),
    ('entrada_mercadorias', 'Entrada de mercadorias'),
    ('importacao_xml', 'Importação XML'),
    ('conferencia_nota', 'Conferência de nota'),
    ('devolucao_fornecedor', 'Devolução ao fornecedor'),
    ('historico_compras', 'Histórico de compras')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'optica.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'optica',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('receitas', 'Receitas oftalmológicas'),
    ('historico_receitas', 'Histórico de receitas'),
    ('medidas_cliente', 'Medidas do cliente'),
    ('simulacao_lentes', 'Simulação de lentes'),
    ('adaptacao_lentes', 'Adaptação de lentes'),
    ('garantias', 'Garantias'),
    ('retornos', 'Retornos')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'financeiro.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'financeiro',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('caixa', 'Caixa'),
    ('mensalidades', 'Mensalidades'),
    ('contas_receber', 'Contas a receber'),
    ('contas_pagar', 'Contas a pagar'),
    ('fluxo_caixa', 'Fluxo de caixa'),
    ('plano_contas', 'Plano de contas'),
    ('centro_custos', 'Centro de custos'),
    ('conciliacao_bancaria', 'Conciliação bancária'),
    ('dre_simplificado', 'DRE simplificado')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'fiscal.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'fiscal',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('configuracao_fiscal', 'Configuração fiscal'),
    ('natureza_operacao', 'Natureza de operação'),
    ('cfop', 'CFOP'),
    ('ncm', 'NCM'),
    ('regras_tributarias', 'Regras tributárias'),
    ('nfce', 'NFC-e'),
    ('nfe', 'NF-e'),
    ('cancelamentos', 'Cancelamentos'),
    ('carta_correcao', 'Carta de correção'),
    ('inutilizacao', 'Inutilização'),
    ('xml_emitidos', 'XML emitidos'),
    ('xml_recebidos', 'XML recebidos'),
    ('certificado_digital', 'Certificado digital')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'crm.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'crm',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('carteira_clientes', 'Carteira de clientes'),
    ('historico_cliente', 'Histórico do cliente'),
    ('campanhas', 'Campanhas'),
    ('lembretes_retorno', 'Lembretes de retorno'),
    ('aniversariantes', 'Aniversariantes'),
    ('fidelidade', 'Fidelidade'),
    ('indicacoes', 'Indicações'),
    ('pos_venda', 'Pós-venda'),
    ('pesquisa_satisfacao', 'Pesquisa de satisfação')
) AS r(resource, display_name)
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
INSERT INTO public.permissions (id, code, description, module, resource, action, display_name, sort_order, created_at, updated_at)
SELECT
    gen_random_uuid(),
    'sistema.' || r.resource || '.' || a.action,
    r.display_name || ' - ' || a.action,
    'sistema',
    r.resource,
    a.action,
    r.display_name || ' - ' || a.display_name,
    ROW_NUMBER() OVER () + (SELECT COALESCE(MAX(sort_order), 0) FROM public.permissions),
    now(),
    now()
FROM (VALUES
    ('relatorios', 'Relatórios'),
    ('ecommerce', 'E-commerce'),
    ('configuracoes', 'Configurações'),
    ('ajuda', 'Ajuda')
) AS r(resource, display_name)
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
