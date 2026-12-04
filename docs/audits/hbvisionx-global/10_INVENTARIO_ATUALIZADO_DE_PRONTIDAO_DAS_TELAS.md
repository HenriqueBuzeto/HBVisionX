# HBVisionX — Documento 10: Inventário Canônico e Atualizado de Prontidão das Telas (Pós-Gates Globais 01–04)

**Sistema:** HBVisionX Enterprise Cloud Edition (.NET 10 / Next.js 14 / PostgreSQL)  
**Data da Versão Canônica:** 12 de Novembro de 2026  
**Finalidade:** Inventário canônico definitivo com o estado real de implementação, natureza de navegação e roteiro de acabamento manual das telas pós-Gate 04.  
**Base Canônica:** 203 itens de navegação reconciliados (123 páginas físicas ativas no Next.js).  
**Status de Homologação Manual (UAT):** **PENDENTE** (Reserva formal de governança executiva).  

---

## 1. Resumo Executivo Geral e Conciliação Numérica

| Dimensão / Indicador | Quantidade | Percentual | Situação Técnica / Justificativa Canônica |
|---|:---:|:---:|---|
| **Total de Itens Auditados no Menu/Inventário** | **203** | **100,00%** | Inventário canônico oficial estritamente preservado e inalterado |
| **Telas Prontas Tecnicamente (Classe A)** | **124** | **61,08%** | 115 telas avançadas históricas + 5 telas comerciais do Gate 04 + 4 itens atendidos por rotas canônicas prontas |
| **Telas Parcialmente Prontas (Classe B)** | **45** | **22,17%** | Possuem frontend implementado, mas operam com dados locais, mocks parciais ou pendências de persistência |
| **Telas Não Prontas / Não Criadas (Classe C)** | **27** | **13,30%** | Itens com Graceful Degradation (`comingSoon: true`) com diálogo institucional, sem erro HTTP 404 |
| **Itens Fora do Escopo Atual** | **7** | **3,45%** | Módulo de E-commerce isolado da gestão física da ótica |
| **Telas com Problemas Funcionais Conhecidos** | **0** | **0,00%** | Todos os bloqueadores de permissão (DRE) e mocks fixos do comercial foram eliminados |
| **Telas Pendentes de QA Manual (Staging/UAT)** | **169** | **83,25%** | Somente interfaces implementadas (124 prontas + 45 parciais). Itens Coming Soon (27) e E-commerce (7) são Não Aplicáveis |
| **QA Manual Não Aplicável** | **34** | **16,75%** | 27 Coming Soon + 7 E-commerce fora de escopo (não possuem tela a homologar) |

### Distinção Arquitetural de Navegação (Páginas Físicas vs. Itens de Menu):
- **Itens de Navegação no Sidebar:** 203 itens auditados de ponta a ponta.
- **Páginas Físicas Ativas no Repositório (App Router):** **123 páginas físicas exclusivas** no diretório `app/(app)/` que atendem aos 169 contratos operacionais.
- **Composição dos 169 Contratos Navegáveis:**
  - **129 páginas diretas 1:1:** O item do menu aponta diretamente para sua própria página física.
  - **30 abas compartilhadas e atalhos analíticos:** Submenus que abrem abas parametrizadas (ex.: abas de relatórios `?tab=...`, filtros de vendas e subrotas dinâmicas).
  - **10 rotas canônicas compartilhadas:** Itens unificados no Gate 02 que reaproveitam páginas centrais especializadas (ex.: `/fiscal/configuracoes` ➔ `/settings/fiscal`).

---

## 2. Reconciliação dos 10 Itens Redirecionados no Gate 02

No diagnóstico histórico anterior, 10 itens apresentavam completude técnica declarada como "0%" por apontarem para rotas que não possuíam arquivos físicos com aquele exato caminho. No Gate Global 02, tais itens foram canonicamente re-roteados para fluxos centrais equivalentes existentes no sistema.

A reavaliação canônica atribui a prontidão técnica real da página de destino:

| ID | Item de Menu | Rota Original | Rota Canônica de Destino | Arquivo Físico Existente | Situação Real da Tela de Destino | Classificação Canônica |
|---|---|---|---|---|---|:---:|
| **HBVX-AUD-063** | Ordens de serviço | `/ordens-laboratorio/ordens-servico` | `/comercial/ordens-servico` | `app/(app)/comercial/ordens-servico/page.tsx` | Pronta (Gestão completa de OS integrada) | **A — Pronta** |
| **HBVX-AUD-067** | Status de produção | `/ordens-laboratorio/status-producao` | `/laboratorio/fila-producao` | `app/(app)/laboratorio/fila-producao/page.tsx` | Parcial (Kanban visual necessita conexão a ordens) | **B — Parcial** |
| **HBVX-AUD-068** | Fila de montagem | `/ordens-laboratorio/fila-montagem` | `/comercial/montagem` | `app/(app)/comercial/montagem/page.tsx` | Pronta (Fila de montagem de bancada integrada) | **A — Pronta** |
| **HBVX-AUD-070** | Conferência | `/ordens-laboratorio/conferencia` | `/laboratorio/conferencia-tecnica` | `app/(app)/laboratorio/conferencia-tecnica/page.tsx` | Parcial (Checklist óptico necessita persistência de laudo) | **B — Parcial** |
| **HBVX-AUD-109** | Configuração fiscal | `/fiscal/configuracoes` | `/settings/fiscal` | `app/(app)/settings/fiscal/page.tsx` | Pronta (Hub central de configurações fiscais) | **A — Pronta** |
| **HBVX-AUD-113** | Regras tributárias | `/fiscal/regras-tributarias` | `/settings/fiscal/tax` | `app/(app)/settings/fiscal/tax/page.tsx` | Parcial (Visual em modo read-only, cálculo dinâmico pendente) | **B — Parcial** |
| **HBVX-AUD-114** | NFC-e | `/fiscal/nfce` | `/settings/fiscal/nfce` | `app/(app)/settings/fiscal/nfce/page.tsx` | Parcial (Configuração de série/CSC sem teste síncrono SEFAZ) | **B — Parcial** |
| **HBVX-AUD-115** | NF-e | `/fiscal/nfe` | `/settings/fiscal/nfe` | `app/(app)/settings/fiscal/nfe/page.tsx` | Parcial (Configuração de série sem disparo de eventos CC-e) | **B — Parcial** |
| **HBVX-AUD-119** | XML emitidos | `/fiscal/xml-emitidos` | `/fiscal/documentos?tipo=emitidos` | `app/(app)/fiscal/documentos/page.tsx` | Pronta (Consulta real a FiscalDocuments com DANFE) | **A — Pronta** |
| **HBVX-AUD-121** | Certificado digital | `/fiscal/certificado-digital` | `/settings/fiscal/certificate` | `app/(app)/settings/fiscal/certificate/page.tsx` | Parcial (Upload visual sem cofre seguro/alerta de validade) | **B — Parcial** |

> **Resultado da Reconciliação:** Dos 10 itens redirecionados, **4 itens** são atendidos por páginas de destino tecnicamente prontas (promovidos a Classe A) e **6 itens** são atendidos por páginas em modo parcial/read-only (mantidos na Classe B com percentual real de 55% a 61%, sanando o falso diagnóstico de 0%).

---

## 3. Resumo por Módulo (Estrutura Real do Sidebar)

| Módulo | Total Itens | Prontas (A) | Parciais (B) | Não Prontas (C) | Fora Escopo | QA Pendente | Taxa Prontidão |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| **Dashboard** | 6 | 5 | 1 | 0 | 0 | 6 | 83.3% |
| **Cadastros** | 30 | 22 | 5 | 3 | 0 | 27 | 73.3% |
| **Comercial** | 19 | 17 | 2 | 0 | 0 | 19 | 89.5% |
| **Óptica** | 7 | 0 | 0 | 7 | 0 | 0 | 0.0% |
| **Ordens e Laboratório** | 9 | 2 | 2 | 5 | 0 | 4 | 22.2% |
| **Estoque** | 14 | 12 | 2 | 0 | 0 | 14 | 85.7% |
| **Compras** | 6 | 4 | 2 | 0 | 0 | 6 | 66.7% |
| **Financeiro** | 17 | 15 | 2 | 0 | 0 | 17 | 88.2% |
| **Fiscal** | 13 | 2 | 4 | 7 | 0 | 6 | 15.4% |
| **CRM / Pós-venda** | 9 | 4 | 5 | 0 | 0 | 9 | 44.4% |
| **Relatórios** | 34 | 34 | 0 | 0 | 0 | 34 | 100.0% |
| **E-commerce** | 7 | 0 | 0 | 0 | 7 | 0 | 0.0% |
| **Administração** | 14 | 3 | 11 | 0 | 0 | 14 | 21.4% |
| **Configurações** | 13 | 4 | 9 | 0 | 0 | 13 | 30.8% |
| **Ajuda** | 5 | 0 | 0 | 5 | 0 | 0 | 0.0% |
| **TOTAL** | **203** | **124** | **45** | **27** | **7** | **169** | **61,1%** |

---

## 4. Tabela Completa dos 203 Itens do Inventário Oficial

