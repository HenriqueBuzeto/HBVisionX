# HBVisionX — 03 Relatório Detalhado por Módulo (Retificado & Reconciliado)

> Auditoria Técnica Diagnóstica de 100% dos Módulos, Páginas e Subpáginas reais do sistema.
> Baseline: Commit `3c6a3fc97a42bd506088d1945b65040d40ba6352` (branch: `patch/gate10-enterprise-production-readiness`)

## Módulo: Dashboard

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-001 | Visão geral | `/dashboard` | IMPLEMENTADO | `/api/cadastros/clientes` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-002 | Indicadores | `/dashboard/indicadores` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/5/6/10]` | **86%** | PENDENTE |
| HBVX-AUD-003 | Agenda do dia | `/dashboard/agenda` | IMPLEMENTADO | `/api/cadastros/funcionarios -> /api/funcionarios` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-004 | Pedidos pendentes | `/dashboard/pedidos-pendentes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-005 | Alertas | `/dashboard/alertas` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-006 | Resumo financeiro | `/dashboard/resumo-financeiro` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 6
- **Implementadas (>=80%):** 5
- **Parciais (1-79%):** 1
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **85.17%**

---

## Módulo: Cadastros

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-007 | Clientes | `/cadastros/clientes` | IMPLEMENTADO | `/api/cadastros/clientes -> /api/clientes` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-008 | Convênios | `/cadastros/clientes/convenios` | IMPLEMENTADO | `/api/cadastros/clientes/convenios/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-009 | Empresas conveniadas | `N/A` | PLACEHOLDER | `N/A` | SEM PERSISTENCIA | PLACEHOLDER | `[5/0/0/0/0/0/0]` | **5%** | PENDENTE |
| HBVX-AUD-010 | Dependentes | `N/A` | PLACEHOLDER | `N/A` | SEM PERSISTENCIA | PLACEHOLDER | `[5/0/0/0/0/0/0]` | **5%** | PENDENTE |
| HBVX-AUD-011 | Grupos de clientes | `/cadastros/clientes/grupos-clientes` | IMPLEMENTADO | `/api/cadastros/clientes-grupos/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-012 | Tags | `/cadastros/clientes/tags` | IMPLEMENTADO | `/api/cadastros/clientes-tags/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-013 | Origens | `/cadastros/clientes/origens` | IMPLEMENTADO | `/api/cadastros/clientes-origens/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-014 | Profissões | `/cadastros/clientes/profissoes` | IMPLEMENTADO | `/api/cadastros/clientes-profissoes/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-015 | Condições de pagamento | `/cadastros/clientes/condicoes-pagamento` | IMPLEMENTADO | `/api/cadastros/clientes-condicoes-pagamento/${editing.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-016 | Tabelas de desconto | `/cadastros/clientes/tabelas-desconto` | IMPLEMENTADO | `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(editing.id)}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-017 | Limites de crédito | `/cadastros/clientes/limites-credito` | IMPLEMENTADO | `/api/v1/customers/${cust}/credit/profile` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |
| HBVX-AUD-018 | Aniversariantes | `/cadastros/clientes/aniversariantes` | IMPLEMENTADO | `/api/cadastros/clientes` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-019 | LGPD | `/cadastros/clientes/lgpd` | IMPLEMENTADO | `/api/cadastros/clientes` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-020 | Bloqueios | `/cadastros/clientes/bloqueios` | IMPLEMENTADO | `/api/cadastros/clientes/${encodeURIComponent(customerId)}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-021 | Fornecedores | `/cadastros/fornecedores` | IMPLEMENTADO | `/api/cadastros/fornecedores -> /api/fornecedores` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-022 | Médicos | `/cadastros/medicos` | IMPLEMENTADO | `/api/cadastros/medicos -> /api/medicos` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-023 | Laboratórios | `/cadastros/laboratorios` | IMPLEMENTADO | `/api/cadastros/laboratorios -> /api/laboratorios` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-024 | Usuários | `/cadastros/usuarios` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-025 | Cargos | `/cadastros/cargos` | IMPLEMENTADO (VIA ROTA DINAMICA [entity]) | `/api/cadastros/cargos -> MasterDataCatalog` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/10/5]` | **95%** | PENDENTE |
| HBVX-AUD-026 | Empresas | `/cadastros/empresas` | IMPLEMENTADO (VIA ROTA DINAMICA [entity]) | `/api/cadastros/empresas -> MasterDataCatalog` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/10/5]` | **95%** | PENDENTE |
| HBVX-AUD-027 | Filiais | `/cadastros/filiais` | IMPLEMENTADO (VIA ROTA DINAMICA [entity]) | `/api/cadastros/filiais -> MasterDataCatalog` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/10/5]` | **95%** | PENDENTE |
| HBVX-AUD-028 | Produtos | `/cadastros/produtos` | IMPLEMENTADO | `/api/cadastros/produtos -> /api/produtos` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-029 | Taxonomia Comercial | `/cadastros/taxonomia` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/15/10/5]` | **70%** | PENDENTE |
| HBVX-AUD-030 | Marcas & Modelos | `/cadastros/marcas` | IMPLEMENTADO | `/api/cadastros/fornecedores` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/10/10]` | **100%** | PENDENTE |
| HBVX-AUD-031 | Coleções | `/cadastros/colecoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/15/10/5]` | **70%** | PENDENTE |
| HBVX-AUD-032 | Atributos Ópticos | `/cadastros/atributos-opticos` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/15/10/5]` | **70%** | PENDENTE |
| HBVX-AUD-033 | Catálogo de Lentes | `/cadastros/catalogo-lentes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/15/10/5]` | **70%** | PENDENTE |
| HBVX-AUD-034 | Tabela de desconto | `/cadastros/clientes/tabelas-desconto` | IMPLEMENTADO | `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(editing.id)}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-035 | Tabelas de preço | `/cadastros/tabelas-preco` | IMPLEMENTADO (VIA ROTA DINAMICA [entity]) | `/api/cadastros/tabelas-preco -> MasterDataCatalog` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/10/5]` | **95%** | PENDENTE |
| HBVX-AUD-036 | Serviços | `/cadastros/servicos` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 30
- **Implementadas (>=80%):** 22
- **Parciais (1-79%):** 7
- **Inexistentes / Não Criadas (0%):** 1
- **Completude Média:** **80.77%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Serviços

