# Catálogo Canônico de Permissões (ERP Ótica SaaS)

Este documento registra formalmente as **153 PermissionKeys Canônicas** homologadas no ERP Ótica SaaS (expandidas a partir da baseline histórica inicial de 142 chaves), com seus módulos, recursos, ações, níveis de risco, requisitos de escopo, dependências explícitas e status no ecossistema.

---

## Estrutura de Classificação de Risco

* **LOW**: Ação operacional rotineira (ex: consulta simples, emissão de venda padrão).
* **MEDIUM**: Ação com impacto operacional moderado e reversível (ex: edição de dados gerais, envio de OS ao laboratório).
* **HIGH**: Ação envolvendo dados sensíveis, estoque físico ou impacto financeiro direto (ex: desconto manual, alteração de limite de crédito, sangria de caixa).
* **CRITICAL**: Operação com impacto irreversível, fiscal, contábil, segurança ou administração de acessos (ex: cancelamento de venda, DRE/lucro global, emissão/cancelamento fiscal, administração de permissões).

---

## 1. Dashboard & Indicadores Executivos (`dashboard`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `dashboard.view` | Acessar Dashboard | Permite acesso à visão geral do dashboard | `LOW` | Sim (BRANCH) | - | - | EXISTING |
| `dashboard.kpi.sales_count.view` | Ver Qtd de Vendas Hoje | Exibe card de volume de vendas | `LOW` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.revenue.view` | Ver Faturamento Hoje | Exibe card com valor em R$ faturado no dia | `MEDIUM` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.average_ticket.view` | Ver Ticket Médio | Exibe card com ticket médio do dia | `MEDIUM` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.canceled_count.view` | Ver Qtd Cancelamentos | Exibe volume de vendas canceladas | `HIGH` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.canceled_amount.view`| Ver Valor Cancelado | Exibe valor total cancelado | `HIGH` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.received_today.view` | Ver Recebimentos Hoje | Exibe total recebido em caixa e banco | `MEDIUM` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.cash_balance.view` | Ver Saldo Atual de Caixa | Exibe saldo disponível nas sessões de caixa | `HIGH` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.expected_balance.view`| Ver Saldo Previsto | Exibe projeção financeira futura | `HIGH` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.delinquency_amount.view`| Ver Total Inadimplência | Exibe valor total em atraso de clientes | `HIGH` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.delinquent_count.view`| Ver Qtd Inadimplentes | Exibe contagem de clientes inadimplentes | `HIGH` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.low_stock.view` | Ver Alerta Baixo Estoque | Exibe contagem de itens em estoque baixo | `LOW` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.critical_stock.view`| Ver Estoque Crítico | Exibe contagem de itens com estoque zerado | `LOW` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.no_turnover.view` | Ver Produtos Sem Giro | Exibe contagem de itens parados > 30 dias | `LOW` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.stock_value.view` | Ver Valor Total do Estoque | Exibe valor em R$ do estoque a preço de custo | `CRITICAL` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.active_customers.view`| Ver Clientes Ativos | Exibe total de clientes ativos na base | `LOW` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.kpi.vip_customers.view` | Ver Clientes VIP | Exibe contagem de clientes VIPs/alta renda | `LOW` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.chart.sales_trend.view` | Ver Gráfico Tendência Vendas| Exibe evolução de vendas dos últimos 7 dias | `MEDIUM` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.chart.cash_flow.view` | Ver Gráfico Fluxo Entradas/Saídas | Exibe comparativo de entradas vs saídas | `HIGH` | Sim (TENANT) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.widget.birthdays.view`| Ver Aniversariantes | Exibe widget e contatos de aniversariantes | `LOW` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |
| `dashboard.export` | Exportar Dashboard | Permite download do consolidado em CSV/Excel | `MEDIUM` | Sim (BRANCH) | - | `dashboard.view` | NEW_REQUIRED |

---

