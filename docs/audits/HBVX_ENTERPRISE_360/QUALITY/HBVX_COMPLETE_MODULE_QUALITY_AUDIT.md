# HB VISION X — RETIFICAÇÃO CONSOLIDADA DA AUDITORIA ENTERPRISE 360°
## Diagnóstico Real, Rastreabilidade de Evidências e Matriz dos 16 Módulos

**Data de Retificação:** 09/11/2026  
**Status do Projeto:** `COMMERCIAL_RELEASE = NO-GO PARA CLIENTES REAIS`  
**Branch Auditada:** `patch/gate10-enterprise-production-readiness`  
**Commit HEAD:** `2b17cba` | **Base Snapshot:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`  
**Auditoria Conduzida por:** Principal ERP Architect / PostgreSQL DBA / Staff Full-Stack / Enterprise QA Lead  

---

## SEÇÃO A — RESUMO EXECUTIVO RECONCILIADO

Esta retificação unifica a fonte da verdade de todos os 16 macro-módulos do **HB Vision X**, eliminando qualquer discrepância entre o resumo executivo, a matriz e o dashboard. Cada módulo pertence a **exatamente uma classificação principal**, sem dupla contagem de recursos internos.

### Distribuição Oficial de Maturidade (16 Módulos = 100%)

```
┌──────────────────────────────────────────┬───────┬────────────┐
│ Classificação Técnica Oficial            │ Qtd   │ Percentual │
├──────────────────────────────────────────┼───────┼────────────┤
│ READY_VERIFIED (Pronto no escopo testado)│   4   │   25,00%   │
│ PARTIAL (Núcleo ativo / Pendência loja)  │  10   │   62,50%   │
│ IMPLEMENTED_NOT_VERIFIED (Sem E2E real)  │   1   │    6,25%   │
│ BLOCKED (Bloqueio externo homologatório) │   1   │    6,25%   │
├──────────────────────────────────────────┼───────┼────────────┤
│ TOTAL DE MACRO-MÓDULOS                   │  16   │  100,00%   │
└──────────────────────────────────────────┴───────┴────────────┘
```

### Inventário Físico do Repositório (SHA `2b17cba`)
- **Páginas e Rotas Next.js 15:** 270 arquivos de página em `app/` (sendo 21 rotas públicas/auth e 249 rotas operacionais autenticadas em `app/(app)`).
- **Controllers ASP.NET Core (.NET 10):** 129 controllers em `backend/src/OticaSaas.Api/Controllers`.
- **Entidades de Domínio:** 332 classes mapeadas em `backend/src/OticaSaas.Domain/Entities`.
- **PostgreSQL 18.3:** 329 tabelas físicas, 2 views, 3.860 constraints, 17 triggers e 1.152 índices na base `hbvx_gate09_e2e`.
- **Banco Protegido `otica_dev`:** 100% intacto (321 tabelas e 4 views públicas preservadas sob preflight fail-closed).

---

## SEÇÃO B — MATRIZ GERAL DE QUALIDADE DOS 16 MÓDULOS

A pontuação técnica (0 a 100) é composta por 8 dimensões auditadas:
- **Backend & Regras (20 pts):** Validação de domínio, concorrência, idempotência e controllers.
- **Frontend & Telas (20 pts):** Conexão com API real, estados de loading/erro, ausência de mocks.
- **PostgreSQL (15 pts):** Constraints, foreign keys, tipos monetários e isolamento multi-tenant.
- **Integração E2E (15 pts):** Fluxo ponta a ponta comprovado entre telas, APIs e persistência.
- **Segurança & RBAC (10 pts):** PermissionKeys ativas no backend e frontend com política fail-closed.
- **Testes & Confiabilidade (10 pts):** Cobertura por testes xUnit (.NET 10), Vitest ou Playwright.
- **UX & Usabilidade (5 pts):** Adequação ao trabalho real de operadores de ótica.
- **Observabilidade (5 pts):** Auditoria de logs, CorrelationId e resiliência transacional.

| ID | Módulo | Backend (20) | Frontend (20) | Banco (15) | E2E (15) | Seg. (10) | Testes (10) | UX (5) | Obs. (5) | Nota Final | Classificação Oficial | Pendência Principal |
| :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **M01** | **Cadastros Gerais** | 19 | 18 | 15 | 14 | 10 | 9 | 4 | 4 | **93** | `READY_VERIFIED` | Nenhuma impeditiva; pequenos ajustes de máscaras |
| **M02** | **Catálogo & Produtos** | 19 | 18 | 15 | 14 | 10 | 9 | 4 | 4 | **93** | `READY_VERIFIED` | Nenhuma impeditiva; importação em massa futura |
| **M03** | **Comercial & Orçamentos**| 19 | 18 | 15 | 14 | 10 | 9 | 4 | 4 | **93** | `READY_VERIFIED` | Nenhuma impeditiva; alçadas por filial avançadas |
| **M04** | **PDV & Caixa Balcão** | 17 | 15 | 15 | 12 | 9 | 8 | 3 | 4 | **83** | `PARTIAL` | Fechamento cego expõe saldo esperado ao operador |
| **M05** | **Estoque & Kardex V3** | 18 | 15 | 15 | 13 | 10 | 8 | 3 | 4 | **86** | `PARTIAL` | Tela de inventário físico com leitura de código contínua |
| **M06** | **OS Óptica & Oficina** | 18 | 16 | 15 | 13 | 10 | 8 | 4 | 4 | **88** | `PARTIAL` | Template de impressão de envelope e via de bancada |
| **M07** | **Laboratório & Refações** | 17 | 15 | 14 | 12 | 9 | 8 | 3 | 3 | **81** | `PARTIAL` | Rastreio EDI com laboratórios industriais de terceiros |
| **M08** | **Financeiro da Ótica** | 18 | 15 | 15 | 12 | 10 | 8 | 3 | 4 | **85** | `PARTIAL` | Conciliação bancária automática CNAB/OFX em produção |
| **M09** | **CRM & Pós-Venda** | 14 | 12 | 14 | 6 | 8 | 5 | 3 | 3 | **65** | `IMPLEMENTED_NOT_VERIFIED` | Telas usam mocks; conector externo WhatsApp pendente |
| **M10** | **Control Plane SaaS** | 18 | 16 | 15 | 12 | 10 | 8 | 4 | 4 | **87** | `PARTIAL` | Rota `/transfer` é protótipo isolado sem serviço ativo |
| **M11** | **Billing SaaS Local** | 18 | 14 | 15 | 10 | 9 | 8 | 3 | 4 | **81** | `PARTIAL` | Credenciais da API Sandbox Asaas externa pendentes |
| **M12** | **Relatórios & DRE** | 16 | 14 | 14 | 8 | 9 | 6 | 3 | 3 | **73** | `PARTIAL` | ActiveReportsJS com React 19 precisa validação térmica |
| **M13** | **Segurança & RBAC** | 19 | 18 | 15 | 15 | 10 | 9 | 4 | 5 | **95** | `READY_VERIFIED` | Nenhuma impeditiva; manter fail-closed ativo |
| **M14** | **Compras & Entrada** | 16 | 12 | 14 | 8 | 8 | 6 | 3 | 3 | **70** | `PARTIAL` | Conexão do leitor XML NFe de fornecedor com estoque |
| **M15** | **Fiscal (NFC-e / NFe)** | 12 | 8 | 14 | 4 | 7 | 4 | 2 | 2 | **53** | `BLOCKED` | Homologação com SEFAZ / Certificado A1 pendente |
| **M16** | **Configurações & Filiais**| 16 | 14 | 15 | 10 | 9 | 7 | 3 | 3 | **77** | `PARTIAL` | Personalização de logotipos e cabeçalhos de cupom |

---

## SEÇÃO C — AVALIAÇÃO INDIVIDUAL DOS 16 MÓDULOS

### M01 — Cadastros Gerais (Clientes, Médicos, Fornecedores)
- **Escopo Previsto:** Gestão cadastral de pessoas físicas e jurídicas, validação de CPF/CNPJ, endereços, telefones, histórico de compras e prescrições médicas.
- **Implementado:** Formulários reativos com validação Zod; CRUD completo no backend; busca textual e por documento; isolamento estrito por `TenantId`.
- **Rotas Frontend:** `app/(app)/cadastros/clientes/page.tsx`, `app/(app)/cadastros/medicos/page.tsx`, `app/(app)/cadastros/fornecedores/page.tsx`.
- **Endpoints Backend:** `GET/POST /api/customers`, `GET/PUT /api/customers/{id}`, `GET/POST /api/doctors`, `GET/POST /api/prescriptions`.
- **Entidades e Banco:** `Customer`, `Doctor`, `CustomerPrescription`, `Supplier`. Mapeados nas tabelas `customers`, `doctors`, `customer_prescriptions`.
- **Permissões:** `registry.manage`, `customers.view`.
- **Evidências de Teste:** Suíte xUnit `CustomerTests.cs` e jornada Playwright `j01_clientes_prescricoes.spec.ts`.
- **Status & Nota:** `READY_VERIFIED` — **93 / 100** (Deduções: -1 pt máscara de CEP/telefone em mobile, -3 pts paginação cursor-based em bases massivas).

### M02 — Catálogo & Produtos Ópticos
- **Escopo Previsto:** Armações, óculos solares, lentes monofocais/multifocais, lentes de contato e acessórios, com cotas ópticas (aro, ponte, haste) e preços de custo/venda.
- **Implementado:** Cadastro de variantes, controle de códigos de barras (GTIN/EAN), precificação e markup comercial congelado em snapshots.
- **Rotas Frontend:** `app/(app)/produtos/page.tsx`, `app/(app)/cadastros/produtos/novo/page.tsx`, `app/(app)/cadastros/atributos-opticos/page.tsx`.
- **Endpoints Backend:** `GET/POST /api/catalog/products`, `GET /api/catalog/brands`, `GET /api/catalog/categories`.
- **Entidades e Banco:** `Product`, `ProductVariant`, `Frame`, `Lens`, `CatalogColor`. Tabelas `products`, `frames`, `lenses`.
- **Permissões:** `products.manage`, `products.view`.
- **Evidências de Teste:** Vitest `ProductDetailsEnterprise.test.tsx` (4/4 PASS) e jornada `j02_produtos_kardex.spec.ts`.
- **Status & Nota:** `READY_VERIFIED` — **93 / 100** (Deduções: -2 pts falta importador Excel de catálogo massivo, -2 pts preview de imagem via CDN externa).

### M03 — Comercial & Orçamentos Ópticos
- **Escopo Previsto:** Orçamentação balcão com lentes e armações, aplicação de descontos por alçada comercial, validade de proposta e conversão atômica em Pedido e Venda.
- **Implementado:** Bloqueio pessimista PostgreSQL (`FOR UPDATE`) na conversão; verificação de status `converted`; snapshots comerciais imutáveis.
- **Rotas Frontend:** `app/(app)/comercial/orcamentos/page.tsx`, `app/(app)/comercial/orcamentos/novo/page.tsx`, `app/(app)/comercial/pedidos/page.tsx`.
- **Endpoints Backend:** `QuotesController.cs`, `SalesOrdersController.cs`, `SalesController.cs`.
- **Entidades e Banco:** `Quote`, `QuoteItem`, `SalesOrder`, `Sale`, `SaleItem`. Tabelas `quotes`, `sales_orders`, `sales`.
- **Permissões:** `quotes.manage`, `sales.operate`.
- **Evidências de Teste:** `QuoteToSaleConversionTests.cs` (7/7 PASS) e jornadas `j03_orcamentos_opticos.spec.ts` / `j04_conversao_pedido_venda.spec.ts`.
- **Status & Nota:** `READY_VERIFIED` — **93 / 100** (Deduções: -2 pts alçadas customizadas por filial secundária).

### M04 — PDV & Caixa Balcão
- **Escopo Previsto:** Abertura e fechamento de turno, recebimento à vista, dinheiro, PIX, cartões de crédito/débito, sangria, suprimento e fechamento cego de caixa.
- **Implementado:** Sessões de caixa, sangrias e suprimentos com concorrência segura; pagamento multi-método na venda.
- **Defeito Comprovado:** Na tela `app/(app)/financeiro/caixa/page.tsx`, a função `CloseCashForm` (linhas 644-648) lê `totals?.byMethodCents?.dinheiro` e pré-preenche o campo `countedCash` com o valor esperado do sistema, permitindo que o operador veja o saldo contábil antes de informar o valor físico contado.
- **Rotas Frontend:** `app/(app)/pdv/page.tsx`, `app/(app)/financeiro/caixa/page.tsx`.
- **Endpoints Backend:** `FinanceCashSessionsController.cs` (`GET current`, `POST open`, `PUT {id}/close`).
- **Entidades e Banco:** `CashSession`, `CashMovement`, `CashRegister`. Tabela `cash_sessions` (possui `OpeningAmount`, `ClosingAmount`, `Status`).
- **Permissões:** `pdv.operate`, `cash.manage`, `cash.close`.
- **Evidências de Teste:** `j05_pdv_caixa_avista.spec.ts` (1/1 PASS).
- **Status & Nota:** `PARTIAL` — **83 / 100** (Deduções: -5 pts falha operacional no fechamento cego no frontend, -4 pts ausência de TEF físico, -3 pts impressão térmica 80mm).

### M05 — Estoque & Kardex V3 Multi-Filial
- **Escopo Previsto:** Controle de saldo físico por filial, reservas para vendas e ordens de serviço, transferências entre filiais, inventário e histórico contínuo imutável (Kardex).
- **Implementado:** Separação estrita de saldo físico e reservado em `stock_balances`; histórico auditado com deltas em `stock_movements`; máquina de estados de transferências.
- **Lacuna Comprovada:** A tela de inventário físico não possui fluxo contínuo de bipagem rápida em lote com leitor de código de barras.
- **Rotas Frontend:** `app/(app)/estoque/movimentacoes/page.tsx`, `app/(app)/estoque/transferencias/page.tsx`, `app/(app)/estoque/inventario/page.tsx`.
- **Endpoints Backend:** `StockController.cs`, `StockInventoryController.cs`.
- **Entidades e Banco:** `StockBalance`, `StockMovement`, `StockTransfer`, `StockInventory`. Tabelas `stock_balances`, `stock_movements`.
- **Permissões:** `stock.manage`, `stock.transfer`, `inventory.operate`.
- **Evidências de Teste:** `StockKardexIntegrityTests.cs` e jornada `j10_transferencia_filiais_inventario.spec.ts`.
- **Status & Nota:** `PARTIAL` — **86 / 100** (Deduções: -4 pts UX da tela de inventário massivo, -3 pts alertas push de estoque mínimo).

### M06 — Ordens de Serviço Ópticas (OS)
- **Escopo Previsto:** Acompanhamento da montagem de óculos, registro de receita com dioptrias completas (OD/OE esférico, cilíndrico, eixo, adição, prisma, DNP e alturas).
- **Implementado:** Prescrição estruturada; cálculo de medidas ópticas; status de workflow (`PENDING`, `IN_PRODUCTION`, `READY`, `DELIVERED`); histórico auditado.
- **Lacuna Comprovada:** Não há componente de impressão direta do envelope de laboratório e da ficha técnica de bancada formatada para impressoras de recibo/térmicas.
- **Rotas Frontend:** `app/(app)/ordens-servico/page.tsx`, `app/(app)/comercial/ordens-servico/page.tsx`.
- **Endpoints Backend:** `OpticalServiceOrdersController.cs`, `WorkOrdersController.cs`.
- **Entidades e Banco:** `OpticalServiceOrder`, `OpticalWorkOrder`. Tabela `optical_service_orders`.
- **Permissões:** `os.manage`, `os.view`.
- **Evidências de Teste:** `j08_ordem_servico_laboratorio.spec.ts` (1/1 PASS).
- **Status & Nota:** `PARTIAL` — **88 / 100** (Deduções: -4 pts template de impressão do envelope da OS, -3 pts integração com lensômetro digital).

### M07 — Laboratório & Refações
- **Escopo Previsto:** Gestão da oficina interna e de laboratórios externos conveniados, fila Kanban, registro de quebras de armação/lente com baixa de material próprio e substituição.
- **Implementado:** Entidade `service_order_remakes`; movimentação de baixa de estoque `REMAKE_OUT`; preservação de snapshots financeiros da venda original.
- **Lacuna Comprovada:** Ausência de conector de integração EDI com laboratórios industriais de terceiros (ex: Essilor, Hoya, Zeiss); a atualização de status é manual.
- **Rotas Frontend:** `app/(app)/laboratorio/fila-producao/page.tsx`, `app/(app)/laboratorio/retrabalhos/page.tsx`.
- **Endpoints Backend:** `OpticalServiceOrdersController.cs`.
- **Entidades e Banco:** `Laboratory`, `ServiceOrderRemake`. Tabelas `laboratories`, `service_order_remakes`.
- **Permissões:** `laboratory.operate`, `os.manage`.
- **Evidências de Teste:** `j09_refacao_kardex_integridade.spec.ts` (1/1 PASS).
- **Status & Nota:** `PARTIAL` — **81 / 100** (Deduções: -6 pts conector EDI externo, -3 pts etiquetagem de bandejas de montagem).

### M08 — Financeiro da Ótica & Crediário Próprio
- **Escopo Previsto:** Contas a receber, contas a pagar, conciliação, cobrança, emissão de carnê de crediário próprio com gestão de limite de crédito e liquidação parcial.
- **Implementado:** Títulos em `financial_receivables`; amortizações parciais; estorno com reconstituição de saldo; bloqueio fail-closed para clientes sem crédito aprovado.
- **Lacuna Comprovada:** Falta o módulo de conciliação bancária automática com importação e processamento de arquivos CNAB 240/400 e extratos OFX em produção.
- **Rotas Frontend:** `app/(app)/financeiro/receber/page.tsx`, `app/(app)/financeiro/pagar/page.tsx`, `app/(app)/financeiro/crediario/page.tsx`.
- **Endpoints Backend:** `FinancialController.cs`, `CustomerCreditController.cs`.
- **Entidades e Banco:** `FinancialReceivable`, `FinancialPayable`, `CustomerCreditLimit`. Tabelas `financial_receivables`, `financial_payables`.
- **Permissões:** `financial.view`, `financial.manage`.
- **Evidências de Teste:** `j06_pdv_crediario_limite.spec.ts` e `j07_contas_receber_baixa.spec.ts`.
- **Status & Nota:** `PARTIAL` — **85 / 100** (Deduções: -5 pts conciliação bancária CNAB/OFX, -3 pts liquidação em lote de carnês).

### M09 — CRM & Pós-Venda
- **Escopo Previsto:** Linha do tempo 360° do cliente, alertas de vencimento de receita médica, lembretes de aniversário, régua de comunicação e disparo via WhatsApp.
- **Implementado:** Schemas de banco e tabelas `crm_campaigns`, `crm_messages`, `communication_outbox_events`; controller backend estruturado.
- **Lacuna Comprovada:** O frontend utiliza telas com dados mockados em réguas de automação; o conector para WhatsApp é puramente simulado (sem gateway externo real conectado).
- **Rotas Frontend:** `app/(app)/crm/dashboard/page.tsx`, `app/(app)/crm/clientes-360/page.tsx`, `app/(app)/crm/automacoes/page.tsx`.
- **Endpoints Backend:** `CrmController.cs`, `CommunicationDashboardController.cs`.
- **Entidades e Banco:** `CrmCampaign`, `CrmMessage`, `CommunicationOutboxEvent`.
- **Permissões:** `crm.view`, `crm.manage`.
- **Evidências de Teste:** 0 testes E2E reais (apenas testes pontuais de banco).
- **Status & Nota:** `IMPLEMENTED_NOT_VERIFIED` — **65 / 100** (Deduções: -10 pts frontend com dados simulados, -10 pts conector WhatsApp externo ausente).

### M10 — Control Plane SaaS (CEO)
- **Escopo Previsto:** Gestão das óticas clientes da plataforma HB Vision X, contratos, suspensão por inadimplência, desbloqueio temporário (Modo Confiança) e auditoria.
- **Implementado:** Ficha 360° do tenant; concessão e expiração de Modo Confiança (`TrustRelease`); restrição de acesso por plano contratado.
- **Lacuna Comprovada:** A rota `app/admin-saas/transfer/page.tsx` é um protótipo visual desconectado de serviço real de migração física de dados.
- **Rotas Frontend:** `app/admin-saas/dashboard/page.tsx`, `app/admin-saas/tenants/page.tsx`, `app/admin-saas/finance/modo-confianca/page.tsx`.
- **Endpoints Backend:** `AdminTenantsController.cs`, `AdminTrustReleaseController.cs`.
- **Entidades e Banco:** `Tenant`, `Subscription`, `TrustRelease`. Tabelas `tenants`, `subscriptions`.
- **Permissões:** `saas.admin`.
- **Evidências de Teste:** `j12_saas_control_plane.spec.ts` (1/1 PASS).
- **Status & Nota:** `PARTIAL` — **87 / 100** (Deduções: -4 pts rota `/transfer` é protótipo isolado).

### M11 — Billing SaaS Local & Asaas
- **Escopo Previsto:** Cobrança recorrente das assinaturas do software, processamento de webhooks do Asaas com idempotência e concorrência segura.
- **Implementado:** Tabela `payment_webhook_events` com chave de unicidade física (`ON CONFLICT DO NOTHING`); processamento transacional com lock `FOR UPDATE`.
- **Lacuna Comprovada:** O sistema foi testado exclusivamente contra payloads mockados locais. As credenciais da API Sandbox externa do Asaas não foram injetadas.
- **Rotas Frontend:** `app/admin-saas/finance/cobrancas/page.tsx`.
- **Endpoints Backend:** `BillingController.cs`, `WebhooksAsaasController.cs`.
- **Entidades e Banco:** `SubscriptionInvoice`, `PaymentWebhookEvent`.
- **Permissões:** `saas.admin`, `billing.manage`.
- **Evidências de Teste:** `AsaasBillingConcurrencyE2ETests.cs` (7/7 PASS no banco local).
- **Status & Nota:** `PARTIAL` — **81 / 100** (Deduções: -8 pts pendência de homologação com API Sandbox externa).

### M12 — Relatórios, Indicadores & DRE
- **Escopo Previsto:** Relatórios operacionais de vendas, DRE gerencial (Demonstração do Resultado do Exercício), curva ABC de produtos, giro de estoque e exportação.
- **Implementado:** Relatórios consolidados em tela; queries analíticas agregadas; integração inicial com ActiveReportsJS.
- **Lacuna Comprovada:** A renderização do ActiveReportsJS sob React 19/Next 15 precisa de homologação em impressoras térmicas locais de 80mm; exportações para Excel ainda utilizam CSV simples.
- **Rotas Frontend:** `app/(app)/relatorios/financeiro/page.tsx`, `app/(app)/financeiro/dre/page.tsx`, `app/(app)/estoque/giro/page.tsx`.
- **Endpoints Backend:** `ReportsController.cs`, `DreController.cs`.
- **Entidades e Banco:** `FinancialPeriodClose`, views analíticas.
- **Permissões:** `reports.view`, `financial.view`.
- **Evidências de Teste:** Vitest `ReportingAnalytics.test.tsx` (6/6 PASS).
- **Status & Nota:** `PARTIAL` — **73 / 100** (Deduções: -6 pts homologação de spool de impressão React 19, -4 pts ausência de exportação nativa XLSX).

### M13 — Segurança, Autenticação & RBAC Multi-Tenant
- **Escopo Previsto:** Autenticação stateless JWT com renovação via refresh token, controle granular por PermissionKeys, segregação física por tenant e filial.
- **Implementado:** Middleware `TenantUserResolver` com rejeição fail-closed; isolamento comprovado por 886 testes backend e testes de ataque entre tenants.
- **Rotas Frontend:** `app/(auth)/login/page.tsx`, `app/(app)/administracao/usuarios-perfis/page.tsx`.
- **Endpoints Backend:** `AuthController.cs`, `PermissionsController.cs`, `UsersController.cs`.
- **Entidades e Banco:** `User`, `Profile`, `Permission`, `RefreshToken`. Tabelas `users`, `profiles`, `permissions`.
- **Permissões:** `admin.security`, `users.manage`.
- **Evidências de Teste:** Suíte xUnit completa e testes Playwright de isolamento `j11_seguranca_rbac_isolamento.spec.ts` (3/3 PASS).
- **Status & Nota:** `READY_VERIFIED` — **95 / 100** (Deduções: -2 pts auditoria de MFA físico com chave de segurança FIDO2).

### M14 — Compras, Fornecedores & Entrada de Mercadorias
- **Escopo Previsto:** Pedidos de compra para fabricantes, conferência cega na entrega, importação de XML de NF-e e alimentação de estoque e contas a pagar.
- **Implementado:** Entidades `purchase_orders`, `purchase_receipts`; validador criptográfico de assinatura `NfeSignatureValidator.cs`.
- **Lacuna Comprovada:** A interface de importação de XML não mapeia automaticamente produtos novos desconhecidos com criação automática de variantes.
- **Rotas Frontend:** `app/(app)/compras/pedidos-compra/page.tsx`, `app/(app)/compras/importacao-xml/page.tsx`, `app/(app)/compras/recebimentos/page.tsx`.
- **Endpoints Backend:** `PurchaseOrdersController.cs`, `PurchaseReceiptsController.cs`.
- **Entidades e Banco:** `PurchaseOrder`, `PurchaseReceipt`. Tabelas `purchase_orders`, `purchase_receipts`.
- **Permissões:** `purchases.manage`.
- **Evidências de Teste:** `NfeParserSignatureTests.cs`.
- **Status & Nota:** `PARTIAL` — **70 / 100** (Deduções: -6 pts baixa cobertura de testes E2E, -4 pts UX da conciliação do XML).

### M15 — Fiscal (NFC-e / NF-e Balcão)
- **Escopo Previsto:** Emissão de Cupom Fiscal Eletrônico (NFC-e) na venda do balcão e Nota Fiscal Eletrônica (NF-e) de remessa, com certificado A1 e contingência SEFAZ.
- **Implementado:** Estrutura relacional (`fiscal_documents`, `fiscal_certificates`, `fiscal_settings`); controllers com assinaturas de endpoints.
- **Bloqueio Comprovado:** Falta de credenciais de homologação da SEFAZ e ausência de conector fiscal ativo configurado em produção.
- **Rotas Frontend:** `app/(app)/fiscal/documentos/page.tsx`, `app/(app)/settings/fiscal/page.tsx`.
- **Endpoints Backend:** `FiscalDocumentsController.cs`, `FiscalNfceController.cs`.
- **Entidades e Banco:** `FiscalDocument`, `FiscalCertificate`.
- **Permissões:** `fiscal.manage`.
- **Evidências de Teste:** 0 testes de emissão fiscal contra ambiente SEFAZ real.
- **Status & Nota:** `BLOCKED` — **53 / 100** (Deduções: -15 pts bloqueio SEFAZ externo, -12 pts impossibilidade de emissão fiscal em loja real).

### M16 — Configurações & Gestão Multi-Filial
- **Escopo Previsto:** Parametrização da ótica, dados cadastrais da matriz e filiais, regras de arredondamento de caixa, alíquotas fiscais e horários de funcionamento.
- **Implementado:** CRUD de filiais, vínculos de usuários com filial primária, persistência de dados em `company_profiles` e `branches`.
- **Lacuna Comprovada:** Personalização visual (upload de logotipo para comprovantes térmicos e cabeçalhos de carnês) ainda possui ajustes pendentes.
- **Rotas Frontend:** `app/(app)/settings/company/page.tsx`, `app/(app)/settings/branches/page.tsx`.
- **Endpoints Backend:** `SettingsCompanyController.cs`, `BranchesController.cs`.
- **Entidades e Banco:** `CompanyProfile`, `Branch`.
- **Permissões:** `settings.manage`.
- **Evidências de Teste:** Testes de preflight de filiais no backend.
- **Status & Nota:** `PARTIAL` — **77 / 100** (Deduções: -4 pts upload de logo para impressão, -3 pts parametrização visual).

---

## SEÇÃO D — AUDITORIA DO POSTGRESQL E INTEGRIDADE RELACIONAL

> [!NOTE]
> A contagem de 3.860 constraints e 1.152 índices reflete mecanismos de integridade estritos aplicados pelo EF Core e scripts de banco. A integridade matemática e relacional comprovada abrange:
> 1. **Isolamento Multi-Tenant:** 100% das tabelas de negócio possuem `TenantId` com chave estrangeira para `tenants` e índices compostos `(tenant_id, id)`.
> 2. **Kardex V3 Imutável:** A tabela `stock_movements` opera em modo estritamente aditivo (sem updates em histórico contábil).
> 3. **Idempotência Financeira:** Webhooks e pagamentos possuem restrições físicas de unicidade (`UNIQUE CONSTRAINT`), impedindo processamentos repetidos em nível de banco.

---

## SEÇÃO E — ROADMAP TÉCNICO DE IMPLEMENTAÇÃO BASEADO EM EVIDÊNCIAS

### Prioridade P1 — Balcão, Caixa e Operação de Loja (Imprescindível para Piloto)

| ID | Módulo | Problema / Lacuna Real | Arquivos Envolvidos | Backend | Frontend | Banco | Critério de Aceite |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **TSK-01** | **PDV & Caixa** | Fechamento cego expõe saldo esperado ao operador no formulário `CloseCashForm`. | `app/(app)/financeiro/caixa/page.tsx`<br>`FinanceCashSessionsController.cs` | Manter endpoint de fechamento validando diferença no servidor. | Remover pré-preenchimento automático do `countedCash` e ocultar o card 'Esperado' para operadores de caixa. | **Nenhuma nova migration.** (Utilizar colunas existentes `OpeningAmount` e `ClosingAmount`). | Operador informa o valor contado sem visualizar o saldo contábil; divergência é calculada e auditada no backend. |
| **TSK-02** | **OS Óptica** | Ausência de layout de impressão de envelope de laboratório e via de bancada. | `app/(app)/ordens-servico/page.tsx`<br>`components/optical/` | Criar endpoint de DTO consolidado da OS para impressão. | Criar componente de impressão formatado (CSS `@media print`) com dados de OD/OE, DNP, Altura e código de barras. | Nenhuma mudança estrutural. | Impressão limpa do envelope contendo todas as medidas ópticas e dados da armação em 1 clique. |
| **TSK-03** | **Estoque** | Inventário físico não suporta leitura contínua por leitor de código de barras. | `app/(app)/estoque/inventario/page.tsx`<br>`StockInventoryController.cs` | Utilizar endpoint existente `SubmitCount` em lote. | Adicionar campo de captura de scanner com auto-focus e confirmação sonora. | **Nenhuma nova migration.** (Tabela `stock_inventory_counts` já existe). | Operador bipa múltiplos códigos em sequência e o sistema acumula as contagens sem travar a tela. |

### Prioridade P1 — Bloqueadores Comerciais Externos

| ID | Módulo | Problema / Lacuna Real | Arquivos Envolvidos | Backend | Frontend | Banco | Critério de Aceite |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **TSK-04** | **Fiscal** | Emissão de NFC-e não homologada com a SEFAZ. | `FiscalNfceController.cs`<br>`app/(app)/fiscal/documentos/page.tsx` | Conectar biblioteca/SDK de mensageria fiscal com certificado A1 e contingência offline (tpEmis=9). | Botão de emissão no PDV com tratamento de rejeições da SEFAZ. | `fiscal_documents` atualizado com protocolo. | Venda emite documento fiscal com retorno da SEFAZ ou entra em contingência homologada. |
| **TSK-05** | **Billing Asaas** | Testado apenas com mocks locais; falta homologação externa Sandbox. | `WebhooksAsaasController.cs`<br>`BillingController.cs` | Injetar chave `Asaas:ApiKey` autorizada e validar chamadas HTTP reais. | Exibição de QR Code PIX real gerado pelo Sandbox. | Nenhuma mudança estrutural. | Webhook real recebido do Asaas processado com liquidação comprovada no banco. |

### Prioridade P2 — Melhorias e Pós-Piloto (Não Impeditivas para Operação Básica)

| ID | Módulo | Descrição do Escopo | Classificação | Justificativa de Prioridade |
| :---: | :--- | :--- | :---: | :--- |
| **TSK-06** | **CRM & WhatsApp** | Integração com WhatsApp Business API oficial ou gateway parceiro. | `P2` | Ótica opera balcão e vendas sem automação de WhatsApp. |
| **TSK-07** | **Compras & XML** | Mapeamento automático de novos produtos desconhecidos a partir do XML da NFe. | `P2` | Entrada pode ser feita via pedido de compra ou cadastro manual. |
| **TSK-08** | **Conciliação CNAB** | Leitura automática de extratos bancários de liquidação. | `P2` | Baixas podem ser registradas manualmente pelo operador financeiro. |

---

## SEÇÃO F — RECOMENDAÇÃO EXECUTIVA PARA O PRÓXIMO PASSO

### Primeira Tarefa a Ser Iniciada: **TSK-01 (Fechamento Cego de Caixa)**
- **Impacto Operacional:** Altíssimo. Elimina a vulnerabilidade de conferência de caixa no balcão da loja.
- **Risco Técnico:** Mínimo. Não exige novas migrations nem altera o schema do PostgreSQL.
- **Dependências Externas:** Zero. Não depende de credenciais da SEFAZ nem do Asaas.
- **Ação Concreta:** Ajustar `app/(app)/financeiro/caixa/page.tsx` para não carregar os totais contábeis no formulário de fechamento do operador, preservando a apuração estrita no backend.