---

## Módulo: Comercial

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-037 | Balcão (Atendimento) | `/pdv/balcao` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/10/5]` | **55%** | PENDENTE |
| HBVX-AUD-038 | Todas as OS | `/comercial/ordens-servico` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-039 | Montagem & Laboratório | `/comercial/montagem` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-040 | Modo TV | `/comercial/montagem/tv` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-041 | PDV (Caixa / NFC-e) | `/pdv/nfce` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/10/5]` | **60%** | PENDENTE |
| HBVX-AUD-042 | Orçamentos | `/comercial/orcamentos` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-043 | Gestão de Caixa | `/financeiro/caixa` | IMPLEMENTADO | `/api/finance/cash/sessions` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-044 | Manutenção de vendas | `/comercial/vendas/manutencao` | IMPLEMENTADO | `/api/sales/maintenance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-045 | Relatórios de vendas | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-046 | Vendas por período | `/relatorios/comercial?filtro=periodo` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-047 | Vendas por clientes | `/relatorios/comercial?filtro=cliente` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-048 | Vendas por vendedor | `/relatorios/comercial?filtro=vendedor` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-049 | Trocas e devoluções | `/comercial/trocas-devolucoes` | IMPLEMENTADO | `NENHUM (APENAS MOCK EM MEMORIA)` | MOCK / SIMULADO | MOCK / SIMULADO | `[10/20/0/5/5/5/0]` | **35%** | PENDENTE |
| HBVX-AUD-050 | Comissões | `/comercial/comissoes` | IMPLEMENTADO | `NENHUM (APENAS MOCK EM MEMORIA)` | MOCK / SIMULADO | MOCK / SIMULADO | `[10/20/0/5/5/5/0]` | **35%** | PENDENTE |
| HBVX-AUD-051 | Metas de vendedores | `/comercial/metas` | IMPLEMENTADO | `NENHUM (APENAS MOCK EM MEMORIA)` | MOCK / SIMULADO | MOCK / SIMULADO | `[10/20/0/5/5/5/0]` | **35%** | PENDENTE |
| HBVX-AUD-052 | Convênios | `/comercial/convenios` | IMPLEMENTADO | `NENHUM (APENAS MOCK EM MEMORIA)` | MOCK / SIMULADO | MOCK / SIMULADO | `[10/20/0/5/5/5/0]` | **35%** | PENDENTE |
| HBVX-AUD-053 | Vale presente | `/comercial/vale-presente` | IMPLEMENTADO | `NENHUM (APENAS MOCK EM MEMORIA)` | MOCK / SIMULADO | MOCK / SIMULADO | `[10/20/0/5/5/5/0]` | **35%** | PENDENTE |
| HBVX-AUD-054 | CLV & Fidelização | `/crm/clv-fidelizacao` | IMPLEMENTADO | `/api/v1/customers/${p.customerId}/clv/history` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-055 | Pricing & Margem | `/comercial/pricing` | IMPLEMENTADO | `/api/v1/branches/${mockBranchId}/pricing/policy/effective` | DADOS REAIS PERSISTIDOS | COM PROBLEMAS | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 19
- **Implementadas (>=80%):** 12
- **Parciais (1-79%):** 7
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **73.16%**

---

## Módulo: Ordens e Laboratório

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-063 | Ordens de serviço | `/ordens-laboratorio/ordens-servico` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-064 | Itens da ordem | `/ordens-laboratorio/itens-ordem` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-065 | Pedidos ao laboratório | `/ordens-laboratorio/pedidos-laboratorio` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-066 | Acompanhamento do laboratório | `/ordens-laboratorio/acompanhamento` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-067 | Status de produção | `/ordens-laboratorio/status-producao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-068 | Fila de montagem | `/ordens-laboratorio/fila-montagem` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-069 | Remessas | `/ordens-laboratorio/remessas` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-070 | Conferência | `/ordens-laboratorio/conferencia` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-071 | Entregas | `/ordens-laboratorio/entregas` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 9
- **Implementadas (>=80%):** 0
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 9
- **Completude Média:** **0.00%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Ordens de serviço, Itens da ordem, Pedidos ao laboratório, Acompanhamento do laboratório, Status de produção, Fila de montagem, Remessas, Conferência, Entregas