## 2. Clientes & CRM (`customers`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `customers.view` | Visualizar Clientes | Listar e consultar ficha de clientes | `LOW` | Sim (TENANT) | - | - | MIGRATED |
| `customers.create` | Cadastrar Clientes | Incluir novos clientes no sistema | `LOW` | Sim (BRANCH) | - | `customers.view` | MIGRATED |
| `customers.edit` | Editar Clientes | Alterar dados cadastrais, contato e endereço | `MEDIUM` | Sim (TENANT) | - | `customers.view` | MIGRATED |
| `customers.delete` | Excluir/Inativar Clientes | Inativar ou remover cadastro de cliente | `HIGH` | Sim (TENANT) | - | `customers.view` | MIGRATED |
| `customers.financial.view` | Ver Dados Financeiros | Consultar histórico financeiro e parcelas | `MEDIUM` | Sim (TENANT) | - | `customers.view` | MIGRATED |
| `customers.credit_limit.edit` | Alterar Limite de Crédito | Definir ou alterar limite de crédito próprio | `HIGH` | Sim (TENANT) | `customers.credit_limit.max_grant` | `customers.view` | MIGRATED |
| `customers.block` | Bloquear/Desbloquear Cliente | Impedir ou autorizar vendas a prazo/crediário | `HIGH` | Sim (TENANT) | - | `customers.view` | MIGRATED |
| `customers.export` | Exportar Base de Clientes | Download da base de clientes para CSV/Excel | `HIGH` | Sim (TENANT) | - | `customers.view` | MIGRATED |
| `customers.sensitive_data.view`| Ver Dados Sensíveis (LGPD) | Visualizar CPF, documentos e observações sigilosas | `HIGH` | Sim (TENANT) | - | `customers.view` | NEW_REQUIRED |
| `customers.tags.manage` | Gerenciar Tags de Clientes | Criar, editar e vincular etiquetas de segmentação | `LOW` | Sim (TENANT) | - | `customers.view` | EXISTING |
| `customers.agreements.view` | Consultar Convênios | Visualizar parcerias e convênios vinculados | `LOW` | Sim (TENANT) | - | `customers.view` | NEW_REQUIRED |
| `customers.groups.view` | Consultar Grupos de Clientes | Visualizar grupos de afinidade e categorias | `LOW` | Sim (TENANT) | - | `customers.view` | NEW_REQUIRED |
| `customers.appointments.view` | Consultar Agenda de Atendimentos | Ver agenda de consultas e retornos | `LOW` | Sim (BRANCH) | - | `customers.view` | NEW_REQUIRED |

---

## 3. Vendas & PDV (`sales`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `sales.view` | Visualizar Vendas | Consultar histórico de vendas | `LOW` | Sim (OWN/BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `sales.create` | Criar Venda / Balcão | Iniciar pedido ou atendimento no PDV | `LOW` | Sim (BRANCH) | - | `sales.view` | NEW_REQUIRED |
| `sales.complete` | Finalizar Venda | Concluir venda, gravar pagamentos e baixar estoque | `MEDIUM` | Sim (BRANCH) | - | `sales.create` | NEW_REQUIRED |
| `sales.discount.apply` | Aplicar Desconto | Conceder desconto manual em itens ou total | `MEDIUM` | Sim (BRANCH) | `sales.discount.max_percent` | `sales.create` | NEW_REQUIRED |
| `sales.discount.override` | Autorizar Desconto Superior | Liberar desconto acima da policy do vendedor | `HIGH` | Sim (BRANCH) | - | `sales.discount.apply` | NEW_REQUIRED |
| `sales.cost.view` | Visualizar Custo e Margem | Ver custo de aquisição e margem do item no PDV | `HIGH` | Sim (TENANT) | - | `sales.view` | NEW_REQUIRED |
| `sales.cancel` | Cancelar Venda Concluída | Cancelar venda finalizada e estornar movimentações | `CRITICAL` | Sim (BRANCH) | - | `sales.view` | NEW_REQUIRED |
| `sales.reopen` | Reabrir Venda | Reabrir venda em aberto ou em manutenção | `HIGH` | Sim (BRANCH) | - | `sales.view` | NEW_REQUIRED |
| `sales.seller.change` | Alterar Vendedor da Venda | Alterar vendedor comissionado no pedido | `MEDIUM` | Sim (BRANCH) | - | `sales.create` | NEW_REQUIRED |
| `sales.price.override` | Alterar Preço Unitário | Alterar tabela de preço base do produto | `HIGH` | Sim (BRANCH) | - | `sales.create` | NEW_REQUIRED |
| `sales.print` | Imprimir Comprovante / Pedido | Imprimir via do cliente ou ordem de separação | `LOW` | Sim (BRANCH) | - | `sales.view` | NEW_REQUIRED |
| `sales.goals.view` | Consultar Metas Comerciais | Visualizar metas da equipe e vendedores | `LOW` | Sim (BRANCH/TENANT) | - | - | MIGRATED |
| `sales.goals.manage` | Gerenciar Metas Comerciais | Criar e ajustar metas de faturamento e cotas | `HIGH` | Sim (TENANT) | - | `sales.goals.view` | MIGRATED |

