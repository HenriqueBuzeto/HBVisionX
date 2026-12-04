using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public static class PermissionCatalogSeed
{
    public static readonly (string Code, string DisplayName, string Description, string Module, string Resource, string Action, string RiskLevel, bool SupportsScope, bool SupportsPolicy, string? PolicyKey, string? Dependencies, int SortOrder)[] AllPermissions =
    [
        // 1. Dashboard
        ("dashboard.view", "Acessar Dashboard", "Permite acesso a visao geral do dashboard", "Dashboard", "Overview", "View", "LOW", true, false, null, null, 10),
        ("dashboard.kpi.sales_count.view", "Ver Qtd de Vendas Hoje", "Exibe card de volume de vendas", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 11),
        ("dashboard.kpi.revenue.view", "Ver Faturamento Hoje", "Exibe card com valor em R$ faturado no dia", "Dashboard", "KPI", "View", "MEDIUM", true, false, null, "dashboard.view", 12),
        ("dashboard.kpi.average_ticket.view", "Ver Ticket Medio", "Exibe card com ticket medio do dia", "Dashboard", "KPI", "View", "MEDIUM", true, false, null, "dashboard.view", 13),
        ("dashboard.kpi.canceled_count.view", "Ver Qtd Cancelamentos", "Exibe volume de vendas canceladas", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 14),
        ("dashboard.kpi.canceled_amount.view", "Ver Valor Cancelado", "Exibe valor total cancelado", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 15),
        ("dashboard.kpi.received_today.view", "Ver Recebimentos Hoje", "Exibe total recebido em caixa e banco", "Dashboard", "KPI", "View", "MEDIUM", true, false, null, "dashboard.view", 16),
        ("dashboard.kpi.cash_balance.view", "Ver Saldo Atual de Caixa", "Exibe saldo disponivel nas sessoes de caixa", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 17),
        ("dashboard.kpi.expected_balance.view", "Ver Saldo Previsto", "Exibe projecao financeira futura", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 18),
        ("dashboard.kpi.delinquency_amount.view", "Ver Total Inadimplencia", "Exibe valor total em atraso de clientes", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 19),
        ("dashboard.kpi.delinquent_count.view", "Ver Qtd Inadimplentes", "Exibe contagem de clientes inadimplentes", "Dashboard", "KPI", "View", "HIGH", true, false, null, "dashboard.view", 20),
        ("dashboard.kpi.low_stock.view", "Ver Alerta Baixo Estoque", "Exibe contagem de itens em estoque baixo", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 21),
        ("dashboard.kpi.critical_stock.view", "Ver Estoque Critico", "Exibe contagem de itens com estoque zerado", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 22),
        ("dashboard.kpi.no_turnover.view", "Ver Produtos Sem Giro", "Exibe contagem de itens parados > 30 dias", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 23),
        ("dashboard.kpi.stock_value.view", "Ver Valor Total do Estoque", "Exibe valor em R$ do estoque a preco de custo", "Dashboard", "KPI", "View", "CRITICAL", true, false, null, "dashboard.view", 24),
        ("dashboard.kpi.active_customers.view", "Ver Clientes Ativos", "Exibe total de clientes ativos na base", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 25),
        ("dashboard.kpi.vip_customers.view", "Ver Clientes VIP", "Exibe contagem de clientes VIPs/alta renda", "Dashboard", "KPI", "View", "LOW", true, false, null, "dashboard.view", 26),
        ("dashboard.chart.sales_trend.view", "Ver Grafico Tendencia Vendas", "Exibe evolucao de vendas dos ultimos 7 dias", "Dashboard", "Chart", "View", "MEDIUM", true, false, null, "dashboard.view", 27),
        ("dashboard.chart.cash_flow.view", "Ver Grafico Fluxo Entradas/Saidas", "Exibe comparativo de entradas vs saidas", "Dashboard", "Chart", "View", "HIGH", true, false, null, "dashboard.view", 28),
        ("dashboard.widget.birthdays.view", "Ver Aniversariantes", "Exibe widget e contatos de aniversariantes", "Dashboard", "Widget", "View", "LOW", true, false, null, "dashboard.view", 29),
        ("dashboard.export", "Exportar Dashboard", "Permite download do consolidado em CSV/Excel", "Dashboard", "Overview", "Export", "MEDIUM", true, false, null, "dashboard.view", 30),

        // 2. Customers
        ("customers.view", "Visualizar Clientes", "Listar e consultar ficha de clientes", "Customers", "Registry", "View", "LOW", true, false, null, null, 100),
        ("customers.create", "Cadastrar Clientes", "Incluir novos clientes no sistema", "Customers", "Registry", "Create", "LOW", true, false, null, "customers.view", 101),
        ("customers.edit", "Editar Clientes", "Alterar dados cadastrais, contato e endereco", "Customers", "Registry", "Edit", "MEDIUM", true, false, null, "customers.view", 102),
        ("customers.delete", "Excluir/Inativar Clientes", "Inativar ou remover cadastro de cliente", "Customers", "Registry", "Delete", "HIGH", true, false, null, "customers.view", 103),
        ("customers.financial.view", "Ver Dados Financeiros", "Consultar historico financeiro e parcelas", "Customers", "Financial", "View", "MEDIUM", true, false, null, "customers.view", 104),
        ("customers.credit_limit.edit", "Alterar Limite de Credito", "Definir ou alterar limite de credito proprio", "Customers", "Credit", "Edit", "HIGH", true, true, "customers.credit_limit.max_grant", "customers.view", 105),
        ("customers.block", "Bloquear/Desbloquear Cliente", "Impedir ou autorizar vendas a prazo/crediario", "Customers", "Status", "Block", "HIGH", true, false, null, "customers.view", 106),
        ("customers.export", "Exportar Base de Clientes", "Download da base de clientes para CSV/Excel", "Customers", "Registry", "Export", "HIGH", true, false, null, "customers.view", 107),
        ("customers.sensitive_data.view", "Ver Dados Sensiveis (LGPD)", "Visualizar CPF, documentos e observacoes sigilosas", "Customers", "Security", "View", "HIGH", true, false, null, "customers.view", 108),
        ("customers.tags.manage", "Gerenciar Tags de Clientes", "Criar, editar e vincular etiquetas de segmentacao", "Customers", "Tags", "Manage", "LOW", true, false, null, "customers.view", 109),
        ("customers.agreements.view", "Consultar Convenios", "Visualizar parcerias e convenios vinculados", "Customers", "Agreements", "View", "LOW", true, false, null, "customers.view", 110),
        ("customers.groups.view", "Consultar Grupos de Clientes", "Visualizar grupos de afinidade e categorias", "Customers", "Groups", "View", "LOW", true, false, null, "customers.view", 111),
        ("customers.appointments.view", "Consultar Agenda de Atendimentos", "Ver agenda de consultas e retornos", "Customers", "Appointments", "View", "LOW", true, false, null, "customers.view", 112),

        // 3. Sales
        ("sales.view", "Visualizar Vendas", "Consultar historico de vendas", "Sales", "Pos", "View", "LOW", true, false, null, null, 200),
        ("sales.create", "Criar Venda / Balcao", "Iniciar pedido ou atendimento no PDV", "Sales", "Pos", "Create", "LOW", true, false, null, "sales.view", 201),
        ("sales.complete", "Finalizar Venda", "Concluir venda, gravar pagamentos e baixar estoque", "Sales", "Pos", "Complete", "MEDIUM", true, false, null, "sales.create", 202),
        ("sales.discount.apply", "Aplicar Desconto", "Conceder desconto manual em itens ou total", "Sales", "Pos", "Discount", "MEDIUM", true, true, "sales.discount.max_percent", "sales.create", 203),
        ("sales.discount.override", "Autorizar Desconto Superior", "Liberar desconto acima da policy do vendedor", "Sales", "Pos", "DiscountOverride", "HIGH", true, false, null, "sales.discount.apply", 204),
        ("sales.cost.view", "Visualizar Custo e Margem", "Ver custo de aquisicao e margem do item no PDV", "Sales", "Pos", "CostView", "HIGH", true, false, null, "sales.view", 205),
        ("sales.cancel", "Cancelar Venda Concluida", "Cancelar venda finalizada e estornar movimentacoes", "Sales", "Pos", "Cancel", "CRITICAL", true, false, null, "sales.view", 206),
        ("sales.reopen", "Reabrir Venda", "Reabrir venda em aberto ou em manutencao", "Sales", "Pos", "Reopen", "HIGH", true, false, null, "sales.view", 207),
        ("sales.seller.change", "Alterar Vendedor da Venda", "Alterar vendedor comissionado no pedido", "Sales", "Pos", "ChangeSeller", "MEDIUM", true, false, null, "sales.create", 208),
        ("sales.price.override", "Alterar Preco Unitario", "Alterar tabela de preco base do produto", "Sales", "Pos", "PriceOverride", "HIGH", true, false, null, "sales.create", 209),
        ("sales.print", "Imprimir Comprovante / Pedido", "Imprimir via do cliente ou ordem de separacao", "Sales", "Pos", "Print", "LOW", true, false, null, "sales.view", 210),
        ("sales.goals.view", "Consultar Metas Comerciais", "Visualizar metas da equipe e vendedores", "Sales", "Goals", "View", "LOW", true, false, null, null, 211),
        ("sales.goals.manage", "Gerenciar Metas Comerciais", "Criar e ajustar metas de faturamento e cotas", "Sales", "Goals", "Manage", "HIGH", true, false, null, "sales.goals.view", 212),

        // 4. Cash
        ("cash.access", "Acessar Frente de Caixa", "Abrir modulo de gestao de caixa", "Cash", "Session", "Access", "LOW", true, false, null, null, 300),
        ("cash.session.view", "Visualizar Sessao de Caixa", "Consultar dados da sessao em andamento", "Cash", "Session", "View", "LOW", true, false, null, "cash.access", 301),
        ("cash.session.open", "Abrir Sessao de Caixa", "Iniciar abertura de caixa com saldo inicial", "Cash", "Session", "Open", "MEDIUM", true, false, null, "cash.access", 302),
        ("cash.session.close", "Fechar Proprio Caixa", "Realizar fechamento cego ou conferencia de caixa", "Cash", "Session", "Close", "MEDIUM", true, false, null, "cash.session.open", 303),
        ("cash.session.close_others", "Fechar Caixa de Terceiros", "Forcar fechamento de sessao de outro operador", "Cash", "Session", "CloseOthers", "HIGH", true, false, null, "cash.session.close", 304),
        ("cash.balance.view", "Ver Saldo Esperado e Divergencia", "Ver valor apurado pelo sistema vs informado", "Cash", "Session", "BalanceView", "HIGH", true, false, null, "cash.session.view", 305),
        ("cash.withdraw.create", "Realizar Sangria", "Retirada de valores do caixa para cofre/deposito", "Cash", "Movement", "Withdraw", "HIGH", true, true, "cash.withdraw.max_amount", "cash.session.view", 306),
        ("cash.supply.create", "Realizar Suprimento", "Aporte de troco/valores no caixa", "Cash", "Movement", "Supply", "MEDIUM", true, false, null, "cash.session.view", 307),
        ("cash.movement.cancel", "Cancelar Movimentacao", "Estornar sangria ou suprimento lancado", "Cash", "Movement", "Cancel", "HIGH", true, false, null, "cash.session.view", 308),
        ("cash.reports.view", "Relatorio de Fechamento", "Visualizar relatorio consolidado de caixa", "Cash", "Reports", "View", "MEDIUM", true, false, null, "cash.access", 309),

        // 5. OS
        ("os.view", "Visualizar Ordens de Servico", "Listar e consultar OSs opticas", "OS", "Order", "View", "LOW", true, false, null, null, 400),
        ("os.create", "Criar Ordem de Servico", "Lancar prescricao, armacao e lentes", "OS", "Order", "Create", "LOW", true, false, null, "os.view", 401),
        ("os.edit", "Editar OS Aberta", "Alterar medidas (DNP, altura, dioptria)", "OS", "Order", "Edit", "MEDIUM", true, false, null, "os.view", 402),
        ("os.lab.manage", "Gerenciar Pedido de Laboratorio", "Enviar para surfacagem/montagem ou trocar lab", "OS", "Lab", "Manage", "MEDIUM", true, false, null, "os.view", 403),
        ("os.inspection.execute", "Realizar Quality Check", "Conferir medidas e aprovar no lensometro", "OS", "Inspection", "Execute", "LOW", true, false, null, "os.view", 404),
        ("os.deliver", "Entregar OS ao Cliente", "Finalizar OS com termo de entrega", "OS", "Order", "Deliver", "LOW", true, false, null, "os.view", 405),
        ("os.cancel", "Cancelar Ordem de Servico", "Cancelar OS e estornar insumos alocados", "OS", "Order", "Cancel", "HIGH", true, false, null, "os.view", 406),
        ("os.cost.view", "Ver Custos de Laboratorio e Lentes", "Consultar tabela de custo tecnico do trabalho", "OS", "Cost", "View", "HIGH", true, false, null, "os.view", 407),
        ("os.print", "Imprimir OS / Ordem de Servico", "Imprimir envelope de laboratorio", "OS", "Order", "Print", "LOW", true, false, null, "os.view", 408),

        // 6. Quotes & Returns
        ("quotes.view", "Visualizar Orcamentos", "Consultar propostas e orcamentos emitidos", "Quotes", "Quote", "View", "LOW", true, false, null, null, 500),
        ("quotes.create", "Criar Orcamento", "Lancar simulacao de preco e armacao", "Quotes", "Quote", "Create", "LOW", true, false, null, "quotes.view", 501),
        ("quotes.edit", "Editar Orcamento", "Alterar condicoes comerciais do orcamento", "Quotes", "Quote", "Edit", "LOW", true, false, null, "quotes.view", 502),
        ("quotes.delete", "Excluir Orcamento", "Remover orcamento expirado ou descartado", "Quotes", "Quote", "Delete", "MEDIUM", true, false, null, "quotes.view", 503),
        ("returns.view", "Visualizar Devolucoes/Trocas", "Consultar solicitacoes de troca e garantia", "Returns", "Return", "View", "LOW", true, false, null, null, 510),
        ("returns.create", "Iniciar Troca / Devolucao", "Lancar solicitacao de devolucao de mercadoria", "Returns", "Return", "Create", "MEDIUM", true, false, null, "returns.view", 511),
        ("returns.process", "Processar Troca / Gerar Credito", "Aprovar troca, receber produto e gerar vale", "Returns", "Return", "Process", "HIGH", true, false, null, "returns.create", 512),
        ("returns.cancel", "Cancelar Solicitacao de Devolucao", "Recusar ou cancelar processo de troca", "Returns", "Return", "Cancel", "HIGH", true, false, null, "returns.view", 513),

        // 7. Stock
        ("stock.view", "Visualizar Estoque", "Consultar saldo fisico e localizacao", "Stock", "Inventory", "View", "LOW", true, false, null, null, 600),
        ("stock.cost.view", "Visualizar Custo de Estoque", "Ver custo medio e valor contabil", "Stock", "Cost", "View", "HIGH", true, false, null, "stock.view", 601),
        ("stock.adjustment.create", "Criar Ajuste Manual", "Lancar perdas, quebras ou correcoes de saldo", "Stock", "Adjustment", "Create", "HIGH", true, false, null, "stock.view", 602),
        ("stock.adjustment.approve", "Aprovar Ajuste de Estoque", "Homologar ajuste de valor expressivo", "Stock", "Adjustment", "Approve", "HIGH", true, false, null, "stock.adjustment.create", 603),
        ("stock.transfer.create", "Criar Transferencia entre Lojas", "Enviar remessa de produtos para outra filial", "Stock", "Transfer", "Create", "MEDIUM", true, false, null, "stock.view", 604),
        ("stock.transfer.receive", "Receber Transferencia", "Conferir e dar entrada de remessa recebida", "Stock", "Transfer", "Receive", "MEDIUM", true, false, null, "stock.transfer.create", 605),
        ("stock.inventory.view", "Visualizar Inventarios", "Consultar historico e contagens de inventario", "Stock", "Count", "View", "LOW", true, false, null, "stock.view", 606),
        ("stock.inventory.start", "Iniciar Inventario", "Congelar saldos e abrir sessao de contagem", "Stock", "Count", "Start", "HIGH", true, false, null, "stock.inventory.view", 607),
        ("stock.inventory.count", "Registrar Contagem", "Bipar ou digitar quantidades fisicas apuradas", "Stock", "Count", "Count", "LOW", true, false, null, "stock.inventory.start", 608),
        ("stock.inventory.submit", "Submeter Contagem", "Encerrar contagem e gerar relatorio divergencia", "Stock", "Count", "Submit", "MEDIUM", true, false, null, "stock.inventory.count", 609),
        ("stock.inventory.approve", "Aprovar Inventario", "Homologar divergencias e autorizar acerto", "Stock", "Count", "Approve", "CRITICAL", true, false, null, "stock.inventory.submit", 610),
        ("stock.inventory.post", "Postar / Ajustar Saldos", "Gravar novos saldos oficiais no estoque", "Stock", "Count", "Post", "CRITICAL", true, false, null, "stock.inventory.approve", 611),
        ("stock.inventory.cancel", "Cancelar Inventario", "Abortar inventario sem alterar estoque", "Stock", "Count", "Cancel", "HIGH", true, false, null, "stock.inventory.start", 612),
        ("stock.alerts.view", "Consultar Alertas de Estoque", "Visualizar rupturas e reposicao necessaria", "Stock", "Alerts", "View", "LOW", true, false, null, "stock.view", 613),

        // 8. Purchases & Suppliers
        ("purchases.view", "Visualizar Compras", "Consultar pedidos de reposicao e compras", "Purchases", "Order", "View", "LOW", true, false, null, null, 700),
        ("purchases.create", "Criar Pedido de Compra", "Montar pedido para fornecedores/laboratorios", "Purchases", "Order", "Create", "MEDIUM", true, false, null, "purchases.view", 701),
        ("purchases.approve", "Aprovar Pedido de Compra", "Liberar pedido de compras para faturamento", "Purchases", "Order", "Approve", "HIGH", true, true, "purchases.approval.max_amount", "purchases.create", 702),
        ("purchases.cancel", "Cancelar Pedido de Compra", "Cancelar pedido nao atendido", "Purchases", "Order", "Cancel", "HIGH", true, false, null, "purchases.view", 703),
        ("purchases.nfe.import", "Importar XML / Mapear NFe", "Dar entrada via arquivo XML da nota fiscal", "Purchases", "Invoice", "Import", "HIGH", true, false, null, "purchases.view", 704),
        ("purchases.reconciliation.manage", "Conciliar Faturas de Compras", "Validar divergences de preco e quantidade", "Purchases", "Reconciliation", "Manage", "HIGH", true, false, null, "purchases.nfe.import", 705),
        ("suppliers.view", "Visualizar Fornecedores", "Listar empresas fornecedoras e contatos", "Suppliers", "Registry", "View", "LOW", true, false, null, null, 710),
        ("suppliers.manage", "Cadastrar/Editar Fornecedor", "Incluir e alterar dados de fornecedores", "Suppliers", "Registry", "Manage", "MEDIUM", true, false, null, "suppliers.view", 711),

        // 9. Finance
        ("finance.dashboard.view", "Acessar Modulo Financeiro", "Ver tela inicial do financeiro", "Finance", "Dashboard", "View", "LOW", true, false, null, null, 800),
        ("finance.receivables.view", "Ver Contas a Receber", "Listar titulos e carnes de clientes", "Finance", "Receivables", "View", "MEDIUM", true, false, null, "finance.dashboard.view", 801),
        ("finance.receivables.settle", "Baixar Titulo a Receber", "Receber parcela (dinheiro, pix, cartao)", "Finance", "Receivables", "Settle", "MEDIUM", true, true, "finance.discount.max_percent", "finance.receivables.view", 802),
        ("finance.receivables.reverse", "Estornar Recebimento", "Cancelar baixa financeira de cliente", "Finance", "Receivables", "Reverse", "HIGH", true, false, null, "finance.receivables.settle", 803),
        ("finance.receivables.renegotiate", "Renegociar Divida / Parcelamento", "Agrupar e renegociar parcelas em atraso", "Finance", "Receivables", "Renegotiate", "HIGH", true, false, null, "finance.receivables.view", 804),
        ("finance.payables.view", "Ver Contas a Pagar", "Consultar duplicatas e despesas operacionais", "Finance", "Payables", "View", "HIGH", true, false, null, "finance.dashboard.view", 805),
        ("finance.payables.create", "Lancar Conta a Pagar", "Inserir despesa, boleto ou compromisso", "Finance", "Payables", "Create", "HIGH", true, false, null, "finance.payables.view", 806),
        ("finance.payables.settle", "Baixar Conta a Pagar", "Registrar pagamento de despesa/fornecedor", "Finance", "Payables", "Settle", "HIGH", true, false, null, "finance.payables.view", 807),
        ("finance.payables.reverse", "Estornar Pagamento", "Cancelar baixa de conta paga", "Finance", "Payables", "Reverse", "HIGH", true, false, null, "finance.payables.settle", 808),
        ("finance.dre.view", "Visualizar DRE Gerencial", "Consultar receitas, custos, margens e lucro liquido", "Finance", "DRE", "View", "CRITICAL", true, false, null, "finance.dashboard.view", 809),
        ("finance.dre.view_all_branches", "Consolidar DRE Multi-Filial", "Consultar DRE consolidado de todas as filiais autorizadas", "Finance", "DRE", "View", "CRITICAL", true, false, null, "finance.dre.view", 8091),
        ("finance.cashflow.view", "Visualizar Fluxo de Caixa Global", "Consultar tesouraria e projecao consolidada", "Finance", "CashFlow", "View", "CRITICAL", true, false, null, "finance.dashboard.view", 810),
        ("finance.reconciliation.manage", "Conciliacao Bancaria/Cartoes", "Importar OFX e conciliar extratos de adquirentes", "Finance", "Reconciliation", "Manage", "HIGH", true, false, null, "finance.dashboard.view", 811),
        ("finance.period_close.manage", "Fechamento Contabil de Mes", "Trancar competencia contabil de movimentacoes", "Finance", "PeriodClose", "Manage", "CRITICAL", true, false, null, "finance.dashboard.view", 812),

        // 10. Fiscal
        ("fiscal.documents.view", "Consultar Documentos Fiscais", "Ver notas fiscais emitidas (NFe, NFCe)", "Fiscal", "Documents", "View", "LOW", true, false, null, null, 900),
        ("fiscal.document.issue", "Emitir Documento Fiscal", "Transmitir NFCe / NFe para a SEFAZ", "Fiscal", "Documents", "Issue", "MEDIUM", true, false, null, "fiscal.documents.view", 901),
        ("fiscal.document.cancel", "Cancelar Documento Fiscal", "Enviar evento de cancelamento na SEFAZ", "Fiscal", "Documents", "Cancel", "CRITICAL", true, false, null, "fiscal.documents.view", 902),
        ("fiscal.document.cce", "Emitir Carta de Correcao (CC-e)", "Corrigir dados permitidos na nota fiscal", "Fiscal", "Documents", "CCE", "HIGH", true, false, null, "fiscal.documents.view", 903),
        ("fiscal.xml.download", "Download de XML / DANFE", "Baixar arquivo assinado e PDF do DANFE", "Fiscal", "Documents", "Download", "HIGH", true, false, null, "fiscal.documents.view", 904),
        ("fiscal.inutilization.manage", "Inutilizar Numeracao", "Comunicar quebra de sequencia fiscal", "Fiscal", "Documents", "Inutilize", "HIGH", true, false, null, "fiscal.documents.view", 905),
        ("fiscal.settings.manage", "Configuracoes Fiscais", "Cadastrar Certificado Digital A1, CSC e series", "Fiscal", "Settings", "Manage", "CRITICAL", true, false, null, null, 906),

        // 11. Reports
        ("reports.sales.view", "Relatorio de Vendas", "Consultar faturamento por periodo/vendedor", "Reports", "Sales", "View", "LOW", true, false, null, null, 1000),
        ("reports.sales.export", "Exportar Relatorio de Vendas", "Download de vendas para planilha Excel/CSV", "Reports", "Sales", "Export", "MEDIUM", true, false, null, "reports.sales.view", 1001),
        ("reports.financial.view", "Relatorio Financeiro", "Consultar entradas, saidas e inadimplencia", "Reports", "Financial", "View", "HIGH", true, false, null, null, 1002),
        ("reports.financial.export", "Exportar Relatorio Financeiro", "Download de dados financeiros em planilha", "Reports", "Financial", "Export", "HIGH", true, false, null, "reports.financial.view", 1003),
        ("reports.profit.view", "Relatorio de Lucratividade", "Consultar margem de contribuicao por produto/loja", "Reports", "Profit", "View", "CRITICAL", true, false, null, null, 1004),
        ("reports.stock.view", "Relatorio de Estoque", "Posicao valorizada de estoque e giro", "Reports", "Stock", "View", "MEDIUM", true, false, null, null, 1005),
        ("reports.os.view", "Relatorio de Ordens de Servico", "Prazos medios e volume por laboratorio", "Reports", "OS", "View", "LOW", true, false, null, null, 1006),
        ("reports.commissions.view", "Relatorio de Comissoes", "Posicao de comissao a pagar para vendedores", "Reports", "Commissions", "View", "HIGH", true, false, null, null, 1007),

        // 12. Products & Pricing
        ("products.view", "Visualizar Produtos", "Consultar catalogo de armacoes, lentes e servicos", "Products", "Catalog", "View", "LOW", true, false, null, null, 1100),
        ("products.create", "Cadastrar Produto", "Incluir produto no catalogo geral", "Products", "Catalog", "Create", "MEDIUM", true, false, null, "products.view", 1101),
        ("products.edit", "Editar Produto", "Alterar especificacoes tecnicas e referencias", "Products", "Catalog", "Edit", "MEDIUM", true, false, null, "products.view", 1102),
        ("products.delete", "Inativar Produto", "Inativar item do catalogo de vendas", "Products", "Catalog", "Delete", "HIGH", true, false, null, "products.view", 1103),
        ("products.categories.manage", "Gerenciar Categorias e Marcas", "Organizar taxonomia do catalogo", "Products", "Categories", "Manage", "LOW", true, false, null, "products.view", 1104),
        ("products.frames.view", "Visualizar Armacoes", "Consultar especificacoes de aro, ponte e haste", "Products", "Frames", "View", "LOW", true, false, null, "products.view", 1105),
        ("products.lenses.view", "Visualizar Lentes", "Consultar tabelas de indices e tratamentos", "Products", "Lenses", "View", "LOW", true, false, null, "products.view", 1106),
        ("pricing.tables.view", "Consultar Tabelas de Preco", "Visualizar precos de venda e tabelas ativas", "Pricing", "Tables", "View", "LOW", true, false, null, null, 1110),
        ("pricing.tables.manage", "Gerenciar Tabelas de Preco", "Alterar margens, markup e precos de venda", "Pricing", "Tables", "Manage", "HIGH", true, false, null, "pricing.tables.view", 1111),
        ("pricing.manage", "Pricing & Margem Competitiva", "Analise de precificacao dinamica", "Pricing", "Dynamic", "Manage", "HIGH", true, false, null, "pricing.tables.view", 1112),

        // 13. Admin
        ("admin.access", "Acessar Modulo Administracao", "Acessar painel administrativo do tenant", "Admin", "Panel", "Access", "HIGH", true, false, null, null, 1200),
        ("admin.users.view", "Listar Usuarios", "Visualizar usuarios da empresa e filiais", "Admin", "Users", "View", "MEDIUM", true, false, null, "admin.access", 1201),
        ("admin.users.manage", "Criar e Editar Usuarios", "Criar logins, alterar dados e resetar senhas", "Admin", "Users", "Manage", "HIGH", true, false, null, "admin.users.view", 1202),
        ("admin.users.disable", "Inativar / Bloquear Usuario", "Desativar acesso do colaborador ao ERP", "Admin", "Users", "Disable", "HIGH", true, false, null, "admin.users.view", 1203),
        ("admin.groups.view", "Visualizar Grupos de Acesso", "Consultar perfis e matrizes de permissoes", "Admin", "Groups", "View", "MEDIUM", true, false, null, "admin.access", 1204),
        ("admin.groups.manage", "Criar e Configurar Grupos", "Salvar, duplicar e ajustar permissoes de grupos", "Admin", "Groups", "Manage", "CRITICAL", true, false, null, "admin.groups.view", 1205),
        ("admin.permissions.view", "Visualizar Permissoes Efetivas", "Consultar historico e simulador de acessos", "Admin", "Permissions", "View", "MEDIUM", true, false, null, "admin.access", 1206),
        ("admin.permissions.manage", "Atribuir Permissoes e Overrides", "Conceder excecoes individuais e alterar limites", "Admin", "Permissions", "Manage", "CRITICAL", true, false, null, "admin.permissions.view", 1207),
        ("admin.audit.view", "Consultar Trilha de Auditoria", "Acessar logs de alteracoes de seguranca e acesso", "Admin", "Audit", "View", "HIGH", true, false, null, "admin.access", 1208),
        ("admin.company.manage", "Configurar Dados da Empresa", "Alterar razao social, regime tributario e logo", "Admin", "Company", "Manage", "CRITICAL", true, false, null, "admin.access", 1209),
        ("admin.branches.manage", "Gerenciar Filiais", "Criar, configurar e inativar filiais da rede", "Admin", "Branches", "Manage", "CRITICAL", true, false, null, "admin.access", 1210),
        ("admin.integrations.manage", "Gerenciar Integracoes e API Keys", "Configurar webhooks, WhatsApp e meios de pgto", "Admin", "Integrations", "Manage", "CRITICAL", true, false, null, "admin.access", 1211),
        ("admin.backup.manage", "Gerenciar Backups e Exportacoes", "Exportar dump de dados da empresa", "Admin", "Backup", "Manage", "CRITICAL", true, false, null, "admin.access", 1212),

        // 14. Medical & Network
        ("doctors.view", "Visualizar Oftalmologistas/Optom", "Consultar lista de prescritores e CRM", "MedicalNetwork", "Doctors", "View", "LOW", true, false, null, null, 1300),
        ("doctors.manage", "Cadastrar/Editar Medicos", "Cadastrar novos especialistas", "MedicalNetwork", "Doctors", "Manage", "MEDIUM", true, false, null, "doctors.view", 1301),
        ("laboratories.view", "Visualizar Laboratorios", "Consultar rede conveniada de montagem", "MedicalNetwork", "Laboratories", "View", "LOW", true, false, null, null, 1302),
        ("laboratories.manage", "Cadastrar/Editar Laboratorios", "Configurar prazos e contatos de laboratorios", "MedicalNetwork", "Laboratories", "Manage", "MEDIUM", true, false, null, "laboratories.view", 1303),
        ("commissions.view", "Consultar Comissoes de Venda", "Visualizar comissoes acumuladas", "MedicalNetwork", "Commissions", "View", "HIGH", true, false, null, null, 1304),
        ("commissions.settle", "Liberar / Pagar Comissões", "Autorizar quitacao financeira de comissoes", "MedicalNetwork", "Commissions", "Settle", "CRITICAL", true, false, null, "commissions.view", 1305)
    ];

    public static async Task SeedPermissionsAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[PermissionCatalogSeed] Starting canonical seed with {Count} permissions", AllPermissions.Length);

        var existingPermissions = await db.Permissions.ToListAsync(cancellationToken);
        var existingDict = existingPermissions.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

        var addedCount = 0;
        var updatedCount = 0;

        foreach (var p in AllPermissions)
        {
            if (existingDict.TryGetValue(p.Code, out var existing))
            {
                existing.DisplayName = p.DisplayName;
                existing.Description = p.Description;
                existing.Module = p.Module;
                existing.Resource = p.Resource;
                existing.Action = p.Action;
                existing.RiskLevel = p.RiskLevel;
                existing.SupportsScope = p.SupportsScope;
                existing.SupportsPolicy = p.SupportsPolicy;
                existing.PolicyKey = p.PolicyKey;
                existing.Dependencies = p.Dependencies;
                existing.SortOrder = p.SortOrder;
                existing.IsActive = true;
                updatedCount++;
            }
            else
            {
                var newEntity = new Permission
                {
                    Id = Guid.NewGuid(),
                    Code = p.Code,
                    DisplayName = p.DisplayName,
                    Description = p.Description,
                    Module = p.Module,
                    Resource = p.Resource,
                    Action = p.Action,
                    RiskLevel = p.RiskLevel,
                    SupportsScope = p.SupportsScope,
                    SupportsPolicy = p.SupportsPolicy,
                    PolicyKey = p.PolicyKey,
                    Dependencies = p.Dependencies,
                    SortOrder = p.SortOrder,
                    IsActive = true
                };
                db.Permissions.Add(newEntity);
                addedCount++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("[PermissionCatalogSeed] Completed: {Added} added, {Updated} updated, total {Total}", addedCount, updatedCount, AllPermissions.Length);
    }
}