---

## Módulo: Estoque

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-072 | Estoque geral | `/estoque/geral` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-073 | Estoque por filial | `/estoque/por-filial` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-074 | Movimentações | `/estoque/movimentacoes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-075 | Ajustes | `/estoque/ajustes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-076 | Transferências | `/estoque/transferencias` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-077 | Reservas | `/estoque/reservas` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-078 | Inventário | `/estoque/inventario` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-079 | Condicional | `/estoque/condicional` | IMPLEMENTADO | `/api/stock/conditionals/${summary.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-080 | Consignação | `/estoque/consignacao` | IMPLEMENTADO | `/api/stock/consignments/${summary.id}` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-081 | Estoque mínimo | `/estoque/minimo` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-082 | Produtos parados | `/estoque/parados` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-083 | Giro de estoque | `/estoque/giro` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-084 | Alertas | `/estoque/alertas` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-085 | Auditoria | `/estoque/auditoria` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 14
- **Implementadas (>=80%):** 12
- **Parciais (1-79%):** 2
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **88.14%**

---

## Módulo: Compras

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-086 | Pedido de compra | `/compras/pedidos-compra` | IMPLEMENTADO | `/api/purchase-orders/kpis` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |
| HBVX-AUD-087 | Entrada de mercadorias | `/compras/recebimentos` | IMPLEMENTADO | `/api/purchase-receipts` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-088 | Importação XML | `/compras/importacao-xml` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |
| HBVX-AUD-089 | Conferência de nota | `/compras/conferencias` | IMPLEMENTADO | `/api/purchase-reconciliations/${selectedId}/items` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-090 | Devolução ao fornecedor | `/compras/devolucoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-091 | Histórico de compras | `/compras/historico-precos` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 6
- **Implementadas (>=80%):** 4
- **Parciais (1-79%):** 2
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **82.67%**