---

## 4. Gestão de Caixa (`cash`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `cash.access` | Acessar Frente de Caixa | Abrir módulo de gestão de caixa | `LOW` | Sim (BRANCH) | - | - | MIGRATED |
| `cash.session.view` | Visualizar Sessão de Caixa | Consultar dados da sessão em andamento | `LOW` | Sim (BRANCH) | - | `cash.access` | NEW_REQUIRED |
| `cash.session.open` | Abrir Sessão de Caixa | Iniciar abertura de caixa com saldo inicial | `MEDIUM` | Sim (BRANCH) | - | `cash.access` | MIGRATED |
| `cash.session.close` | Fechar Próprio Caixa | Realizar fechamento cego ou conferência de caixa | `MEDIUM` | Sim (BRANCH) | - | `cash.session.open` | MIGRATED |
| `cash.session.close_others` | Fechar Caixa de Terceiros | Forçar fechamento de sessão de outro operador | `HIGH` | Sim (BRANCH) | - | `cash.session.close` | NEW_REQUIRED |
| `cash.balance.view` | Ver Saldo Esperado e Divergência| Ver valor apurado pelo sistema vs informado | `HIGH` | Sim (BRANCH) | - | `cash.session.view` | MIGRATED |
| `cash.withdraw.create` | Realizar Sangria | Retirada de valores do caixa para cofre/depósito | `HIGH` | Sim (BRANCH) | `cash.withdraw.max_amount` | `cash.session.view` | NEW_REQUIRED |
| `cash.supply.create` | Realizar Suprimento | Aporte de troco/valores no caixa | `MEDIUM` | Sim (BRANCH) | - | `cash.session.view` | NEW_REQUIRED |
| `cash.movement.cancel` | Cancelar Movimentação | Estornar sangria ou suprimento lançado | `HIGH` | Sim (BRANCH) | - | `cash.session.view` | NEW_REQUIRED |
| `cash.reports.view` | Relatório de Fechamento | Visualizar relatório consolidado de caixa | `MEDIUM` | Sim (BRANCH) | - | `cash.access` | NEW_REQUIRED |

---

## 5. Ordem de Serviço Óptica & Laboratório (`os`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `os.view` | Visualizar Ordens de Serviço | Listar e consultar OSs ópticas | `LOW` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `os.create` | Criar Ordem de Serviço | Lançar prescrição, armação e lentes | `LOW` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.edit` | Editar OS Aberta | Alterar medidas (DNP, altura, dioptria) | `MEDIUM` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.lab.manage` | Gerenciar Pedido de Laboratório | Enviar para surfaçagem/montagem ou trocar lab | `MEDIUM` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.inspection.execute` | Realizar Quality Check | Conferir medidas e aprovar no lensômetro | `LOW` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.deliver` | Entregar OS ao Cliente | Finalizar OS com termo de entrega | `LOW` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.cancel` | Cancelar Ordem de Serviço | Cancelar OS e estornar insumos alocados | `HIGH` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |
| `os.cost.view` | Ver Custos de Laboratório e Lentes| Consultar tabela de custo técnico do trabalho | `HIGH` | Sim (TENANT) | - | `os.view` | NEW_REQUIRED |
| `os.print` | Imprimir OS / Ordem de Serviço | Imprimir envelope de laboratório | `LOW` | Sim (BRANCH) | - | `os.view` | NEW_REQUIRED |

---