| ID | Módulo | Tela | Rota Real / Canônica | Arquivo Físico | Natureza | Frontend | Backend | Banco | Completude | Classificação | QA Manual | Próxima Ação Recomendada |
|---|---|---|---|---|---|---|---|---|:---:|:---:|:---:|---|
| HBVX-AUD-001 | Dashboard | Visão geral | `/dashboard` | `app/(app)/dashboard/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **100%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Personalização por permissões efetivas RBAC/ABAC concluída (visão comercial/vendedor e proteção estrita) |
| HBVX-AUD-002 | Dashboard | Indicadores | `/dashboard/indicadores` | `app/(app)/dashboard/indicadores/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **100%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Personalização por capacidades RBAC/ABAC concluída (gráficos, tabelas e KPIs protegidos e vendedor responsável) |
| HBVX-AUD-003 | Dashboard | Agenda do dia | `/dashboard/agenda` | `app/(app)/dashboard/agenda/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-004 | Dashboard | Pedidos pendentes | `/dashboard/pedidos-pendentes` | `app/(app)/dashboard/pedidos-pendentes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-005 | Dashboard | Alertas | `/dashboard/alertas` | `app/(app)/dashboard/alertas/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar endpoint de notificações com persistência |
| HBVX-AUD-006 | Dashboard | Resumo financeiro | `/dashboard/resumo-financeiro` | `app/(app)/dashboard/resumo-financeiro/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **100%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | RouteGuard com finance.dashboard.view implementado no frontend e [RequirePermission] no backend |
| HBVX-AUD-007 | Cadastros | Clientes | `/cadastros/clientes` | `app/(app)/cadastros/clientes/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-008 | Cadastros | Convênios | `/cadastros/clientes/convenios` | `app/(app)/cadastros/clientes/convenios/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-009 | Cadastros | Empresas conveniadas | `N/A` | `N/A (comingSoon)` | Coming Soon | Placeholder | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-010 | Cadastros | Dependentes | `N/A` | `N/A (comingSoon)` | Coming Soon | Placeholder | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-011 | Cadastros | Grupos de clientes | `/cadastros/clientes/grupos-clientes` | `app/(app)/cadastros/clientes/grupos-clientes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-012 | Cadastros | Tags | `/cadastros/clientes/tags` | `app/(app)/cadastros/clientes/tags/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-013 | Cadastros | Origens | `/cadastros/clientes/origens` | `app/(app)/cadastros/clientes/origens/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-014 | Cadastros | Profissões | `/cadastros/clientes/profissoes` | `app/(app)/cadastros/clientes/profissoes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-015 | Cadastros | Condições de pagamento | `/cadastros/clientes/condicoes-pagamento` | `app/(app)/cadastros/clientes/condicoes-pagamento/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-016 | Cadastros | Tabelas de desconto | `/cadastros/clientes/tabelas-desconto` | `app/(app)/cadastros/clientes/tabelas-desconto/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-017 | Cadastros | Limites de crédito | `/cadastros/clientes/limites-credito` | `app/(app)/cadastros/clientes/limites-credito/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-018 | Cadastros | Aniversariantes | `/cadastros/clientes/aniversariantes` | `app/(app)/cadastros/clientes/aniversariantes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-019 | Cadastros | LGPD | `/cadastros/clientes/lgpd` | `app/(app)/cadastros/clientes/lgpd/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-020 | Cadastros | Bloqueios | `/cadastros/clientes/bloqueios` | `app/(app)/cadastros/clientes/bloqueios/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-021 | Cadastros | Fornecedores | `/cadastros/fornecedores` | `app/(app)/cadastros/fornecedores/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-022 | Cadastros | Médicos | `/cadastros/medicos` | `app/(app)/cadastros/medicos/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-023 | Cadastros | Laboratórios | `/cadastros/laboratorios` | `app/(app)/cadastros/laboratorios/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-024 | Cadastros | Usuários | `/cadastros/usuarios` | `app/(app)/cadastros/usuarios/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar ao endpoint /api/cadastros/usuarios |
| HBVX-AUD-025 | Cadastros | Cargos | `/cadastros/cargos` | `app/(app)/cadastros/[entity]/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-026 | Cadastros | Empresas | `/cadastros/empresas` | `app/(app)/cadastros/[entity]/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-027 | Cadastros | Filiais | `/cadastros/filiais` | `app/(app)/cadastros/[entity]/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-028 | Cadastros | Produtos | `/cadastros/produtos` | `app/(app)/cadastros/produtos/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-029 | Cadastros | Taxonomia Comercial | `/cadastros/taxonomia` | `app/(app)/cadastros/taxonomia/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **70%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar CRUD relacional de taxonomia |
| HBVX-AUD-030 | Cadastros | Marcas & Modelos | `/cadastros/marcas` | `app/(app)/cadastros/marcas/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **100%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-031 | Cadastros | Coleções | `/cadastros/colecoes` | `app/(app)/cadastros/colecoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **70%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir coleções vinculadas ao catálogo |
| HBVX-AUD-032 | Cadastros | Atributos Ópticos | `/cadastros/atributos-opticos` | `app/(app)/cadastros/atributos-opticos/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **70%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir regras de tratamentos no banco relacional |
| HBVX-AUD-033 | Cadastros | Catálogo de Lentes | `/cadastros/catalogo-lentes` | `app/(app)/cadastros/catalogo-lentes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **70%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Estruturar catálogo técnico de blocos oftálmicos |
| HBVX-AUD-034 | Cadastros | Tabela de desconto | `/cadastros/clientes/tabelas-desconto` | `app/(app)/cadastros/clientes/tabelas-desconto/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-035 | Cadastros | Tabelas de preço | `/cadastros/tabelas-preco` | `app/(app)/cadastros/[entity]/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-036 | Cadastros | Serviços | `/cadastros/servicos` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-037 | Comercial | Balcão (Atendimento) | `/pdv/balcao` | `app/(app)/pdv/balcao/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **55%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar rascunho de balcão à API de ordens de serviço |
| HBVX-AUD-038 | Comercial | Todas as OS | `/comercial/ordens-servico` | `app/(app)/comercial/ordens-servico/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-039 | Comercial | Montagem & Laboratório | `/comercial/montagem` | `app/(app)/comercial/montagem/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-040 | Comercial | Modo TV | `/comercial/montagem/tv` | `app/(app)/comercial/montagem/tv/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-041 | Comercial | PDV (Caixa / NFC-e) | `/pdv/nfce` | `app/(app)/pdv/nfce/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **60%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Homologar integração TEF e impressão térmica ESC/POS |
| HBVX-AUD-042 | Comercial | Orçamentos | `/comercial/orcamentos` | `app/(app)/comercial/orcamentos/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-043 | Comercial | Gestão de Caixa | `/financeiro/caixa` | `app/(app)/financeiro/caixa/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-044 | Comercial | Manutenção de vendas | `/comercial/vendas/manutencao` | `app/(app)/comercial/vendas/manutencao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-045 | Comercial | Relatórios de vendas | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-046 | Comercial | Vendas por período | `/relatorios/comercial?filtro=periodo` | `app/(app)/relatorios/comercial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-047 | Comercial | Vendas por clientes | `/relatorios/comercial?filtro=cliente` | `app/(app)/relatorios/comercial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-048 | Comercial | Vendas por vendedor | `/relatorios/comercial?filtro=vendedor` | `app/(app)/relatorios/comercial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-049 | Comercial | Trocas e devoluções | `/comercial/trocas-devolucoes` | `app/(app)/comercial/trocas-devolucoes/page.tsx` | Página Física Direta | Criado | Integrado (.NET 10 / EF Core / MediatR) | Persistente (PostgreSQL) | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Executar roteiro de teste operacional em homologação e validar alçadas com diretoria |
| HBVX-AUD-050 | Comercial | Comissões | `/comercial/comissoes` | `app/(app)/comercial/comissoes/page.tsx` | Página Física Direta | Criado | Integrado (.NET 10 / EF Core / MediatR) | Persistente (PostgreSQL) | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Executar roteiro de teste operacional em homologação e validar alçadas com diretoria |
| HBVX-AUD-051 | Comercial | Metas de vendedores | `/comercial/metas` | `app/(app)/comercial/metas/page.tsx` | Página Física Direta | Criado | Integrado (.NET 10 / EF Core / MediatR) | Persistente (PostgreSQL) | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Executar roteiro de teste operacional em homologação e validar alçadas com diretoria |
| HBVX-AUD-052 | Comercial | Convênios | `/comercial/convenios` | `app/(app)/comercial/convenios/page.tsx` | Página Física Direta | Criado | Integrado (.NET 10 / EF Core / MediatR) | Persistente (PostgreSQL) | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Executar roteiro de teste operacional em homologação e validar alçadas com diretoria |
| HBVX-AUD-053 | Comercial | Vale presente | `/comercial/vale-presente` | `app/(app)/comercial/vale-presente/page.tsx` | Página Física Direta | Criado | Integrado (.NET 10 / EF Core / MediatR) | Persistente (PostgreSQL) | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Executar roteiro de teste operacional em homologação e validar alçadas com diretoria |
| HBVX-AUD-054 | Comercial | CLV & Fidelização | `/crm/clv-fidelizacao` | `app/(app)/crm/clv-fidelizacao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-055 | Comercial | Pricing & Margem | `/comercial/pricing` | `app/(app)/comercial/pricing/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-056 | Óptica | Receitas oftalmológicas | `/optica/receitas` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-057 | Óptica | Histórico de receitas | `/optica/historico-receitas` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-058 | Óptica | Medidas do cliente | `/optica/medidas-cliente` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-059 | Óptica | Simulação de lentes | `/optica/simulacao-lentes` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-060 | Óptica | Adaptação de lentes | `/optica/adaptacao-lentes` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-061 | Óptica | Garantias | `/optica/garantias` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-062 | Óptica | Retornos | `/optica/retornos` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-063 | Ordens e Laboratório | Ordens de serviço | `/comercial/ordens-servico` | `app/(app)/comercial/ordens-servico/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Integrado | Persistente | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Validar ergonomia da rota compartilhada no Sidebar |
| HBVX-AUD-064 | Ordens e Laboratório | Itens da ordem | `/ordens-laboratorio/itens-ordem` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-065 | Ordens e Laboratório | Pedidos ao laboratório | `/laboratorio/laboratorios-externos` | `app/(app)/laboratorio/laboratorios-externos/page.tsx` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-066 | Ordens e Laboratório | Acompanhamento do laboratório | `/ordens-laboratorio/acompanhamento` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-067 | Ordens e Laboratório | Status de produção | `/laboratorio/fila-producao` | `app/(app)/laboratorio/fila-producao/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar kanban de produção aos status reais de laboratório |
| HBVX-AUD-068 | Ordens e Laboratório | Fila de montagem | `/comercial/montagem` | `app/(app)/comercial/montagem/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Integrado | Persistente | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Validar ergonomia da rota compartilhada no Sidebar |
| HBVX-AUD-069 | Ordens e Laboratório | Remessas | `/ordens-laboratorio/remessas` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-070 | Ordens e Laboratório | Conferência | `/laboratorio/conferencia-tecnica` | `app/(app)/laboratorio/conferencia-tecnica/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir checklist de inspeção técnica de lentes |
| HBVX-AUD-071 | Ordens e Laboratório | Entregas | `/ordens-laboratorio/entregas` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-072 | Estoque | Estoque geral | `/estoque/geral` | `app/(app)/estoque/geral/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-073 | Estoque | Estoque por filial | `/estoque/por-filial` | `app/(app)/estoque/por-filial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-074 | Estoque | Movimentações | `/estoque/movimentacoes` | `app/(app)/estoque/movimentacoes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-075 | Estoque | Ajustes | `/estoque/ajustes` | `app/(app)/estoque/ajustes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-076 | Estoque | Transferências | `/estoque/transferencias` | `app/(app)/estoque/transferencias/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-077 | Estoque | Reservas | `/estoque/reservas` | `app/(app)/estoque/reservas/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-078 | Estoque | Inventário | `/estoque/inventario` | `app/(app)/estoque/inventario/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar apuração e travamento de estoque durante inventário |
| HBVX-AUD-079 | Estoque | Condicional | `/estoque/condicional` | `app/(app)/estoque/condicional/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-080 | Estoque | Consignação | `/estoque/consignacao` | `app/(app)/estoque/consignacao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-081 | Estoque | Estoque mínimo | `/estoque/minimo` | `app/(app)/estoque/minimo/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-082 | Estoque | Produtos parados | `/estoque/parados` | `app/(app)/estoque/parados/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-083 | Estoque | Giro de estoque | `/estoque/giro` | `app/(app)/estoque/giro/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-084 | Estoque | Alertas | `/estoque/alertas` | `app/(app)/estoque/alertas/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-085 | Estoque | Auditoria | `/estoque/auditoria` | `app/(app)/estoque/auditoria/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar auditoria de estoque ao razão de movimentações |
| HBVX-AUD-086 | Compras | Pedido de compra | `/compras/pedidos-compra` | `app/(app)/compras/pedidos-compra/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-087 | Compras | Entrada de mercadorias | `/compras/recebimentos` | `app/(app)/compras/recebimentos/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-088 | Compras | Importação XML | `/compras/importacao-xml` | `app/(app)/compras/importacao-xml/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-089 | Compras | Conferência de nota | `/compras/conferencias` | `app/(app)/compras/conferencias/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-090 | Compras | Devolução ao fornecedor | `/compras/devolucoes` | `app/(app)/compras/devolucoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar emissão fiscal de devolução ao fornecedor |
| HBVX-AUD-091 | Compras | Histórico de compras | `/compras/historico-precos` | `app/(app)/compras/historico-precos/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar histórico de custos médios às notas de entrada |
| HBVX-AUD-092 | Financeiro | Caixa | `/financeiro/caixa` | `app/(app)/financeiro/caixa/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **95%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-093 | Financeiro | Mensalidades | `/financeiro/mensalidades` | `app/(app)/financeiro/mensalidades/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-094 | Financeiro | Contas a receber | `/financeiro/contas-receber` | `app/(app)/financeiro/contas-receber/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-095 | Financeiro | Manutenção | `/financeiro/contas-receber/manutencao` | `app/(app)/financeiro/contas-receber/manutencao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-096 | Financeiro | Relatórios | `/relatorios/financeiro?aba=receber` | `app/(app)/relatorios/financeiro/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-097 | Financeiro | Contas a pagar | `/financeiro/contas-pagar` | `app/(app)/financeiro/contas-pagar/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-098 | Financeiro | Manutenção | `/financeiro/contas-pagar/manutencao` | `app/(app)/financeiro/contas-pagar/manutencao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-099 | Financeiro | Relatórios | `/relatorios/financeiro?aba=pagar` | `app/(app)/relatorios/financeiro/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-100 | Financeiro | Fluxo de caixa | `/financeiro/fluxo-caixa` | `app/(app)/financeiro/fluxo-caixa/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-101 | Financeiro | Plano de contas | `/financeiro/plano-contas` | `app/(app)/financeiro/plano-contas/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar CRUD completo de plano de contas |
| HBVX-AUD-102 | Financeiro | Centro de custos | `/financeiro/centro-custos` | `app/(app)/financeiro/centro-custos/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Exigir centro de custo no registro de despesas |
| HBVX-AUD-103 | Financeiro | Conciliação bancária | `/financeiro/conciliacao` | `app/(app)/financeiro/conciliacao/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-104 | Financeiro | DRE simplificado | `/financeiro/dre` | `app/(app)/financeiro/dre/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-105 | Financeiro | Orçamento (Budget vs Actual) | `/financeiro/orcamento` | `app/(app)/financeiro/orcamento/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-106 | Financeiro | Forecast & Cenários | `/financeiro/forecast` | `app/(app)/financeiro/forecast/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-107 | Financeiro | Tesouraria & Liquidez | `/financeiro/tesouraria` | `app/(app)/financeiro/tesouraria/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-108 | Financeiro | Cobrança & Recuperação | `/financeiro/cobranca` | `app/(app)/financeiro/cobranca/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **96%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-109 | Fiscal | Configuração fiscal | `/settings/fiscal` | `app/(app)/settings/fiscal/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Integrado | Persistente | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Validar ergonomia da rota compartilhada no Sidebar |
| HBVX-AUD-110 | Fiscal | Natureza de operação | `/fiscal/natureza-operacao` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-111 | Fiscal | CFOP | `/fiscal/cfop` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-112 | Fiscal | NCM | `/fiscal/ncm` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-113 | Fiscal | Regras tributárias | `/settings/fiscal/tax` | `app/(app)/settings/fiscal/tax/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **55%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Habilitar edição e cálculo automático de ICMS/PIS/COFINS |
| HBVX-AUD-114 | Fiscal | NFC-e | `/settings/fiscal/nfce` | `app/(app)/settings/fiscal/nfce/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **55%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Habilitar configuração de ambiente e validação de token CSC |
| HBVX-AUD-115 | Fiscal | NF-e | `/settings/fiscal/nfe` | `app/(app)/settings/fiscal/nfe/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **55%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir parâmetros operacionais de emissão de NF-e |
| HBVX-AUD-116 | Fiscal | Cancelamentos | `/fiscal/cancelamentos` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-117 | Fiscal | Carta de correção | `/fiscal/carta-correcao` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-118 | Fiscal | Inutilização | `/fiscal/inutilizacao` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-119 | Fiscal | XML emitidos | `/fiscal/documentos?tipo=emitidos` | `app/(app)/fiscal/documentos/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Integrado | Persistente | **85%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Validar ergonomia da rota compartilhada no Sidebar |
| HBVX-AUD-120 | Fiscal | XML recebidos | `/fiscal/documentos?tipo=recebidos` | `app/(app)/fiscal/documentos/page.tsx` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-121 | Fiscal | Certificado digital | `/settings/fiscal/certificate` | `app/(app)/settings/fiscal/certificate/page.tsx` | Rota Redirecionada Canônica | Criado (Na rota canônica compartilhada) | Parcial / Estático / Read-only | Parcial / Não persistido | **55%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar serviço seguro de leitura de validade de certificado |
| HBVX-AUD-122 | CRM / Pós-venda | Carteira de clientes | `/crm/carteira-clientes` | `app/(app)/crm/carteira-clientes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-123 | CRM / Pós-venda | Histórico do cliente | `/crm/historico-cliente` | `app/(app)/crm/historico-cliente/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-124 | CRM / Pós-venda | Campanhas | `/crm/campanhas` | `app/(app)/crm/campanhas/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar gateway de mensageria para disparo em lote |
| HBVX-AUD-125 | CRM / Pós-venda | Lembretes de retorno | `/crm/lembretes-retorno` | `app/(app)/crm/lembretes-retorno/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir histórico de abordagem e agendamentos |
| HBVX-AUD-126 | CRM / Pós-venda | Aniversariantes | `/crm/aniversariantes` | `app/(app)/crm/aniversariantes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-127 | CRM / Pós-venda | Fidelidade | `/crm/fidelidade` | `app/(app)/crm/fidelidade/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar pontuação de fidelidade ao checkout de vendas |
| HBVX-AUD-128 | CRM / Pós-venda | Indicações | `/crm/indicacoes` | `app/(app)/crm/indicacoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar validação de vouchers de indicação no checkout |
| HBVX-AUD-129 | CRM / Pós-venda | Pós-venda | `/crm/pos-venda` | `app/(app)/crm/pos-venda/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir notas de satisfação vinculadas à OS entregue |
| HBVX-AUD-130 | CRM / Pós-venda | Pesquisa de satisfação | `/crm/pesquisa-satisfacao` | `app/(app)/crm/pesquisa-satisfacao/page.tsx` | Página Física Direta | Criado | INTEGRADO VIA BFF/ADAPTER | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-131 | Relatórios | Visão Executiva & BI | `/relatorios/bi` | `app/(app)/relatorios/bi/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-132 | Relatórios | Comparativo de Filiais | `/relatorios/bi?tab=filiais` | `app/(app)/relatorios/bi/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-133 | Relatórios | Metas & Performance | `/relatorios/bi?tab=metas` | `app/(app)/relatorios/bi/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-134 | Relatórios | Vendas Consolidadas | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-135 | Relatórios | Análise por Produto | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-136 | Relatórios | Vendas por Marca & Linha | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-137 | Relatórios | Orçamentos & Conversão | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-138 | Relatórios | Balcão PDV & Cupons | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-139 | Relatórios | Comissões de Vendedores | `/relatorios/comercial` | `app/(app)/relatorios/comercial/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-140 | Relatórios | Base de Clientes & RFM | `/relatorios/clientes` | `app/(app)/relatorios/clientes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-141 | Relatórios | CLV & Retenção (Cohorts) | `/relatorios/clientes` | `app/(app)/relatorios/clientes/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-142 | Relatórios | Inativos & Recuperação | `/relatorios/clientes` | `app/(app)/relatorios/clientes/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-143 | Relatórios | Convênios & Parcerias | `/relatorios/clientes` | `app/(app)/relatorios/clientes/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-144 | Relatórios | Posição & Disponibilidade | `/relatorios/estoque` | `app/(app)/relatorios/estoque/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-145 | Relatórios | Giro, Cobertura & Curva ABC | `/relatorios/estoque` | `app/(app)/relatorios/estoque/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-146 | Relatórios | Kardex & Movimentações | `/relatorios/estoque` | `app/(app)/relatorios/estoque/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-147 | Relatórios | Compras & Fornecedores | `/relatorios/estoque` | `app/(app)/relatorios/estoque/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-148 | Relatórios | Inventário & Acuracidade | `/relatorios/estoque` | `app/(app)/relatorios/estoque/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-149 | Relatórios | Painel de Ordens de Serviço | `/relatorios/laboratorio` | `app/(app)/relatorios/laboratorio/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-150 | Relatórios | SLA de Montagem & Lab | `/relatorios/laboratorio?tab=sla` | `app/(app)/relatorios/laboratorio/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-151 | Relatórios | Retrabalhos & Inspeção | `/relatorios/laboratorio?tab=retrabalho` | `app/(app)/relatorios/laboratorio/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-152 | Relatórios | Volume por Índice & Tratamento | `/relatorios/laboratorio?tab=mix-optico` | `app/(app)/relatorios/laboratorio/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-153 | Relatórios | Painel Financeiro Geral | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-154 | Relatórios | Contas a Receber & Aging | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-155 | Relatórios | Contas a Pagar & Compromissos | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-156 | Relatórios | Fluxo de Caixa (Real x Proj) | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-157 | Relatórios | DRE Gerencial por Filial | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-158 | Relatórios | Conciliação & Auditoria Caixa | `/relatorios/financeiro` | `app/(app)/relatorios/financeiro/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-159 | Relatórios | Auditoria & Timeline | `/relatorios/governanca?tab=auditoria` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-160 | Relatórios | Permissões Enterprise | `/relatorios/governanca?tab=permissoes` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-161 | Relatórios | Qualidade do Catálogo | `/relatorios/governanca?tab=catalogo` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-162 | Relatórios | Qualidade de Dados | `/relatorios/governanca?tab=dados` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-163 | Relatórios | Integridade Técnica & OCC | `/relatorios/governanca?tab=integridade` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-164 | Relatórios | Radar de Exceções | `/relatorios/governanca?tab=excecoes` | `app/(app)/relatorios/governanca/page.tsx` | Aba Compartilhada / Alias | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-165 | E-commerce | Catálogo | `/ecommerce/catalogo` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-166 | E-commerce | Produtos publicados | `/ecommerce/produtos-publicados` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-167 | E-commerce | Pedidos online | `/ecommerce/pedidos-online` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-168 | E-commerce | Estoque do site | `/ecommerce/estoque-site` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-169 | E-commerce | Sincronização ERP x Loja | `/ecommerce/sincronizacao` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-170 | E-commerce | Cupons | `/ecommerce/cupons` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-171 | E-commerce | Clientes online | `/ecommerce/clientes-online` | `N/A` | Fora de Escopo | Inexistente | Inexistente / Fora de Escopo | Inexistente | **0%** | **C — Não pronta (Fora de Escopo)** | Não aplicável (Fora de escopo) | Manter fora de escopo conforme governança do HBVisionX |
| HBVX-AUD-172 | Administração | Usuários & Acessos | `/administracao/usuarios-perfis` | `app/(app)/administracao/usuarios-perfis/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar aos comandos de segurança do UsersController |
| HBVX-AUD-173 | Administração | Grupos de Acesso | `/administracao/perfis` | `app/(app)/administracao/perfis/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **66%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar CRUD de perfis à tabela de grupos de acesso |
| HBVX-AUD-174 | Administração | Catálogo de Permissões | `/administracao/permissoes` | `app/(app)/administracao/permissoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Vincular catálogo de permissões aos tenants no banco |
| HBVX-AUD-175 | Administração | Auditoria de Segurança | `/administracao/auditoria` | `app/(app)/administracao/auditoria/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-176 | Administração | Políticas de Segurança | `/administracao/politicas-seguranca` | `app/(app)/administracao/politicas-seguranca/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-177 | Administração | Sessões Ativas | `/administracao/sessoes` | `app/(app)/administracao/sessoes/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-178 | Administração | Logs do Sistema | `/administracao/logs` | `app/(app)/administracao/logs/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar endpoint administrativo de logs do ASP.NET Core |
| HBVX-AUD-179 | Administração | Configurações Gerais | `/administracao/configuracoes` | `app/(app)/administracao/configuracoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar configurações gerais à tabela do tenant |
| HBVX-AUD-180 | Administração | Integrações | `/administracao/integracoes` | `app/(app)/administracao/integracoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar endpoint /api/integrations/health |
| HBVX-AUD-181 | Administração | Webhooks | `/administracao/webhooks` | `app/(app)/administracao/webhooks/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar mensageria assíncrona para disparo de webhooks |
| HBVX-AUD-182 | Administração | API Keys | `/administracao/api-keys` | `app/(app)/administracao/api-keys/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar middleware de autenticação via API Key |
| HBVX-AUD-183 | Administração | Backup & Exportação | `/administracao/backup` | `app/(app)/administracao/backup/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Criar worker de exportação com link de expiração rápida |
| HBVX-AUD-184 | Administração | Migrações | `/administracao/migracoes` | `app/(app)/administracao/migracoes/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **61%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Prover visualização auditada do histórico de schema |
| HBVX-AUD-185 | Administração | Monitoramento | `/administracao/monitoramento` | `app/(app)/administracao/monitoramento/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar aos endpoints de métricas de infraestrutura |
| HBVX-AUD-186 | Configurações | Visão geral | `/settings` | `app/(app)/settings/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-187 | Configurações | Empresa | `/settings/company` | `app/(app)/settings/company/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-188 | Configurações | Filiais | `/settings/branches` | `app/(app)/settings/branches/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-189 | Configurações | Fiscal | `/settings/fiscal` | `app/(app)/settings/fiscal/page.tsx` | Página Física Direta | Criado | INTEGRADO | DADOS REAIS PERSISTIDOS | **91%** | **A — Pronta tecnicamente** | Pendente (Staging/UAT) | Homologação manual de regras de negócio em ambiente de Staging |
| HBVX-AUD-190 | Configurações | PDV | `/settings/pdv` | `app/(app)/settings/pdv/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir configurações de PDV locais por terminal |
| HBVX-AUD-191 | Configurações | Caixa | `/settings/cash` | `app/(app)/settings/cash/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Vincular regras de tolerância ao fechamento de caixa cego |
| HBVX-AUD-192 | Configurações | Impressão | `/settings/printing` | `app/(app)/settings/printing/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **51%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar agente local de impressão ou comandos ZPL/EPL |
| HBVX-AUD-193 | Configurações | Estoque | `/settings/stock` | `app/(app)/settings/stock/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Persistir políticas de estoque e conectar à ordem de compra |
| HBVX-AUD-194 | Configurações | Vendas | `/settings/sales` | `app/(app)/settings/sales/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Vincular limites de desconto à validação do checkout |
| HBVX-AUD-195 | Configurações | Financeiro | `/settings/finance` | `app/(app)/settings/finance/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Aplicar cálculo de encargos nos handlers de recebíveis |
| HBVX-AUD-196 | Configurações | Usuários e permissões | `/settings/users-permissions` | `app/(app)/settings/users-permissions/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Conectar políticas de senha e timeout à configuração JWT |
| HBVX-AUD-197 | Configurações | Integrações | `/settings/integrations` | `app/(app)/settings/integrations/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Integrar serviço de proteção de dados (Data Protection API) |
| HBVX-AUD-198 | Configurações | Auditoria | `/settings/audit` | `app/(app)/settings/audit/page.tsx` | Página Física Direta | Criado (Interface desenvolvida) | ESTATICO / LOCAL | ESTATICO / LOCAL | **56%** | **B — Parcialmente pronta** | Pendente (Após conclusão da integração) | Implementar política de retenção programada para auditoria |
| HBVX-AUD-199 | Ajuda | Base de conhecimento | `/ajuda/base-conhecimento` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-200 | Ajuda | Tutoriais | `/ajuda/tutoriais` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-201 | Ajuda | Suporte | `/ajuda/suporte` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-202 | Ajuda | Sobre o sistema | `/ajuda/sobre` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |
| HBVX-AUD-203 | Ajuda | Versão | `/ajuda/versao` | `N/A (comingSoon)` | Coming Soon | Inexistente (Coming Soon) | Inexistente | Inexistente | **0%** | **C — Não pronta (Coming Soon)** | Não aplicável (Coming Soon) | Avaliar inclusão em roadmap futuro após estabilização do core da ótica |

---

## 5. Relações Nominais Separadas (Correspondência Estrita com os 203 IDs)

### 5.1. Relação 1 — Todas as 124 Telas Prontas Tecnicamente (Classe A)

#### Módulo: Dashboard
- **[HBVX-AUD-001] Visão geral** — Rota Canônica: `/dashboard` (Página Física Direta) | Completude: **100%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-002] Indicadores** — Rota Canônica: `/dashboard/indicadores` (Página Física Direta) | Completude: **100%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-003] Agenda do dia** — Rota Canônica: `/dashboard/agenda` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-004] Pedidos pendentes** — Rota Canônica: `/dashboard/pedidos-pendentes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-006] Resumo financeiro** — Rota Canônica: `/dashboard/resumo-financeiro` (Página Física Direta) | Completude: **100%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Cadastros
- **[HBVX-AUD-007] Clientes** — Rota Canônica: `/cadastros/clientes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-008] Convênios** — Rota Canônica: `/cadastros/clientes/convenios` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-011] Grupos de clientes** — Rota Canônica: `/cadastros/clientes/grupos-clientes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-012] Tags** — Rota Canônica: `/cadastros/clientes/tags` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-013] Origens** — Rota Canônica: `/cadastros/clientes/origens` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-014] Profissões** — Rota Canônica: `/cadastros/clientes/profissoes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-015] Condições de pagamento** — Rota Canônica: `/cadastros/clientes/condicoes-pagamento` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-016] Tabelas de desconto** — Rota Canônica: `/cadastros/clientes/tabelas-desconto` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-017] Limites de crédito** — Rota Canônica: `/cadastros/clientes/limites-credito` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-018] Aniversariantes** — Rota Canônica: `/cadastros/clientes/aniversariantes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-019] LGPD** — Rota Canônica: `/cadastros/clientes/lgpd` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-020] Bloqueios** — Rota Canônica: `/cadastros/clientes/bloqueios` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-021] Fornecedores** — Rota Canônica: `/cadastros/fornecedores` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-022] Médicos** — Rota Canônica: `/cadastros/medicos` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-023] Laboratórios** — Rota Canônica: `/cadastros/laboratorios` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-025] Cargos** — Rota Canônica: `/cadastros/cargos` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-026] Empresas** — Rota Canônica: `/cadastros/empresas` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-027] Filiais** — Rota Canônica: `/cadastros/filiais` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-028] Produtos** — Rota Canônica: `/cadastros/produtos` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-030] Marcas & Modelos** — Rota Canônica: `/cadastros/marcas` (Página Física Direta) | Completude: **100%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-034] Tabela de desconto** — Rota Canônica: `/cadastros/clientes/tabelas-desconto` (Aba Compartilhada / Alias) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-035] Tabelas de preço** — Rota Canônica: `/cadastros/tabelas-preco` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Comercial
- **[HBVX-AUD-038] Todas as OS** — Rota Canônica: `/comercial/ordens-servico` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-039] Montagem & Laboratório** — Rota Canônica: `/comercial/montagem` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-040] Modo TV** — Rota Canônica: `/comercial/montagem/tv` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-042] Orçamentos** — Rota Canônica: `/comercial/orcamentos` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-043] Gestão de Caixa** — Rota Canônica: `/financeiro/caixa` (Aba Compartilhada / Alias) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-044] Manutenção de vendas** — Rota Canônica: `/comercial/vendas/manutencao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-045] Relatórios de vendas** — Rota Canônica: `/relatorios/comercial` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-046] Vendas por período** — Rota Canônica: `/relatorios/comercial?filtro=periodo` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-047] Vendas por clientes** — Rota Canônica: `/relatorios/comercial?filtro=cliente` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-048] Vendas por vendedor** — Rota Canônica: `/relatorios/comercial?filtro=vendedor` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-049] Trocas e devoluções** — Rota Canônica: `/comercial/trocas-devolucoes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-050] Comissões** — Rota Canônica: `/comercial/comissoes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-051] Metas de vendedores** — Rota Canônica: `/comercial/metas` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-052] Convênios** — Rota Canônica: `/comercial/convenios` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-053] Vale presente** — Rota Canônica: `/comercial/vale-presente` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-054] CLV & Fidelização** — Rota Canônica: `/crm/clv-fidelizacao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-055] Pricing & Margem** — Rota Canônica: `/comercial/pricing` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Ordens e Laboratório
- **[HBVX-AUD-063] Ordens de serviço** — Rota Canônica: `/comercial/ordens-servico` (Rota Redirecionada Canônica) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-068] Fila de montagem** — Rota Canônica: `/comercial/montagem` (Rota Redirecionada Canônica) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Estoque
- **[HBVX-AUD-072] Estoque geral** — Rota Canônica: `/estoque/geral` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-073] Estoque por filial** — Rota Canônica: `/estoque/por-filial` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-074] Movimentações** — Rota Canônica: `/estoque/movimentacoes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-075] Ajustes** — Rota Canônica: `/estoque/ajustes` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-076] Transferências** — Rota Canônica: `/estoque/transferencias` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-077] Reservas** — Rota Canônica: `/estoque/reservas` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-079] Condicional** — Rota Canônica: `/estoque/condicional` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-080] Consignação** — Rota Canônica: `/estoque/consignacao` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-081] Estoque mínimo** — Rota Canônica: `/estoque/minimo` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-082] Produtos parados** — Rota Canônica: `/estoque/parados` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-083] Giro de estoque** — Rota Canônica: `/estoque/giro` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-084] Alertas** — Rota Canônica: `/estoque/alertas` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Compras
- **[HBVX-AUD-086] Pedido de compra** — Rota Canônica: `/compras/pedidos-compra` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-087] Entrada de mercadorias** — Rota Canônica: `/compras/recebimentos` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-088] Importação XML** — Rota Canônica: `/compras/importacao-xml` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-089] Conferência de nota** — Rota Canônica: `/compras/conferencias` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Financeiro
- **[HBVX-AUD-092] Caixa** — Rota Canônica: `/financeiro/caixa` (Página Física Direta) | Completude: **95%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-093] Mensalidades** — Rota Canônica: `/financeiro/mensalidades` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-094] Contas a receber** — Rota Canônica: `/financeiro/contas-receber` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-095] Manutenção** — Rota Canônica: `/financeiro/contas-receber/manutencao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-096] Relatórios** — Rota Canônica: `/relatorios/financeiro?aba=receber` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-097] Contas a pagar** — Rota Canônica: `/financeiro/contas-pagar` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-098] Manutenção** — Rota Canônica: `/financeiro/contas-pagar/manutencao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-099] Relatórios** — Rota Canônica: `/relatorios/financeiro?aba=pagar` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-100] Fluxo de caixa** — Rota Canônica: `/financeiro/fluxo-caixa` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-103] Conciliação bancária** — Rota Canônica: `/financeiro/conciliacao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-104] DRE simplificado** — Rota Canônica: `/financeiro/dre` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-105] Orçamento (Budget vs Actual)** — Rota Canônica: `/financeiro/orcamento` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-106] Forecast & Cenários** — Rota Canônica: `/financeiro/forecast` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-107] Tesouraria & Liquidez** — Rota Canônica: `/financeiro/tesouraria` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-108] Cobrança & Recuperação** — Rota Canônica: `/financeiro/cobranca` (Página Física Direta) | Completude: **96%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Fiscal
- **[HBVX-AUD-109] Configuração fiscal** — Rota Canônica: `/settings/fiscal` (Rota Redirecionada Canônica) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-119] XML emitidos** — Rota Canônica: `/fiscal/documentos?tipo=emitidos` (Rota Redirecionada Canônica) | Completude: **85%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: CRM / Pós-venda
- **[HBVX-AUD-122] Carteira de clientes** — Rota Canônica: `/crm/carteira-clientes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-123] Histórico do cliente** — Rota Canônica: `/crm/historico-cliente` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-126] Aniversariantes** — Rota Canônica: `/crm/aniversariantes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-130] Pesquisa de satisfação** — Rota Canônica: `/crm/pesquisa-satisfacao` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Relatórios
- **[HBVX-AUD-131] Visão Executiva & BI** — Rota Canônica: `/relatorios/bi` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-132] Comparativo de Filiais** — Rota Canônica: `/relatorios/bi?tab=filiais` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-133] Metas & Performance** — Rota Canônica: `/relatorios/bi?tab=metas` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-134] Vendas Consolidadas** — Rota Canônica: `/relatorios/comercial` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-135] Análise por Produto** — Rota Canônica: `/relatorios/comercial` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-136] Vendas por Marca & Linha** — Rota Canônica: `/relatorios/comercial` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-137] Orçamentos & Conversão** — Rota Canônica: `/relatorios/comercial` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-138] Balcão PDV & Cupons** — Rota Canônica: `/relatorios/comercial` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-139] Comissões de Vendedores** — Rota Canônica: `/relatorios/comercial` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-140] Base de Clientes & RFM** — Rota Canônica: `/relatorios/clientes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-141] CLV & Retenção (Cohorts)** — Rota Canônica: `/relatorios/clientes` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-142] Inativos & Recuperação** — Rota Canônica: `/relatorios/clientes` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-143] Convênios & Parcerias** — Rota Canônica: `/relatorios/clientes` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-144] Posição & Disponibilidade** — Rota Canônica: `/relatorios/estoque` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-145] Giro, Cobertura & Curva ABC** — Rota Canônica: `/relatorios/estoque` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-146] Kardex & Movimentações** — Rota Canônica: `/relatorios/estoque` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-147] Compras & Fornecedores** — Rota Canônica: `/relatorios/estoque` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-148] Inventário & Acuracidade** — Rota Canônica: `/relatorios/estoque` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-149] Painel de Ordens de Serviço** — Rota Canônica: `/relatorios/laboratorio` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-150] SLA de Montagem & Lab** — Rota Canônica: `/relatorios/laboratorio?tab=sla` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-151] Retrabalhos & Inspeção** — Rota Canônica: `/relatorios/laboratorio?tab=retrabalho` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-152] Volume por Índice & Tratamento** — Rota Canônica: `/relatorios/laboratorio?tab=mix-optico` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-153] Painel Financeiro Geral** — Rota Canônica: `/relatorios/financeiro` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-154] Contas a Receber & Aging** — Rota Canônica: `/relatorios/financeiro` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-155] Contas a Pagar & Compromissos** — Rota Canônica: `/relatorios/financeiro` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-156] Fluxo de Caixa (Real x Proj)** — Rota Canônica: `/relatorios/financeiro` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-157] DRE Gerencial por Filial** — Rota Canônica: `/relatorios/financeiro` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-158] Conciliação & Auditoria Caixa** — Rota Canônica: `/relatorios/financeiro` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-159] Auditoria & Timeline** — Rota Canônica: `/relatorios/governanca?tab=auditoria` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-160] Permissões Enterprise** — Rota Canônica: `/relatorios/governanca?tab=permissoes` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-161] Qualidade do Catálogo** — Rota Canônica: `/relatorios/governanca?tab=catalogo` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-162] Qualidade de Dados** — Rota Canônica: `/relatorios/governanca?tab=dados` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-163] Integridade Técnica & OCC** — Rota Canônica: `/relatorios/governanca?tab=integridade` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-164] Radar de Exceções** — Rota Canônica: `/relatorios/governanca?tab=excecoes` (Aba Compartilhada / Alias) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Administração
- **[HBVX-AUD-175] Auditoria de Segurança** — Rota Canônica: `/administracao/auditoria` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-176] Políticas de Segurança** — Rota Canônica: `/administracao/politicas-seguranca` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-177] Sessões Ativas** — Rota Canônica: `/administracao/sessoes` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

#### Módulo: Configurações
- **[HBVX-AUD-186] Visão geral** — Rota Canônica: `/settings` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-187] Empresa** — Rota Canônica: `/settings/company` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-188] Filiais** — Rota Canônica: `/settings/branches` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)
- **[HBVX-AUD-189] Fiscal** — Rota Canônica: `/settings/fiscal` (Página Física Direta) | Completude: **91%** | QA Manual: Pendente (Staging/UAT)

### 5.2. Relação 2 — Todas as 45 Telas Parcialmente Prontas (Classe B)

#### Módulo: Dashboard
- **[HBVX-AUD-005] Alertas** — Rota Canônica: `/dashboard/alertas` | Completude: **61%** | *Lacuna:* Polling/WebSockets de alertas em tempo real e persistência de dismiss por usuário/filial | *Ação:* Conectar endpoint de notificações com persistência

#### Módulo: Cadastros
- **[HBVX-AUD-024] Usuários** — Rota Canônica: `/cadastros/usuarios` | Completude: **61%** | *Lacuna:* Integração ao UsersController para criação/edição e vínculos de filiais | *Ação:* Conectar ao endpoint /api/cadastros/usuarios
- **[HBVX-AUD-029] Taxonomia Comercial** — Rota Canônica: `/cadastros/taxonomia` | Completude: **70%** | *Lacuna:* Persistência no PostgreSQL da árvore de categorias e departamentos ópticos | *Ação:* Implementar CRUD relacional de taxonomia
- **[HBVX-AUD-031] Coleções** — Rota Canônica: `/cadastros/colecoes` | Completude: **70%** | *Lacuna:* Associação transacional direta entre coleções e produtos/SKUs | *Ação:* Persistir coleções vinculadas ao catálogo
- **[HBVX-AUD-032] Atributos Ópticos** — Rota Canônica: `/cadastros/atributos-opticos` | Completude: **70%** | *Lacuna:* Tabela de compatibilidade de tratamentos (antirreflexo, blue cut) por tipo de lente | *Ação:* Persistir regras de tratamentos no banco relacional
- **[HBVX-AUD-033] Catálogo de Lentes** — Rota Canônica: `/cadastros/catalogo-lentes` | Completude: **70%** | *Lacuna:* Importação e persistência de especificações de blocos de fabricantes de lentes | *Ação:* Estruturar catálogo técnico de blocos oftálmicos

#### Módulo: Comercial
- **[HBVX-AUD-037] Balcão (Atendimento)** — Rota Canônica: `/pdv/balcao` | Completude: **55%** | *Lacuna:* Persistência de rascunhos de orçamentos de balcão sem perda de estado | *Ação:* Conectar rascunho de balcão à API de ordens de serviço
- **[HBVX-AUD-041] PDV (Caixa / NFC-e)** — Rota Canônica: `/pdv/nfce` | Completude: **60%** | *Lacuna:* Conector TEF físico e contingência offline da emissão de NFC-e | *Ação:* Homologar integração TEF e impressão térmica ESC/POS

#### Módulo: Ordens e Laboratório
- **[HBVX-AUD-067] Status de produção** — Rota Canônica: `/laboratorio/fila-producao` | Completude: **61%** | *Lacuna:* Conexão dos cards kanban de laboratório à API MediatR de ordens | *Ação:* Conectar kanban de produção aos status reais de laboratório
- **[HBVX-AUD-070] Conferência** — Rota Canônica: `/laboratorio/conferencia-tecnica` | Completude: **61%** | *Lacuna:* Persistência no banco do laudo de conferência de dioptrias conferidas vs receita | *Ação:* Persistir checklist de inspeção técnica de lentes

#### Módulo: Estoque
- **[HBVX-AUD-078] Inventário** — Rota Canônica: `/estoque/inventario` | Completude: **61%** | *Lacuna:* Rotina de fechamento contábil de balanço e lançamento de perdas/sobras | *Ação:* Implementar apuração e travamento de estoque durante inventário
- **[HBVX-AUD-085] Auditoria** — Rota Canônica: `/estoque/auditoria` | Completude: **61%** | *Lacuna:* Cruzamento automático de divergências físicas com logs de StockMovements | *Ação:* Conectar auditoria de estoque ao razão de movimentações

#### Módulo: Compras
- **[HBVX-AUD-090] Devolução ao fornecedor** — Rota Canônica: `/compras/devolucoes` | Completude: **61%** | *Lacuna:* Geração de NF-e de devolução (modelo 55) integrada à baixa de estoque | *Ação:* Integrar emissão fiscal de devolução ao fornecedor
- **[HBVX-AUD-091] Histórico de compras** — Rota Canônica: `/compras/historico-precos` | Completude: **61%** | *Lacuna:* Alimentação automatizada de histórico de preços via XMLs de compras faturados | *Ação:* Conectar histórico de custos médios às notas de entrada

#### Módulo: Financeiro
- **[HBVX-AUD-101] Plano de contas** — Rota Canônica: `/financeiro/plano-contas` | Completude: **61%** | *Lacuna:* Configuração dinâmica de contas sintéticas/analíticas com validação de máscaras | *Ação:* Implementar CRUD completo de plano de contas
- **[HBVX-AUD-102] Centro de custos** — Rota Canônica: `/financeiro/centro-custos` | Completude: **61%** | *Lacuna:* Vínculo obrigatório de centros de custo nos lançamentos de contas a pagar | *Ação:* Exigir centro de custo no registro de despesas

#### Módulo: Fiscal
- **[HBVX-AUD-113] Regras tributárias** — Rota Canônica: `/settings/fiscal/tax` | Completude: **55%** | *Lacuna:* Motor dinâmico de regras tributárias por NCM e UF (atualmente em modo read-only) | *Ação:* Habilitar edição e cálculo automático de ICMS/PIS/COFINS
- **[HBVX-AUD-114] NFC-e** — Rota Canônica: `/settings/fiscal/nfce` | Completude: **55%** | *Lacuna:* Teste síncrono de comunicação com webservice SEFAZ estadual (modo read-only) | *Ação:* Habilitar configuração de ambiente e validação de token CSC
- **[HBVX-AUD-115] NF-e** — Rota Canônica: `/settings/fiscal/nfe` | Completude: **55%** | *Lacuna:* Parametrização de cancelamentos e cartas de correção SEFAZ (modo read-only) | *Ação:* Persistir parâmetros operacionais de emissão de NF-e
- **[HBVX-AUD-121] Certificado digital** — Rota Canônica: `/settings/fiscal/certificate` | Completude: **55%** | *Lacuna:* Armazenamento em cofre seguro e checagem de expiração de certificado digital A1 | *Ação:* Conectar serviço seguro de leitura de validade de certificado

#### Módulo: CRM / Pós-venda
- **[HBVX-AUD-124] Campanhas** — Rota Canônica: `/crm/campanhas` | Completude: **61%** | *Lacuna:* Integração com disparador oficial de mensagens (WhatsApp API / Z-API) | *Ação:* Conectar gateway de mensageria para disparo em lote
- **[HBVX-AUD-125] Lembretes de retorno** — Rota Canônica: `/crm/lembretes-retorno` | Completude: **61%** | *Lacuna:* Fila de disparos de clientes com receitas vencendo em 30/60/90 dias | *Ação:* Persistir histórico de abordagem e agendamentos
- **[HBVX-AUD-127] Fidelidade** — Rota Canônica: `/crm/fidelidade` | Completude: **61%** | *Lacuna:* Crédito automático de pontos no SaleCompletionService e débito no checkout | *Ação:* Conectar pontuação de fidelidade ao checkout de vendas
- **[HBVX-AUD-128] Indicações** — Rota Canônica: `/crm/indicacoes` | Completude: **61%** | *Lacuna:* Validação de cupom de indicação vinculado ao CPF do indicador no PDV | *Ação:* Integrar validação de vouchers de indicação no checkout
- **[HBVX-AUD-129] Pós-venda** — Rota Canônica: `/crm/pos-venda` | Completude: **61%** | *Lacuna:* Disparo de link de pesquisa NPS por WhatsApp e persistência de respostas | *Ação:* Persistir notas de satisfação vinculadas à OS entregue

#### Módulo: Administração
- **[HBVX-AUD-172] Usuários & Acessos** — Rota Canônica: `/administracao/usuarios-perfis` | Completude: **61%** | *Lacuna:* Troca de senha obrigatória no primeiro acesso e suporte a MFA corporativo | *Ação:* Conectar aos comandos de segurança do UsersController
- **[HBVX-AUD-173] Grupos de Acesso** — Rota Canônica: `/administracao/perfis` | Completude: **66%** | *Lacuna:* Persistência no banco relacional da matriz de claims por perfil | *Ação:* Integrar CRUD de perfis à tabela de grupos de acesso
- **[HBVX-AUD-174] Catálogo de Permissões** — Rota Canônica: `/administracao/permissoes` | Completude: **61%** | *Lacuna:* Habilitação e desabilitação personalizada de claims por filial/tenant | *Ação:* Vincular catálogo de permissões aos tenants no banco
- **[HBVX-AUD-178] Logs do Sistema** — Rota Canônica: `/administracao/logs` | Completude: **51%** | *Lacuna:* Conexão direta com coletor Serilog / Seq / Elasticsearch em produção | *Ação:* Conectar endpoint administrativo de logs do ASP.NET Core
- **[HBVX-AUD-179] Configurações Gerais** — Rota Canônica: `/administracao/configuracoes` | Completude: **51%** | *Lacuna:* Persistência na tabela TenantSettings com cache redis e propagação em tempo real | *Ação:* Integrar configurações gerais à tabela do tenant
- **[HBVX-AUD-180] Integrações** — Rota Canônica: `/administracao/integracoes` | Completude: **51%** | *Lacuna:* Healthcheck dinâmico em tempo real de cada serviço externo integrado | *Ação:* Implementar endpoint /api/integrations/health
- **[HBVX-AUD-181] Webhooks** — Rota Canônica: `/administracao/webhooks` | Completude: **51%** | *Lacuna:* Fila de reentrega assíncrona (Retry Pattern) com backoff exponencial | *Ação:* Integrar mensageria assíncrona para disparo de webhooks
- **[HBVX-AUD-182] API Keys** — Rota Canônica: `/administracao/api-keys` | Completude: **51%** | *Lacuna:* Armazenamento de hash criptográfico seguro de API Keys e rate limiting | *Ação:* Implementar middleware de autenticação via API Key
- **[HBVX-AUD-183] Backup & Exportação** — Rota Canônica: `/administracao/backup` | Completude: **51%** | *Lacuna:* Execução assíncrona de rotina pg_dump com upload para storage seguro S3 | *Ação:* Criar worker de exportação com link de expiração rápida
- **[HBVX-AUD-184] Migrações** — Rota Canônica: `/administracao/migracoes` | Completude: **61%** | *Lacuna:* Visualização somente-leitura dos commits de migração aplicados via EF Core | *Ação:* Prover visualização auditada do histórico de schema
- **[HBVX-AUD-185] Monitoramento** — Rota Canônica: `/administracao/monitoramento` | Completude: **51%** | *Lacuna:* Conexão com métricas Prometheus / OpenTelemetry reais do backend | *Ação:* Conectar aos endpoints de métricas de infraestrutura

#### Módulo: Configurações
- **[HBVX-AUD-190] PDV** — Rota Canônica: `/settings/pdv` | Completude: **51%** | *Lacuna:* Gravação persistente de parâmetros de comportamento do checkout por máquina | *Ação:* Persistir configurações de PDV locais por terminal
- **[HBVX-AUD-191] Caixa** — Rota Canônica: `/settings/cash` | Completude: **51%** | *Lacuna:* Aplicação das travas no CashController durante o fechamento de turno | *Ação:* Vincular regras de tolerância ao fechamento de caixa cego
- **[HBVX-AUD-192] Impressão** — Rota Canônica: `/settings/printing` | Completude: **51%** | *Lacuna:* Comunicação direta com spooler local de impressão (QZ Tray / agente local) | *Ação:* Integrar agente local de impressão ou comandos ZPL/EPL
- **[HBVX-AUD-193] Estoque** — Rota Canônica: `/settings/stock` | Completude: **56%** | *Lacuna:* Disparo de ordem de compra automática ao atingir ponto de pedido mínimo | *Ação:* Persistir políticas de estoque e conectar à ordem de compra
- **[HBVX-AUD-194] Vendas** — Rota Canônica: `/settings/sales` | Completude: **56%** | *Lacuna:* Consumo dinâmico dos limites de desconto no SalesController durante a venda | *Ação:* Vincular limites de desconto à validação do checkout
- **[HBVX-AUD-195] Financeiro** — Rota Canônica: `/settings/finance` | Completude: **56%** | *Lacuna:* Cálculo automatizado de juros de mora e multa no Contas a Receber | *Ação:* Aplicar cálculo de encargos nos handlers de recebíveis
- **[HBVX-AUD-196] Usuários e permissões** — Rota Canônica: `/settings/users-permissions` | Completude: **56%** | *Lacuna:* Enforcement no middleware Identity dos parâmetros de expiração de sessão | *Ação:* Conectar políticas de senha e timeout à configuração JWT
- **[HBVX-AUD-197] Integrações** — Rota Canônica: `/settings/integrations` | Completude: **56%** | *Lacuna:* Armazenamento de credenciais de integração com criptografia AES-256 no banco | *Ação:* Integrar serviço de proteção de dados (Data Protection API)
- **[HBVX-AUD-198] Auditoria** — Rota Canônica: `/settings/audit` | Completude: **56%** | *Lacuna:* Job cron de expurgo de logs antigos em conformidade com retenção LGPD | *Ação:* Implementar política de retenção programada para auditoria

### 5.3. Relação 3 — Todas as 27 Telas Não Prontas / Coming Soon (Classe C)

#### Módulo: Cadastros
- **[HBVX-AUD-009] Empresas conveniadas** — Rota Original: `N/A` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-010] Dependentes** — Rota Original: `N/A` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-036] Serviços** — Rota Original: `/cadastros/servicos` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável

#### Módulo: Óptica
- **[HBVX-AUD-056] Receitas oftalmológicas** — Rota Original: `/optica/receitas` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-057] Histórico de receitas** — Rota Original: `/optica/historico-receitas` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-058] Medidas do cliente** — Rota Original: `/optica/medidas-cliente` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-059] Simulação de lentes** — Rota Original: `/optica/simulacao-lentes` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-060] Adaptação de lentes** — Rota Original: `/optica/adaptacao-lentes` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-061] Garantias** — Rota Original: `/optica/garantias` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-062] Retornos** — Rota Original: `/optica/retornos` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável

#### Módulo: Ordens e Laboratório
- **[HBVX-AUD-064] Itens da ordem** — Rota Original: `/ordens-laboratorio/itens-ordem` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-065] Pedidos ao laboratório** — Rota Original: `/ordens-laboratorio/pedidos-laboratorio` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-066] Acompanhamento do laboratório** — Rota Original: `/ordens-laboratorio/acompanhamento` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-069] Remessas** — Rota Original: `/ordens-laboratorio/remessas` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-071] Entregas** — Rota Original: `/ordens-laboratorio/entregas` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável

#### Módulo: Fiscal
- **[HBVX-AUD-110] Natureza de operação** — Rota Original: `/fiscal/natureza-operacao` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-111] CFOP** — Rota Original: `/fiscal/cfop` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-112] NCM** — Rota Original: `/fiscal/ncm` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-116] Cancelamentos** — Rota Original: `/fiscal/cancelamentos` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-117] Carta de correção** — Rota Original: `/fiscal/carta-correcao` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-118] Inutilização** — Rota Original: `/fiscal/inutilizacao` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-120] XML recebidos** — Rota Original: `/fiscal/xml-recebidos` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável

#### Módulo: Ajuda
- **[HBVX-AUD-199] Base de conhecimento** — Rota Original: `/ajuda/base-conhecimento` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-200] Tutoriais** — Rota Original: `/ajuda/tutoriais` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-201] Suporte** — Rota Original: `/ajuda/suporte` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-202] Sobre o sistema** — Rota Original: `/ajuda/sobre` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável
- **[HBVX-AUD-203] Versão** — Rota Original: `/ajuda/versao` | *Status:* Graceful degradation institucional (`comingSoon: true`) | QA: Não aplicável

### 5.4. Relação 4 — Itens Fora do Escopo Atual (7 Telas de E-commerce)
- **[HBVX-AUD-165] Catálogo** — Rota Original: `/ecommerce/catalogo` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-166] Produtos publicados** — Rota Original: `/ecommerce/produtos-publicados` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-167] Pedidos online** — Rota Original: `/ecommerce/pedidos-online` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-168] Estoque do site** — Rota Original: `/ecommerce/estoque-site` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-169] Sincronização ERP x Loja** — Rota Original: `/ecommerce/sincronizacao` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-170] Cupons** — Rota Original: `/ecommerce/cupons` | Módulo: E-commerce (Canal B2C Digital desacoplado)
- **[HBVX-AUD-171] Clientes online** — Rota Original: `/ecommerce/clientes-online` | Módulo: E-commerce (Canal B2C Digital desacoplado)

---

## 6. Ordem Recomendada de Revisão e Acabamento Manual Tela a Tela

Com base no impacto para a operação de uma rede de óticas e nas dependências entre módulos, a sequência de intervenção manual prioritária é:

### Bloco 1: Cadastros Mestres e Catálogo Óptico (Fundação)
1. **[HBVX-AUD-024] Usuários:** Integrar ao `UsersController` com vínculos de filiais e operadores.
2. **[HBVX-AUD-029] Taxonomia Comercial:** Persistir departamentos, grupos e subgrupos ópticos no PostgreSQL.
3. **[HBVX-AUD-031] Coleções:** Conectar coleções de armações aos SKUs cadastrados.
4. **[HBVX-AUD-032] Atributos Ópticos:** Persistir compatibilidade de tratamentos (antirreflexo, blue UV) e materiais de lentes.
5. **[HBVX-AUD-033] Catálogo de Lentes:** Estruturar tabela mestre de fabricantes (Essilor, Zeiss, Hoya, etc.).

### Bloco 2: Frente de Loja, Atendimento e PDV (Operação Crítica)
6. **[HBVX-AUD-037] Balcão (Atendimento):** Persistir rascunhos de orçamentos para recuperação no checkout.
7. **[HBVX-AUD-041] PDV (Caixa / NFC-e):** Homologar contingência offline da NFC-e e integração com impressora ESC/POS.
8. **[HBVX-AUD-190] Configurações de PDV:** Gravar parâmetros de checkout por terminal de venda.
9. **[HBVX-AUD-191] Configurações de Caixa:** Conectar limites de sangria e tolerância de quebra ao `CashController`.

### Bloco 3: Ordens de Serviço Ópticas e Laboratório (Core de Negócio)
10. **[HBVX-AUD-067] Status de Produção (Laboratório):** Conectar os cards kanban aos status da API MediatR de ordens.
11. **[HBVX-AUD-068] Fila de Montagem:** Integrar conclusão de montagem à baixa física de insumos.
12. **[HBVX-AUD-070] Conferência Técnica:** Persistir checklist de inspeção de dioptrias conferidas vs receita médica.

### Bloco 4: Estoque e Compras (Giro de Produtos)
13. **[HBVX-AUD-078] Inventário de Estoque:** Implementar rotina de fechamento contábil e ajuste de sobras/perdas.
14. **[HBVX-AUD-085] Auditoria de Estoque:** Conectar cruzamento de divergências aos logs de `StockMovements`.
15. **[HBVX-AUD-090] Devolução ao Fornecedor:** Integrar emissão de NF-e de devolução e baixa física de mercadoria.
16. **[HBVX-AUD-091] Histórico de Compras:** Vincular cotações aos XMLs de notas fiscais de entrada faturadas.

### Bloco 5: Financeiro e Controladoria
17. **[HBVX-AUD-101] Plano de Contas:** Implementar CRUD de contas sintéticas e analíticas com validação de máscaras.
18. **[HBVX-AUD-102] Centro de Custos:** Exigir centro de custos nos lançamentos de títulos a pagar.
19. **[HBVX-AUD-195] Configurações Financeiras:** Aplicar cálculo automático de juros e multas de mora nos recebíveis.

### Bloco 6: Parâmetros Fiscais e Tributação
20. **[HBVX-AUD-109 / 113 / 114 / 115] Configurações Fiscais:** Conectar regras tributárias dinâmicas (NCM/UF) à emissão SEFAZ.
21. **[HBVX-AUD-121] Certificado Digital:** Validar upload seguro de certificado A1 com alerta de expiração.

### Bloco 7: CRM, Fidelização e Pós-Venda
22. **[HBVX-AUD-125] Lembretes de Retorno:** Fila de clientes com receitas médicas vencendo em 30/60/90 dias.
23. **[HBVX-AUD-127] Programa de Fidelidade:** Conectar pontuação automática ao `SaleCompletionService`.
24. **[HBVX-AUD-124] Campanhas Promocionais:** Integrar gateway oficial de disparo via WhatsApp API.
25. **[HBVX-AUD-128] Indicações:** Validar cupons de indicação no checkout do PDV.
26. **[HBVX-AUD-129] Pós-Venda (NPS):** Persistir notas de satisfação vinculadas à ordem de serviço entregue.

### Bloco 8: Administração e Configurações Gerais
27. **[HBVX-AUD-172 / 173 / 174] Usuários e Perfis:** Matriz dinâmica de permissões por filial no banco relacional.
28. **[HBVX-AUD-178 a 185] Logs, Backups e Telemetria:** Conectar ferramentas de observabilidade e worker de backup.
29. **[HBVX-AUD-192 a 198] Demais Parâmetros:** Persistência de parâmetros locais por filial.