---

## Módulo: Óptica

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-056 | Receitas oftalmológicas | `/optica/receitas` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-057 | Histórico de receitas | `/optica/historico-receitas` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-058 | Medidas do cliente | `/optica/medidas-cliente` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-059 | Simulação de lentes | `/optica/simulacao-lentes` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-060 | Adaptação de lentes | `/optica/adaptacao-lentes` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-061 | Garantias | `/optica/garantias` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-062 | Retornos | `/optica/retornos` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 7
- **Implementadas (>=80%):** 0
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 7
- **Completude Média:** **0.00%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Receitas oftalmológicas, Histórico de receitas, Medidas do cliente, Simulação de lentes, Adaptação de lentes, Garantias, Retornos

---

## Módulo: Financeiro

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-092 | Caixa | `/financeiro/caixa` | IMPLEMENTADO | `/api/finance/cash/sessions` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/10/10]` | **95%** | PENDENTE |
| HBVX-AUD-093 | Mensalidades | `/financeiro/mensalidades` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-094 | Contas a receber | `/financeiro/contas-receber` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-095 | Manutenção | `/financeiro/contas-receber/manutencao` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-096 | Relatórios | `/relatorios/financeiro?aba=receber` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-097 | Contas a pagar | `/financeiro/contas-pagar` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-098 | Manutenção | `/financeiro/contas-pagar/manutencao` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-099 | Relatórios | `/relatorios/financeiro?aba=pagar` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-100 | Fluxo de caixa | `/financeiro/fluxo-caixa` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |
| HBVX-AUD-101 | Plano de contas | `/financeiro/plano-contas` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-102 | Centro de custos | `/financeiro/centro-custos` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-103 | Conciliação bancária | `/financeiro/conciliacao` | IMPLEMENTADO | `/api/financial/reconciliation/bank/summary` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-104 | DRE simplificado | `/financeiro/dre` | IMPLEMENTADO | `/api/v1/branches/00000000-0000-0000-0000-000000000000/financial/dre/accrual-statement` | DADOS REAIS PERSISTIDOS | COM PROBLEMAS | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-105 | Orçamento (Budget vs Actual) | `/financeiro/orcamento` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-106 | Forecast & Cenários | `/financeiro/forecast` | IMPLEMENTADO | `/api/financial/forecasts/branches/${demoBranchId}/${demoScenarioId}/revisions/${demoRevisionId}/simulate` | DADOS REAIS PERSISTIDOS | COM PROBLEMAS | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-107 | Tesouraria & Liquidez | `/financeiro/tesouraria` | IMPLEMENTADO | `/api/v1/branches/${mockBranchId}/treasury/liquidity/stress-test` | DADOS REAIS PERSISTIDOS | COM PROBLEMAS | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |
| HBVX-AUD-108 | Cobrança & Recuperação | `/financeiro/cobranca` | IMPLEMENTADO | `/api/v1/collections/portfolio` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/15/6/10]` | **96%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 17
- **Implementadas (>=80%):** 15
- **Parciais (1-79%):** 2
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **88.59%**

---

## Módulo: Fiscal

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-109 | Configuração fiscal | `/fiscal/configuracoes` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-110 | Natureza de operação | `/fiscal/natureza-operacao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-111 | CFOP | `/fiscal/cfop` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-112 | NCM | `/fiscal/ncm` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-113 | Regras tributárias | `/fiscal/regras-tributarias` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-114 | NFC-e | `/fiscal/nfce` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-115 | NF-e | `/fiscal/nfe` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-116 | Cancelamentos | `/fiscal/cancelamentos` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-117 | Carta de correção | `/fiscal/carta-correcao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-118 | Inutilização | `/fiscal/inutilizacao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-119 | XML emitidos | `/fiscal/xml-emitidos` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-120 | XML recebidos | `/fiscal/xml-recebidos` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-121 | Certificado digital | `/fiscal/certificado-digital` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 13
- **Implementadas (>=80%):** 0
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 13
- **Completude Média:** **0.00%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Configuração fiscal, Natureza de operação, CFOP, NCM, Regras tributárias, NFC-e, NF-e, Cancelamentos, Carta de correção, Inutilização, XML emitidos, XML recebidos, Certificado digital

---

## Módulo: CRM / Pós-venda

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-122 | Carteira de clientes | `/crm/carteira-clientes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-123 | Histórico do cliente | `/crm/historico-cliente` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-124 | Campanhas | `/crm/campanhas` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-125 | Lembretes de retorno | `/crm/lembretes-retorno` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-126 | Aniversariantes | `/crm/aniversariantes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-127 | Fidelidade | `/crm/fidelidade` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-128 | Indicações | `/crm/indicacoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-129 | Pós-venda | `/crm/pos-venda` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-130 | Pesquisa de satisfação | `/crm/pesquisa-satisfacao` | IMPLEMENTADO | `/api/cadastros/clientes -> /api/clientes` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 9
- **Implementadas (>=80%):** 4
- **Parciais (1-79%):** 5
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **74.33%**