## 6. Orçamentos & Devoluções (`quotes` / `returns`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `quotes.view` | Visualizar Orçamentos | Consultar propostas e orçamentos emitidos | `LOW` | Sim (BRANCH) | - | - | MIGRATED |
| `quotes.create` | Criar Orçamento | Lançar simulação de preço e armação | `LOW` | Sim (BRANCH) | - | `quotes.view` | MIGRATED |
| `quotes.edit` | Editar Orçamento | Alterar condições comerciais do orçamento | `LOW` | Sim (BRANCH) | - | `quotes.view` | MIGRATED |
| `quotes.delete` | Excluir Orçamento | Remover orçamento expirado ou descartado | `MEDIUM` | Sim (BRANCH) | - | `quotes.view` | MIGRATED |
| `returns.view` | Visualizar Devoluções/Trocas | Consultar solicitações de troca e garantia | `LOW` | Sim (BRANCH) | - | - | MIGRATED |
| `returns.create` | Iniciar Troca / Devolução | Lançar solicitação de devolução de mercadoria | `MEDIUM` | Sim (BRANCH) | - | `returns.view` | MIGRATED |
| `returns.process` | Processar Troca / Gerar Crédito | Aprovar troca, receber produto e gerar vale | `HIGH` | Sim (BRANCH) | - | `returns.create` | MIGRATED |
| `returns.cancel` | Cancelar Solicitação de Devolução| Recusar ou cancelar processo de troca | `HIGH` | Sim (BRANCH) | - | `returns.view` | MIGRATED |

---

## 7. Estoque & Inventário (`stock`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `stock.view` | Visualizar Estoque | Consultar saldo físico e localização | `LOW` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `stock.cost.view` | Visualizar Custo de Estoque | Ver custo médio e valor contábil | `HIGH` | Sim (TENANT) | - | `stock.view` | NEW_REQUIRED |
| `stock.adjustment.create` | Criar Ajuste Manual | Lançar perdas, quebras ou correções de saldo | `HIGH` | Sim (BRANCH) | - | `stock.view` | MIGRATED |
| `stock.adjustment.approve` | Aprovar Ajuste de Estoque | Homologar ajuste de valor expressivo | `HIGH` | Sim (TENANT) | - | `stock.adjustment.create` | MIGRATED |
| `stock.transfer.create` | Criar Transferência entre Lojas | Enviar remessa de produtos para outra filial | `MEDIUM` | Sim (MULTI_BRANCH) | - | `stock.view` | NEW_REQUIRED |
| `stock.transfer.receive` | Receber Transferência | Conferir e dar entrada de remessa recebida | `MEDIUM` | Sim (BRANCH) | - | `stock.transfer.create` | NEW_REQUIRED |
| `stock.inventory.view` | Visualizar Inventários | Consultar histórico e contagens de inventário | `LOW` | Sim (BRANCH) | - | `stock.view` | NEW_REQUIRED |
| `stock.inventory.start` | Iniciar Inventário | Congelar saldos e abrir sessão de contagem | `HIGH` | Sim (BRANCH) | - | `stock.inventory.view` | NEW_REQUIRED |
| `stock.inventory.count` | Registrar Contagem | Bipar ou digitar quantidades físicas apuradas | `LOW` | Sim (BRANCH) | - | `stock.inventory.start` | NEW_REQUIRED |
| `stock.inventory.submit` | Submeter Contagem | Encerrar contagem e gerar relatório divergência | `MEDIUM` | Sim (BRANCH) | - | `stock.inventory.count` | NEW_REQUIRED |
| `stock.inventory.approve` | Aprovar Inventário | Homologar divergências e autorizar acerto | `CRITICAL` | Sim (TENANT) | - | `stock.inventory.submit` | NEW_REQUIRED |
| `stock.inventory.post` | Postar / Ajustar Saldos | Gravar novos saldos oficiais no estoque | `CRITICAL` | Sim (TENANT) | - | `stock.inventory.approve` | NEW_REQUIRED |
| `stock.inventory.cancel` | Cancelar Inventário | Abortar inventário sem alterar estoque | `HIGH` | Sim (BRANCH) | - | `stock.inventory.start` | NEW_REQUIRED |
| `stock.alerts.view` | Consultar Alertas de Estoque | Visualizar rupturas e reposição necessária | `LOW` | Sim (BRANCH) | - | `stock.view` | NEW_REQUIRED |

---

## 8. Compras & Fornecedores (`purchases` / `suppliers`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `purchases.view` | Visualizar Compras | Consultar pedidos de reposição e compras | `LOW` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `purchases.create` | Criar Pedido de Compra | Montar pedido para fornecedores/laboratórios | `MEDIUM` | Sim (BRANCH) | - | `purchases.view` | NEW_REQUIRED |
| `purchases.approve` | Aprovar Pedido de Compra | Liberar pedido de compras para faturamento | `HIGH` | Sim (TENANT) | `purchases.approval.max_amount` | `purchases.create` | NEW_REQUIRED |
| `purchases.cancel` | Cancelar Pedido de Compra | Cancelar pedido não atendido | `HIGH` | Sim (BRANCH) | - | `purchases.view` | NEW_REQUIRED |
| `purchases.nfe.import` | Importar XML / Mapear NFe | Dar entrada via arquivo XML da nota fiscal | `HIGH` | Sim (BRANCH) | - | `purchases.view` | NEW_REQUIRED |
| `purchases.reconciliation.manage` | Conciliar Faturas de Compras| Validar divergences de preço e quantidade | `HIGH` | Sim (TENANT) | - | `purchases.nfe.import` | NEW_REQUIRED |
| `suppliers.view` | Visualizar Fornecedores | Listar empresas fornecedoras e contatos | `LOW` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `suppliers.manage` | Cadastrar/Editar Fornecedor | Incluir e alterar dados de fornecedores | `MEDIUM` | Sim (TENANT) | - | `suppliers.view` | NEW_REQUIRED |

---