---

## Módulo: Relatórios

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-131 | Visão Executiva & BI | `/relatorios/bi` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-132 | Comparativo de Filiais | `/relatorios/bi?tab=filiais` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-133 | Metas & Performance | `/relatorios/bi?tab=metas` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-134 | Vendas Consolidadas | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-135 | Análise por Produto | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-136 | Vendas por Marca & Linha | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-137 | Orçamentos & Conversão | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-138 | Balcão PDV & Cupons | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-139 | Comissões de Vendedores | `/relatorios/comercial` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-140 | Base de Clientes & RFM | `/relatorios/clientes` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-141 | CLV & Retenção (Cohorts) | `/relatorios/clientes` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-142 | Inativos & Recuperação | `/relatorios/clientes` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-143 | Convênios & Parcerias | `/relatorios/clientes` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-144 | Posição & Disponibilidade | `/relatorios/estoque` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-145 | Giro, Cobertura & Curva ABC | `/relatorios/estoque` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-146 | Kardex & Movimentações | `/relatorios/estoque` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-147 | Compras & Fornecedores | `/relatorios/estoque` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-148 | Inventário & Acuracidade | `/relatorios/estoque` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-149 | Painel de Ordens de Serviço | `/relatorios/laboratorio` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-150 | SLA de Montagem & Lab | `/relatorios/laboratorio?tab=sla` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-151 | Retrabalhos & Inspeção | `/relatorios/laboratorio?tab=retrabalho` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-152 | Volume por Índice & Tratamento | `/relatorios/laboratorio?tab=mix-optico` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-153 | Painel Financeiro Geral | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-154 | Contas a Receber & Aging | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-155 | Contas a Pagar & Compromissos | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-156 | Fluxo de Caixa (Real x Proj) | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-157 | DRE Gerencial por Filial | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-158 | Conciliação & Auditoria Caixa | `/relatorios/financeiro` | IMPLEMENTADO | `/api/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-159 | Auditoria & Timeline | `/relatorios/governanca?tab=auditoria` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-160 | Permissões Enterprise | `/relatorios/governanca?tab=permissoes` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-161 | Qualidade do Catálogo | `/relatorios/governanca?tab=catalogo` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-162 | Qualidade de Dados | `/relatorios/governanca?tab=dados` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-163 | Integridade Técnica & OCC | `/relatorios/governanca?tab=integridade` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-164 | Radar de Exceções | `/relatorios/governanca?tab=excecoes` | IMPLEMENTADO | `/api/reports/governance` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 34
- **Implementadas (>=80%):** 34
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **91.00%**

---

## Módulo: E-commerce

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-165 | Catálogo | `/ecommerce/catalogo` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-166 | Produtos publicados | `/ecommerce/produtos-publicados` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-167 | Pedidos online | `/ecommerce/pedidos-online` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-168 | Estoque do site | `/ecommerce/estoque-site` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-169 | Sincronização ERP x Loja | `/ecommerce/sincronizacao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-170 | Cupons | `/ecommerce/cupons` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-171 | Clientes online | `/ecommerce/clientes-online` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 7
- **Implementadas (>=80%):** 0
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 7
- **Completude Média:** **0.00%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Catálogo, Produtos publicados, Pedidos online, Estoque do site, Sincronização ERP x Loja, Cupons, Clientes online