## 9. Financeiro & Tesouraria (`finance`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `finance.dashboard.view` | Acessar Módulo Financeiro | Ver tela inicial do financeiro | `LOW` | Sim (TENANT) | - | - | MIGRATED |
| `finance.receivables.view` | Ver Contas a Receber | Listar títulos e carnês de clientes | `MEDIUM` | Sim (BRANCH/TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |
| `finance.receivables.settle` | Baixar Título a Receber | Receber parcela (dinheiro, pix, cartão) | `MEDIUM` | Sim (BRANCH) | `finance.discount.max_percent` | `finance.receivables.view` | NEW_REQUIRED |
| `finance.receivables.reverse` | Estornar Recebimento | Cancelar baixa financeira de cliente | `HIGH` | Sim (BRANCH) | - | `finance.receivables.settle` | NEW_REQUIRED |
| `finance.receivables.renegotiate`| Renegociar Dívida / Parcelamento| Agrupar e renegociar parcelas em atraso | `HIGH` | Sim (TENANT) | - | `finance.receivables.view` | NEW_REQUIRED |
| `finance.payables.view` | Ver Contas a Pagar | Consultar duplicatas e despesas operacionais | `HIGH` | Sim (TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |
| `finance.payables.create` | Lançar Conta a Pagar | Inserir despesa, boleto ou compromisso | `HIGH` | Sim (TENANT) | - | `finance.payables.view` | NEW_REQUIRED |
| `finance.payables.settle` | Baixar Conta a Pagar | Registrar pagamento de despesa/fornecedor | `HIGH` | Sim (TENANT) | - | `finance.payables.view` | NEW_REQUIRED |
| `finance.payables.reverse` | Estornar Pagamento | Cancelar baixa de conta paga | `HIGH` | Sim (TENANT) | - | `finance.payables.settle` | NEW_REQUIRED |
| `finance.dre.view` | Visualizar DRE Gerencial | Consultar receitas, custos, margens e lucro líquido | `CRITICAL` | Sim (TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |
| `finance.cashflow.view` | Visualizar Fluxo de Caixa Global| Consultar tesouraria e projeção consolidada | `CRITICAL` | Sim (TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |
| `finance.reconciliation.manage`| Conciliação Bancária/Cartões | Importar OFX e conciliar extratos de adquirentes | `HIGH` | Sim (TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |
| `finance.period_close.manage` | Fechamento Contábil de Mês | Trancar competência contábil de movimentações | `CRITICAL` | Sim (TENANT) | - | `finance.dashboard.view` | NEW_REQUIRED |

---

## 10. Fiscal (`fiscal`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `fiscal.documents.view` | Consultar Documentos Fiscais | Ver notas fiscais emitidas (NFe, NFCe) | `LOW` | Sim (BRANCH) | - | - | NEW_REQUIRED |
| `fiscal.document.issue` | Emitir Documento Fiscal | Transmitir NFCe / NFe para a SEFAZ | `MEDIUM` | Sim (BRANCH) | - | `fiscal.documents.view` | NEW_REQUIRED |
| `fiscal.document.cancel` | Cancelar Documento Fiscal | Enviar evento de cancelamento na SEFAZ | `CRITICAL` | Sim (BRANCH) | - | `fiscal.documents.view` | NEW_REQUIRED |
| `fiscal.document.cce` | Emitir Carta de Correção (CC-e)| Corrigir dados permitidos na nota fiscal | `HIGH` | Sim (BRANCH) | - | `fiscal.documents.view` | NEW_REQUIRED |
| `fiscal.xml.download` | Download de XML / DANFE | Baixar arquivo assinado e PDF do DANFE | `HIGH` | Sim (BRANCH) | - | `fiscal.documents.view` | NEW_REQUIRED |
| `fiscal.inutilization.manage` | Inutilizar Numeração | Comunicar quebra de sequência fiscal | `HIGH` | Sim (BRANCH) | - | `fiscal.documents.view` | NEW_REQUIRED |
| `fiscal.settings.manage` | Configurações Fiscais | Cadastrar Certificado Digital A1, CSC e séries | `CRITICAL` | Sim (TENANT) | - | - | NEW_REQUIRED |

---

## 11. Relatórios (`reports`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `reports.sales.view` | Relatório de Vendas | Consultar faturamento por período/vendedor | `LOW` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `reports.sales.export` | Exportar Relatório de Vendas | Download de vendas para planilha Excel/CSV | `MEDIUM` | Sim (BRANCH/TENANT) | - | `reports.sales.view` | NEW_REQUIRED |
| `reports.financial.view` | Relatório Financeiro | Consultar entradas, saídas e inadimplência | `HIGH` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `reports.financial.export` | Exportar Relatório Financeiro | Download de dados financeiros em planilha | `HIGH` | Sim (TENANT) | - | `reports.financial.view` | NEW_REQUIRED |
| `reports.profit.view` | Relatório de Lucratividade | Consultar margem de contribuição por produto/loja | `CRITICAL` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `reports.stock.view` | Relatório de Estoque | Posição valorizada de estoque e giro | `MEDIUM` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `reports.os.view` | Relatório de Ordens de Serviço | Prazos médios e volume por laboratório | `LOW` | Sim (BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `reports.commissions.view` | Relatório de Comissões | Posição de comissão a pagar para vendedores | `HIGH` | Sim (TENANT) | - | - | NEW_REQUIRED |

---

## 12. Cadastros de Produtos & Precificação (`products` / `pricing`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `products.view` | Visualizar Produtos | Consultar catálogo de armações, lentes e serviços | `LOW` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `products.create` | Cadastrar Produto | Incluir produto no catálogo geral | `MEDIUM` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `products.edit` | Editar Produto | Alterar especificações técnicas e referências | `MEDIUM` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `products.delete` | Inativar Produto | Inativar item do catálogo de vendas | `HIGH` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `products.categories.manage`| Gerenciar Categorias e Marcas | Organizar taxonomia do catálogo | `LOW` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `products.frames.view` | Visualizar Armações | Consultar especificações de aro, ponte e haste | `LOW` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `products.lenses.view` | Visualizar Lentes | Consultar tabelas de índices e tratamentos | `LOW` | Sim (TENANT) | - | `products.view` | NEW_REQUIRED |
| `pricing.tables.view` | Consultar Tabelas de Preço | Visualizar preços de venda e tabelas ativas | `LOW` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `pricing.tables.manage` | Gerenciar Tabelas de Preço | Alterar margens, markup e preços de venda | `HIGH` | Sim (TENANT) | - | `pricing.tables.view` | NEW_REQUIRED |
| `pricing.manage` | Pricing & Margem Competitiva | Análise de precificação dinâmica | `HIGH` | Sim (TENANT) | - | `pricing.tables.view` | NEW_REQUIRED |

---

## 13. Administração & Segurança do Tenant (`admin`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `admin.access` | Acessar Módulo Administração | Acessar painel administrativo do tenant | `HIGH` | Sim (TENANT) | - | - | MIGRATED |
| `admin.users.view` | Listar Usuários | Visualizar usuários da empresa e filiais | `MEDIUM` | Sim (TENANT) | - | `admin.access` | NEW_REQUIRED |
| `admin.users.manage` | Criar e Editar Usuários | Criar logins, alterar dados e resetar senhas | `HIGH` | Sim (TENANT) | - | `admin.users.view` | MIGRATED |
| `admin.users.disable` | Inativar / Bloquear Usuário | Desativar acesso do colaborador ao ERP | `HIGH` | Sim (TENANT) | - | `admin.users.view` | NEW_REQUIRED |
| `admin.groups.view` | Visualizar Grupos de Acesso | Consultar perfis e matrizes de permissões | `MEDIUM` | Sim (TENANT) | - | `admin.access` | NEW_REQUIRED |
| `admin.groups.manage` | Criar e Configurar Grupos | Salvar, duplicar e ajustar permissões de grupos | `CRITICAL` | Sim (TENANT) | - | `admin.groups.view` | MIGRATED |
| `admin.permissions.view` | Visualizar Permissões Efetivas | Consultar histórico e simulador de acessos | `MEDIUM` | Sim (TENANT) | - | `admin.access` | NEW_REQUIRED |
| `admin.permissions.manage` | Atribuir Permissões e Overrides | Conceder exceções individuais e alterar limites | `CRITICAL` | Sim (TENANT) | - | `admin.permissions.view` | MIGRATED |
| `admin.audit.view` | Consultar Trilha de Auditoria | Acessar logs de alterações de segurança e acesso | `HIGH` | Sim (TENANT) | - | `admin.access` | MIGRATED |
| `admin.company.manage` | Configurar Dados da Empresa | Alterar razão social, regime tributário e logo | `CRITICAL` | Sim (TENANT) | - | `admin.access` | MIGRATED |
| `admin.branches.manage` | Gerenciar Filiais | Criar, configurar e inativar filiais da rede | `CRITICAL` | Sim (TENANT) | - | `admin.access` | MIGRATED |
| `admin.integrations.manage` | Gerenciar Integrações e API Keys| Configurar webhooks, WhatsApp e meios de pgto | `CRITICAL` | Sim (TENANT) | - | `admin.access` | MIGRATED |
| `admin.backup.manage` | Gerenciar Backups e Exportações | Exportar dump de dados da empresa | `CRITICAL` | Sim (TENANT) | - | `admin.access` | MIGRATED |

---

## 14. Médicos, Laboratórios & Profissões (`medical_network`)

| PermissionKey | DisplayName | Descrição | RiskLevel | SupportsScope | PolicyKey | Dependências | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| `doctors.view` | Visualizar Oftalmologistas/Optom | Consultar lista de prescritores e CRM | `LOW` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `doctors.manage` | Cadastrar/Editar Médicos | Cadastrar novos especialistas | `MEDIUM` | Sim (TENANT) | - | `doctors.view` | NEW_REQUIRED |
| `laboratories.view` | Visualizar Laboratórios | Consultar rede conveniada de montagem | `LOW` | Sim (TENANT) | - | - | NEW_REQUIRED |
| `laboratories.manage` | Cadastrar/Editar Laboratórios | Configurar prazos e contatos de laboratórios | `MEDIUM` | Sim (TENANT) | - | `laboratories.view` | NEW_REQUIRED |
| `commissions.view` | Consultar Comissões de Venda | Visualizar comissões acumuladas | `HIGH` | Sim (OWN/BRANCH/TENANT) | - | - | NEW_REQUIRED |
| `commissions.settle` | Liberar / Pagar Comissões | Autorizar quitação financeira de comissões | `CRITICAL` | Sim (TENANT) | - | `commissions.view` | NEW_REQUIRED |