---

## Módulo: Administração

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-172 | Usuários & Acessos | `/administracao/usuarios-perfis` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-173 | Grupos de Acesso | `/administracao/perfis` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/15/6/5]` | **66%** | PENDENTE |
| HBVX-AUD-174 | Catálogo de Permissões | `/administracao/permissoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-175 | Auditoria de Segurança | `/administracao/auditoria` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-176 | Políticas de Segurança | `/administracao/politicas-seguranca` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-177 | Sessões Ativas | `/administracao/sessoes` | IMPLEMENTADO | `/api/rest` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-178 | Logs do Sistema | `/administracao/logs` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-179 | Configurações Gerais | `/administracao/configuracoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-180 | Integrações | `/administracao/integracoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-181 | Webhooks | `/administracao/webhooks` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-182 | API Keys | `/administracao/api-keys` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-183 | Backup & Exportação | `/administracao/backup` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-184 | Migrações | `/administracao/migracoes` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/10/6/5]` | **61%** | PENDENTE |
| HBVX-AUD-185 | Monitoramento | `/administracao/monitoramento` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 14
- **Implementadas (>=80%):** 3
- **Parciais (1-79%):** 11
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **62.79%**

---

## Módulo: Configurações

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-186 | Visão geral | `/settings` | IMPLEMENTADO | `/api/settings/company` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-187 | Empresa | `/settings/company` | IMPLEMENTADO | `/api/settings/company` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-188 | Filiais | `/settings/branches` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-189 | Fiscal | `/settings/fiscal` | IMPLEMENTADO | `/api/settings/branches` | DADOS REAIS PERSISTIDOS | IMPLEMENTADA | `[10/20/15/20/10/6/10]` | **91%** | PENDENTE |
| HBVX-AUD-190 | PDV | `/settings/pdv` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-191 | Caixa | `/settings/cash` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-192 | Impressão | `/settings/printing` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/15/5/5/5/6/5]` | **51%** | PENDENTE |
| HBVX-AUD-193 | Estoque | `/settings/stock` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |
| HBVX-AUD-194 | Vendas | `/settings/sales` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |
| HBVX-AUD-195 | Financeiro | `/settings/finance` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |
| HBVX-AUD-196 | Usuários e permissões | `/settings/users-permissions` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |
| HBVX-AUD-197 | Integrações | `/settings/integrations` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |
| HBVX-AUD-198 | Auditoria | `/settings/audit` | IMPLEMENTADO | `N/A OU DADOS LOCAIS` | ESTATICO / LOCAL | INTEGRADA PARCIALMENTE | `[10/20/5/5/5/6/5]` | **56%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 13
- **Implementadas (>=80%):** 4
- **Parciais (1-79%):** 9
- **Inexistentes / Não Criadas (0%):** 0
- **Completude Média:** **65.62%**

---

## Módulo: Ajuda

| ID | Página | Rota | Frontend | Backend & Endpoint | Dados Reais | Estado | Scorecard [R/F/B/D/Fl/P/T] | Completude | QA Manual |
|---|---|---|---|---|---|---|:---:|---:|---|
| HBVX-AUD-199 | Base de conhecimento | `/ajuda/base-conhecimento` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-200 | Tutoriais | `/ajuda/tutoriais` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-201 | Suporte | `/ajuda/suporte` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-202 | Sobre o sistema | `/ajuda/sobre` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |
| HBVX-AUD-203 | Versão | `/ajuda/versao` | NÃO CRIADO | `N/A` | NÃO INTEGRADO | NÃO CRIADA | `[0/0/0/0/0/0/0]` | **0%** | PENDENTE |

### Análise Técnica do Módulo

- **Total de itens folha no menu:** 5
- **Implementadas (>=80%):** 0
- **Parciais (1-79%):** 0
- **Inexistentes / Não Criadas (0%):** 5
- **Completude Média:** **0.00%**

> [!WARNING]
> **Páginas sem rota no App Router (HTTP 404):** Base de conhecimento, Tutoriais, Suporte, Sobre o sistema, Versão

---
