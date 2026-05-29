# ESTRUTURA COMPLETA DO PROJETO - OTICA SAAS

## Visão Geral Arquitetural

O Otica SaaS é um sistema ERP multi-tenant para óticas construído com:
- **Frontend**: Next.js 14 (App Router) + TypeScript + Tailwind CSS + shadcn/ui
- **Backend**: ASP.NET Core 8 (C#) com Clean Architecture
- **Banco de Dados**: PostgreSQL com Entity Framework Core
- **Sistema IA**: `.dev-agents/` - Sistema de engenharia assistida por IA
- **AI Service**: Python FastAPI (serviço separado)

**Arquitetura Backend**: Clean Architecture (DDD-lite)
- **OticaSaas.Api**: Camada de Aplicação (Controllers, Services, DTOs, Middleware)
- **OticaSaas.Domain**: Camada de Domínio (Entities, Value Objects, Domain Events)
- **OticaSaas.Infrastructure**: Camada de Infraestrutura (DbContext, Migrations, EF Core Configurations)

**Arquitetura Frontend**: Feature-based com App Router
- Organização por features (features/)
- Componentes compartilhados (components/)
- Bibliotecas utilitárias (lib/)
- Hooks personalizados (hooks/)
- Serviços de API (services/)

---

## Estrutura de Pastas Principal

```
otica system/
├── app/                                    # Frontend Next.js App Router
│   ├── (app)/                            # Rotas de aplicação
│   ├── (auth)/                          # Rotas de autenticação
│   ├── (pdv)/                           # Rotas do PDV
│   ├── api/                             # API Routes Next.js (proxy para backend)
│   ├── globals.css                      # Estilos globais
│   ├── layout.tsx                       # Layout raiz
│   ├── page.tsx                         # Página raiz
│   └── middleware.ts                    # Middleware Next.js
│
├── backend/                              # Backend ASP.NET Core
│   ├── src/
│   │   ├── OticaSaas.Api/               # Camada de API
│   │   │   ├── Controllers/             # 52 Controllers
│   │   │   ├── Services/                # 31 Services
│   │   │   ├── Contracts/               # DTOs
│   │   │   ├── Middleware/              # Middleware
│   │   │   ├── Attributes/              # Attributes
│   │   │   ├── Common/                  # Utilitários comuns
│   │   │   ├── Constants/               # Constantes
│   │   │   ├── Program.cs               # Entry point
│   │   │   └── appsettings.json         # Configurações
│   │   ├── OticaSaas.Domain/            # Camada de Domínio
│   │   │   ├── Entities/                # 112 Entidades
│   │   │   └── CrmEvents.cs             # Eventos de domínio
│   │   └── OticaSaas.Infrastructure/    # Camada de Infraestrutura
│   │       ├── Migrations/              # 103 Migrations EF Core
│   │       └── Persistence/              # DbContext + Configurações
│   ├── tests/                           # Testes
│   └── [scripts SQL de seed]
│
├── components/                           # Componentes React compartilhados
│   ├── auth/                            # Componentes de autenticação
│   ├── layout/                          # Componentes de layout
│   ├── optical/                         # Componentes ópticos
│   ├── pdv/                             # Componentes do PDV
│   ├── providers/                       # Providers React
│   ├── registry/                        # Componentes de registro
│   ├── ui/                              # Componentes shadcn/ui
│   └── [outros módulos]
│
├── features/                             # Features organizadas por módulo
│   ├── admin/                           # Módulo de administração
│   ├── conditional/                     # Módulo condicional
│   ├── crm/                             # Módulo CRM
│   ├── customers/                       # Módulo de clientes
│   ├── dashboard/                       # Módulo de dashboard
│   ├── pdv/                             # Módulo PDV
│   └── registry/                        # Módulo de registro
│
├── lib/                                 # Bibliotecas compartilhadas
│   ├── apiFetch.ts                      # Cliente API
│   ├── auth/                            # Bibliotecas de auth
│   ├── domain/                          # Bibliotecas de domínio
│   └── finance/                         # Bibliotecas financeiras
│
├── hooks/                               # Hooks React
│   ├── use-mobile.ts                    # Hook mobile
│   ├── usePermissions.ts                # Hook permissões
│   └── useUserPermissions.ts            # Hook permissões usuário
│
├── services/                            # Serviços frontend
│   ├── authService.ts                   # Serviço auth
│   └── permissionsService.ts            # Serviço permissões
│
├── .dev-agents/                         # Sistema de Engenharia Assistida por IA
│   ├── core/                            # Camada core
│   ├── intelligence/                    # Camada de inteligência
│   ├── protection/                      # Camada de proteção
│   ├── dashboard/                       # Dashboard legado
│   ├── dashboard-next/                  # Dashboard Next.js
│   └── [módulos do sistema IA]
│
├── ai-service/                          # Serviço IA Python FastAPI
│
├── analytics/                           # Analytics do sistema
│
├── docs/                                # Documentação
│
├── [arquivos de configuração raiz]
```

---

## Detalhamento por Camada

### 1. Frontend - Next.js App Router

#### app/ - Rotas Principais

**Estrutura de rotas:**
- `(app)/` - Rotas de aplicação (agrupamento por feature)
  - `administracao/` - Administração (api-keys, auditoria, backup, configuracoes, etc.)
  - `cadastros/` - Cadastros (clientes, produtos, fornecedores, etc.)
  - `crm/` - CRM (aniversariantes, campanhas, carteira-clientes, etc.)
  - `dashboard/` - Dashboard (agenda, alertas, indicadores, etc.)
  - `estoque/` - Estoque (ajustes, entrada, saida, transferencia, inventario)
  - `financeiro/` - Financeiro (caixa, contas-pagar, contas-receber, etc.)
  - `fiscal/` - Fiscal (certificados, documentos, inutilizacao, etc.)
  - `pdv/` - PDV (checkout, cupom, orcamento, pedido, venda)
  - `vendas/` - Vendas (dashboard, historico, relatorios, comissoes)

- `(auth)/` - Rotas de autenticação
  - `access/` - Acesso
  - `forgot-password/` - Recuperação de senha
  - `login/` - Login

- `(pdv)/` - Rotas do PDV (layout dedicado)
  - `pdv/` - Ponto de Venda

#### app/api/ - API Routes Next.js (Proxy para Backend)

**Módulos de API:**
- `_access/` - Módulo de acesso (authz, storage)
  - `enrichAuth.ts` - Enriquecimento de auth
  - `storage.ts` - Storage de acesso

- `_finance/` - Módulo financeiro
  - `authz.ts` - Autorização financeira
  - `money.ts` - Utilitários de dinheiro
  - `storage.ts` - Storage financeiro
  - `types.ts` - Tipos financeiros

- `_proxy/` - Proxy genérico para backend
  - `backendAuth.ts` - Autenticação backend
  - `backendFetch.ts` - Fetch para backend
  - `entityBackendMap.ts` - Mapeamento entidades
  - `responseNormalization.ts` - Normalização de resposta

- `_registry/` - Módulo de registro
  - `authz.ts` - Autorização de registro
  - `storage.ts` - Storage de registro

- `admin/` - API de administração
  - `audit/` - Auditoria
  - `data-migrations/` - Migrations de dados
  - `groups/` - Grupos de permissão
  - `permission-changes/` - Mudanças de permissão
  - `permissions/` - Permissões
  - `profiles/` - Perfis
  - `security-policies/` - Políticas de segurança
  - `seller-profiles/` - Perfis de vendedor
  - `sessions/` - Sessões
  - `user-profiles/` - Perfis de usuário
  - `users/` - Usuários

- `auth/` - API de autenticação (login, logout, refresh, register)
- `branches/` - API de filiais
- `customers/` - API de clientes
- `dashboard/` - API de dashboard
- `discounts/` - API de descontos
- `doctors/` - API de médicos
- `finance/` - API financeira (subscriptions, invoices)
- `fiscal/` - API fiscal (documents, downloads, cancel, certificates, dashboard)
- `pdv/` - API do PDV (sales, drafts, payments, discounts)
- `products/` - API de produtos
- `registry/` - API de registro
- `sales/` - API de vendas
- `users/` - API de usuários

#### components/ - Componentes React

**Categorias de componentes:**
- `auth/` - Componentes de autenticação (AuthBrand, AuthField, AuthInput, AuthSidePanel, AuthSplitCard)
- `layout/` - Componentes de layout (Breadcrumbs, PageTitle, Sidebar, Topbar)
- `optical/` - Componentes ópticos (CheckoutTicketPanel, FeaturedProductCard, OpticalCategoryChips, etc.)
- `pdv/` - Componentes do PDV (client-search/, discount-approval-modal.tsx)
- `providers/` - Providers React (AppShellProviders, AuthProvider, PermissionProvider, QueryProvider, ThemeProvider)
- `registry/` - Componentes de registro (40 componentes)
- `ui/` - Componentes shadcn/ui (button, card, input, etc.)
- `billing/` - Componentes de cobrança (BillingSuspensionGuard)
- `data-display/` - Componentes de display (DataTable)
- `feedback/` - Componentes de feedback (EmptyState, LoadingState)
- `form/` - Componentes de formulário (FormField, FormSection)
- `onboarding/` - Componentes de onboarding (CompanyOnboardingGuard)
- `background/` - Componentes de background (PremiumBackground)
- `search/` - Componentes de busca
- `second-screen/` - Componentes de segunda tela
- `settings/` - Componentes de configurações
- `status/` - Componentes de status

#### features/ - Features Organizadas por Módulo

**Estrutura de features:**
- `admin/` - Módulo de administração
  - `dataMigrations/` - Migrations de dados (api.ts, hooks.ts)
  - `rbac/` - RBAC (api.ts, hooks.ts)

- `conditional/` - Módulo condicional
  - `ConditionalContext.tsx` - Contexto condicional
  - `components/` - Componentes condicionais (7 componentes)
  - `mockData.ts` - Dados mock
  - `types.ts` - Tipos TypeScript
  - `utils/` - Utilitários (statusLabels.ts)

- `crm/` - Módulo CRM
  - `mocks.ts` - Dados mock CRM
  - `types.ts` - Tipos TypeScript CRM
  - `whatsapp/` - Integração WhatsApp (provider.ts, service.ts)

- `customers/` - Módulo de clientes
  - `components/` - Componentes de cliente (8 componentes)

- `dashboard/` - Módulo de dashboard
  - `agenda-mock.ts` - Mock de agenda
  - `agenda-types.ts` - Tipos de agenda
  - `alerts-mock.ts` - Mock de alertas
  - `alerts-types.ts` - Tipos de alertas
  - `components/` - Componentes de dashboard

- `pdv/` - Módulo PDV (32 componentes)
- `plans/` - Módulo de planos
- `registry/` - Módulo de registro (27 componentes)

#### lib/ - Bibliotecas Compartilhadas

**Arquivos principais:**
- `apiFetch.ts` - Cliente API fetch customizado (com auth, error handling, retry)
- `auth/sessionCookies.ts` - Gerenciamento de cookies de sessão
- `cadastros/entityBackendMap.ts` - Mapeamento entidades backend
- `debugRedirect.ts` - Debug de redirecionamento
- `domain/pdv/nfce.ts` - Lógica NFC-e
- `domain/pdv/saleMath.ts` - Matemática de vendas
- `finance/money.ts` - Utilitários de dinheiro
- `finance/types.ts` - Tipos financeiros
- `page-context.ts` - Contexto de página
- `storage.ts` - Biblioteca de storage (localStorage, sessionStorage)
- `storageKeys.ts` - Chaves de storage
- `utils.ts` - Utilitários gerais

#### hooks/ - Hooks React Personalizados

- `use-mobile.ts` - Hook de detecção mobile
- `usePermissions.ts` - Hook de permissões
- `useUserPermissions.ts` - Hook de permissões de usuário

#### services/ - Serviços Frontend

- `authService.ts` - Serviço de autenticação
- `permissionsService.ts` - Serviço de permissões

---

### 2. Backend - ASP.NET Core Clean Architecture

#### OticaSaas.Api/ - Camada de Aplicação

**Controllers (52 controllers):**
- `AuthController.cs` - Autenticação
- `BranchesController.cs` - Filiais
- `CustomersController.cs` - Clientes
- `DashboardController.cs` - Dashboard geral
- `DiscountApprovalController.cs` - Aprovação de desconto
- `DiscountTablesController.cs` - Tabelas de desconto
- `DoctorsController.cs` - Médicos
- `FiscalCertificatesController.cs` - Certificados fiscais
- `FiscalDashboardController.cs` - Dashboard fiscal
- `FiscalDocumentCancelController.cs` - Cancelamento fiscal
- `FiscalDocumentDownloadsController.cs` - Downloads fiscais
- `FiscalDocumentsController.cs` - Documentos fiscais
- `InventoryController.cs` - Inventário
- `OrdersController.cs` - Pedidos
- `PdvController.cs` - PDV
- `ProductsController.cs` - Produtos
- `ProvidersController.cs` - Fornecedores
- `RegistryController.cs` - Registro
- `SaleCancellationController.cs` - Cancelamento de venda
- `SaleCompletionController.cs` - Finalização de venda
- `SaleDraftController.cs` - Rascunho de venda
- `SalePaymentController.cs` - Pagamento de venda
- `SalesController.cs` - Vendas
- `SuppliersController.cs` - Fornecedores
- `TenantController.cs` - Tenant
- `UsersController.cs` - Usuários
- `WhatsAppWebhookController.cs` - Webhook WhatsApp
- `AdminAuditController.cs` - Auditoria administrativa
- `AdminDataMigrationTemplatesController.cs` - Templates de migração
- `AdminDataMigrationsController.cs` - Migrations de dados
- `AdminDemoController.cs` - Demo administrativa
- `AdminGroupsController.cs` - Grupos administrativos
- `AdminPermissionChangesController.cs` - Mudanças de permissão
- `AdminPermissionsController.cs` - Permissões administrativas
- `AdminSecurityPoliciesController.cs` - Políticas de segurança
- `AdminSellerProfilesController.cs` - Perfis de vendedor
- `AdminSessionsController.cs` - Sessões administrativas
- `AdminUsersController.cs` - Usuários administrativos
- `CommercialDashboardController.cs` - Dashboard comercial
- `CommissionsController.cs` - Comissões
- `CompanyProfileController.cs` - Perfil da empresa
- `CrmController.cs` - CRM
- `CustomerAgreementLinksController.cs` - Links de acordos
- `CustomerAgreementsController.cs` - Acordos de cliente
- `CustomerBlocksController.cs` - Bloqueios de cliente
- `CustomerCommercialContextController.cs` - Contexto comercial
- `CustomerCreditLimitsController.cs` - Limites de crédito
- `CustomerGroupsController.cs` - Grupos de cliente
- `FinanceCashSessionsController.cs` - Sessões de caixa
- `FinanceSubscriptionInvoicesController.cs` - Faturas de assinatura
- `FinanceSubscriptionsController.cs` - Assinaturas

**Services (31 services):**
- `AuditLogService.cs` - Serviço de log de auditoria
- `AuditSanitizer.cs` - Sanitizador de auditoria
- `BillingJobWorker.cs` - Worker de cobrança
- `CampaignService.cs` - Serviço de campanhas
- `CommissionService.cs` - Serviço de comissões
- `CrmAiInsightsService.cs` - Insights IA CRM
- `CrmAuditLogService.cs` - Log de auditoria CRM
- `CrmAutomationWorker.cs` - Worker de automação CRM
- `CrmRoiService.cs` - Serviço de ROI CRM
- `CrmService.cs` - Serviço CRM
- `CrmSupervisorAgentService.cs` - Agente supervisor CRM
- `CustomerConsentService.cs` - Consentimento de cliente
- `CustomerScoringService.cs` - Scoring de cliente
- `DiscountResolverService.cs` - Resolver de desconto
- `FiscalJobWorker.cs` - Worker fiscal
- `IPermissionService.cs` - Interface de permissão
- `NextBestActionService.cs` - Próxima melhor ação
- `PermissionService.cs` - Serviço de permissão
- `PlaybookService.cs` - Serviço de playbook
- `SaleCancellationService.cs` - Cancelamento de venda
- `SaleCompletionService.cs` - Finalização de venda
- `SaleDraftService.cs` - Rascunho de venda
- `SalePaymentService.cs` - Pagamento de venda
- `SaleService.cs` - Serviço de venda
- `SilenceWindowService.cs` - Janela de silêncio
- `TemplateValidationService.cs` - Validação de template
- `TenantFeatureService.cs` - Serviço de features de tenant
- `WhatsApp/` - Integração WhatsApp
  - `IWhatsAppProvider.cs` - Interface de provider
  - `StubWhatsAppProvider.cs` - Provider stub
  - `WhatsAppWebhookService.cs` - Serviço de webhook

**Contracts/DTOs:**
- `Auth/` - DTOs de autenticação (AuthResponse, LoginRequest, RegisterRequest)
- `Customers/` - DTOs de clientes
- `Fiscal/` - DTOs fiscais
- `PDV/` - DTOs do PDV
- `Registry/` - DTOs de registro
- `Sales/` - DTOs de vendas

**Common/ - Utilitários Comuns:**
- `BrazilianDocumentValidator.cs` - Validador de documentos brasileiros
- `CpfHelper.cs` - Helper de CPF
- `CrmRateLimiter.cs` - Rate limiter CRM
- `DemoDataOptions.cs` - Options de dados demo
- `DemoDataService.cs` - Serviço de dados demo
- `DemoSeedResult.cs` - Resultado de seed demo
- `DevSeed.cs` - Seed de desenvolvimento
- `DomainAndEmailGenerator.cs` - Gerador de domínio e email
- `JwtTokenService.cs` - Serviço de token JWT
- `PasswordHasher.cs` - Hash de senha
- `SignupRateLimiter.cs` - Rate limiter de signup
- `StringNormalization.cs` - Normalização de strings
- `TokenHashHelper.cs` - Helper de hash de token
- `WelcomeEmailSender.cs` - Sender de email de boas-vindas

**Constants/ - Constantes:**
- `BillingConstants.cs` - Constantes de cobrança
- `CrmConstants.cs` - Constantes CRM
- `ErrorMessages.cs` - Mensagens de erro
- `FiscalConstants.cs` - Constantes fiscais
- `FiscalErrorMessages.cs` - Mensagens de erro fiscal
- `HttpConstants.cs` - Constantes HTTP
- `PaginationConstants.cs` - Constantes de paginação
- `PermissionConstants.cs` - Constantes de permissão
- `RoleNames.cs` - Nomes de roles

**Billing/ - Módulo de Cobrança:**
- `AsaasPaymentProvider.cs` - Provider Asaas
- `FakePaymentProvider.cs` - Provider fake
- `IPaymentProvider.cs` - Interface de provider
- `PaymentProviderOptions.cs` - Options de provider
- `PaymentProviderResolver.cs` - Resolver de provider
- `SubscriptionEnforcementMiddleware.cs` - Middleware de enforcement

**Security/ - Módulo de Segurança:**
- [Serviços de segurança, RBAC, validações]

**Fiscal/ - Módulo Fiscal:**
- [Serviços e lógica fiscal]

**WhatsApp/ - Integração WhatsApp:**
- [Serviços e integração]

**AI/ - Serviços de IA:**
- `AiCrmClient.cs` - Cliente IA CRM
- `AiServiceOptions.cs` - Options IA
- `IAiCrmClient.cs` - Interface IA CRM

**Middleware/ - Middleware ASP.NET:**
- [Middleware customizados]

**Attributes/ - Attributes:**
- `HasPermissionAttribute.cs` - Atributo de permissão

**Program.cs - Entry Point:**
- Configuração de Dependency Injection
- Configuração de Middleware
- Pipeline de requisição
- Configuração de CORS
- Configuração de Swagger/OpenAPI

#### OticaSaas.Domain/ - Camada de Domínio

**Entities (112 entities):**
- `BaseEntity.cs` - Entidade base
- `AuditableEntity.cs` - Entidade auditable
- `Branch.cs` - Filial
- `CompanyProfile.cs` - Perfil da empresa
- `Customer.cs` - Cliente
- `User.cs` - Usuário
- `Role.cs` - Role
- `Permission.cs` - Permissão
- `Product.cs` - Produto
- `Sale.cs` - Venda
- `SaleItem.cs` - Item de venda
- `CashSession.cs` - Sessão de caixa
- `CashRegister.cs` - Caixa registradora
- `FiscalDocument.cs` - Documento fiscal
- `StockItem.cs` - Item de estoque
- `StockAdjustment.cs` - Ajuste de estoque
- `Commission.cs` - Comissão
- `DiscountTable.cs` - Tabela de desconto
- `CustomerAgreement.cs` - Acordo de cliente
- `CustomerBlock.cs` - Bloqueio de cliente
- `CustomerCreditLimit.cs` - Limite de crédito
- `CustomerConsent.cs` - Consentimento de cliente
- `CrmCampaign.cs` - Campanha CRM
- `CrmConversation.cs` - Conversação CRM
- `CrmMessage.cs` - Mensagem CRM
- `CrmPlaybook.cs` - Playbook CRM
- `CrmAutomation.cs` - Automação CRM
- `CrmWorkflow.cs` - Workflow CRM
- `AuditEvent.cs` - Evento de auditoria
- `Attachment.cs` - Anexo
- [Demais 80+ entidades]

**Domain Events:**
- `CrmEvents.cs` - Eventos de domínio CRM

#### OticaSaas.Infrastructure/ - Camada de Infraestrutura

**Migrations (103 migrations):**
- `20260414143324_InitialPhase1.cs` - Migration inicial fase 1
- `20260414200618_AddMustChangePasswordAndRefreshToken.cs` - Senha e refresh token
- `20260415125739_AddCashSessionMetadataFields.cs` - Metadados de caixa
- `20260415182642_AddUniqueIndexesForCpfAndUserEmail.cs` - Índices únicos
- `20260415185500_AddSalesAndSaleItems.cs` - Vendas e itens
- `20260415190000_RenamePascalToSnakeCase.cs` - Renomear PascalCase para snake_case
- `20260415191000_Phase2SalesCore.cs` - Fase 2 core vendas
- `20260417102000_RbacEnterpriseCore.cs` - Core RBAC enterprise
- `20260420170500_AddCustomerOriginBranchId.cs` - Origem branch cliente
- `20260422193734_AddCustomerTenantNameNotDeletedIndex.cs` - Índice cliente
- `20260424140737_AddStockCorePhase1.cs` - Core estoque fase 1
- `20260424183616_AddStockAdjustmentsPhase15.cs` - Ajustes estoque
- `20260424194956_AddSalesExtraColumns.cs` - Colunas extras vendas
- `20260427111000_AddCashSessionToSales.cs` - Sessão caixa vendas
- `20260427113000_AddSaleIdempotency.cs` - Idempotência vendas
- `20260428180032_AddProductBarcodesPhaseX.cs` - Códigos de barras
- `20260502142000_AddFiscalCorePhase1.cs` - Core fiscal fase 1
- `20260508114600_AddSellerProfilesAndUserInternalCodeUnique.cs` - Perfis vendedor
- [Demais migrations]

**Persistence:**
- `AppDbContext.cs` - DbContext principal (todas as DbSets)
- `AppDbContextFactory.cs` - Factory do DbContext
- `Configurations/` - Configurações EF Core (100+ configs)
  - `CustomerConfiguration.cs` - Config cliente
  - `UserConfiguration.cs` - Config usuário
  - `RoleConfiguration.cs` - Config role
  - `PermissionConfiguration.cs` - Config permissão
  - `SaleConfiguration.cs` - Config venda
  - `SaleItemConfiguration.cs` - Config item venda
  - `ProductConfiguration.cs` - Config produto
  - `StockItemConfiguration.cs` - Config item estoque
  - `FiscalDocumentConfiguration.cs` - Config documento fiscal
  - `DiscountTableConfiguration.cs` - Config tabela desconto
  - `CommissionConfiguration.cs` - Config comissão
  - `CashSessionConfiguration.cs` - Config sessão caixa
  - `BranchConfiguration.cs` - Config filial
  - `CompanyProfileConfiguration.cs` - Config perfil empresa
  - [Demais configurações]

---

### 3. .dev-agents/ - Sistema de Engenharia Assistida por IA

**Core/ - Camada Core:**
- `runtime-manager.ts` - Gerenciador de runtime
- `session-context.ts` - Gerenciador de contexto de sessão
- `storage-manager.ts` - Gerenciador de storage
- `event-bus.ts` - Bus de eventos
- `logger.ts` - Logger central
- `noise-suppression.ts` - Supressão de ruído
- `self-monitoring.ts` - Self-monitoring do sistema
- `crash-recovery.ts` - Recuperação de crashes
- `memory-leak-prevention.ts` - Prevenção de vazamento de memória
- `performance-profiling.ts` - Profiling de performance
- `operational-calm-refined.ts` - Calma operacional refinada

**Intelligence/ - Camada de Inteligência:**
- `incident-correlator.js` - Correlacionador de incidentes
- `regression-detector.js` - Detector de regressão
- `architecture-analyzer.js` - Analisador de arquitetura
- `risk-score-engine.js` - Engine de score de risco
- `workflow-recommender.js` - Recomendador de workflows
- `workflow-intelligence.ts` - Inteligência de workflows
- `test-suggestion-engine.ts` - Engine de sugestão de testes
- `critical-path-tests.ts` - Testes de caminho crítico
- `test-coverage-intelligence.ts` - Inteligência de cobertura
- `regression-test-recommendation.ts` - Recomendação de testes de regressão

**Protection/ - Camada de Proteção:**
- `tenant-leakage.js` - Detecção de vazamento de tenant
- `rbac-analysis.js` - Análise RBAC
- `dangerous-patterns.js` - Padrões perigosos
- `race-condition-detection.js` - Detecção de race condition
- `migration-safety.js` - Segurança de migração
- `critical-escalation.js` - Escalação crítica

**Dashboard Next/ - Dashboard React:**
- `lib/animations.ts` - Animações suaves
- `lib/widget-layout.ts` - Layout de widgets
- `lib/multi-monitor.ts` - Multi-monitor
- `lib/fullscreen-mode.ts` - Fullscreen mode
- `lib/contextual-layout.ts` - Layout contextual
- `lib/utils.ts` - Utilitários

---

## Como Frontend Conecta com Backend

**Fluxo de comunicação:**

1. **Frontend → Backend (via API Routes Next.js)**
   - Componente React chama `lib/apiFetch.ts`
   - `apiFetch` adiciona headers de autenticação (JWT token)
   - Requisição vai para `app/api/*` (API Routes Next.js)
   - API Routes Next.js atua como proxy para backend ASP.NET Core
   - Backend ASP.NET Core processa e retorna resposta
   - API Routes Next.js normaliza resposta
   - Frontend recebe dados

2. **Autenticação:**
   - Login: `auth/login` → Backend `AuthController.Login`
   - Token JWT armazenado em cookie HttpOnly
   - `lib/auth/sessionCookies.ts` gerencia cookies
   - Middleware Next.js valida token

3. **Multi-tenant:**
   - Tenant ID em cookie/header
   - Middleware Next.js extrai tenant
   - Backend valida tenant por contexto

---

## Estrutura Multi-Tenant e RBAC

**Multi-Tenant:**
- `tenant_id` em todas as tabelas principais
- `branch_id` em tabelas específicas de filial
- Isolamento por tenant no backend (DbContext filtering)
- Middleware Next.js adiciona tenant header

**RBAC:**
- Tabelas: `users`, `roles`, `permissions`, `role_permissions`, `user_roles`
- Atributo `[HasPermission]` nos controllers
- Frontend: `hooks/usePermissions.ts` verifica permissões
- Componente `withPermission` HOC para proteção
- Sistema de groups para agregação de permissões

---

## Arquivos de Configuração Principais

### Frontend Configurações

**package.json** - Dependências e scripts
**tsconfig.json** - Configuração TypeScript com paths aliases
**next.config.mjs** - Configurações Next.js
**tailwind.config.js** - Configurações Tailwind + shadcn/ui
**postcss.config.js** - Configurações PostCSS
**.eslintrc.json** - Configurações ESLint
**middleware.ts** - Middleware Next.js (auth, tenant)

### Backend Configurações

**Program.cs** - Entry point (DI, Middleware, Pipeline)
**appsettings.json** - Configurações da API
**appsettings.Development.json** - Configurações de desenvolvimento
**global.json** - SDK global .NET

### Dev-Agents Configurações

**package.json** - Scripts NPM do sistema IA
**config/agents.config.json** - Configuração dos agentes
**config/error-patterns.json** - Padrões de erro
**config/modules.config.json** - Mapeamento de módulos

---

## Scripts e Automações

### Backend Scripts
- `run_seed.bat` - Executar seed do banco
- `verify_seed.bat` - Verificar seed

### Dev-Agents Scripts (package.json)
- `self:monitoring` - Verificar saúde do sistema
- `crash:state` - Verificar estado de recuperação
- `crash:history` - Verificar histórico de crashes
- `memory:start` - Iniciar monitoramento de memória
- `memory:stop` - Parar monitoramento de memória
- `perf:metrics` - Verificar métricas de performance
- `perf:stats` - Verificar estatísticas de operação

---

## Como Manter Este Documento Atualizado

Sempre que novas pastas, módulos ou arquivos importantes forem criados no projeto, esta documentação deve ser atualizada.

**Processo de atualização:**
1. Faça uma varredura nas pastas principais
2. Identifique mudanças significativas
3. Atualize a seção correspondente
4. Adicione comentários explicativos para novas pastas/arquivos
5. Revise a formatação e consistência
6. Mantenha a estrutura organizada por camadas

**Frequência recomendada:**
- Após grandes refatorações
- Ao adicionar novos módulos principais
- Ao mudar arquitetura de camadas
- Após reorganização de pastas

---

## Roadmap de Refatoração para Clean Architecture Enterprise

### Estrutura Alvo do Backend

```
backend/src/
├── OticaSaas.Api/              # Camada de apresentação (Controllers, Middleware, Extensions, Program.cs)
├── OticaSaas.Application/      # Camada de aplicação (UseCases, Commands, Queries, Validators, DTOs, Interfaces)
├── OticaSaas.Domain/           # Camada de domínio (Entities, Value Objects, Domain Events) - já existe
├── OticaSaas.Infrastructure/   # Camada de infraestrutura (DbContext, Migrations, Configurations) - já existe
└── OticaSaas.Workers/          # Background jobs (Fiscal, Billing, CRM, Notifications, Jobs)
```

### Estrutura Alvo do Application Layer

```
OticaSaas.Application/
├── Common/                      # Contratos base e compartilhados
│   ├── IUseCase.cs
│   ├── ICommandHandler.cs
│   ├── IQueryHandler.cs
│   ├── IUnitOfWork.cs
│   ├── ICurrentTenant.cs
│   ├── ICurrentUser.cs
│   └── Result.cs
│
├── Modules/                     # Módulos por domínio
│   ├── _Shared/                # Infraestrutura compartilhada
│   ├── Sales/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── UseCases/
│   │   ├── Validators/
│   │   ├── DTOs/
│   │   └── Interfaces/
│   ├── Fiscal/
│   ├── Billing/
│   ├── Customers/
│   ├── Inventory/
│   ├── CRM/
│   ├── RBAC/
│   ├── Settings/
│   └── Admin/
│
└── DTOs/                        # DTOs compartilhados
```

### Estrutura Alvo do Workers Layer

```
OticaSaas.Workers/
├── Fiscal/                      # Workers fiscais
│   ├── NfceEmissionWorker.cs
│   ├── NfeEmissionWorker.cs
│   ├── FiscalRetryWorker.cs
│   └── DocumentStatusWorker.cs
│
├── Billing/                     # Workers de cobrança
│   ├── AsaasWebhookWorker.cs
│   ├── OverduePaymentWorker.cs
│   ├── SubscriptionSuspensionWorker.cs
│   └── SubscriptionReleaseWorker.cs
│
├── CRM/                         # Workers CRM
│   ├── CampaignExecutionWorker.cs
│   ├── NotificationWorker.cs
│   └── AutomationWorker.cs
│
├── Notifications/               # Workers de notificação
│   └── EmailWorker.cs
│
└── Jobs/                        # Jobs genéricos
    └── [jobs diversos]
```

### Estrutura Alvo do Frontend

```
features/                         # Features self-contained
├── pdv/
│   ├── components/
│   ├── hooks/
│   ├── services/
│   ├── stores/
│   ├── types/
│   ├── utils/
│   └── api.ts
│
├── customers/
│   ├── components/
│   ├── hooks/
│   ├── services/
│   ├── stores/
│   ├── types/
│   ├── utils/
│   └── api.ts
│
└── [demais features]

components/                       # Componentes globais apenas
├── ui/                          # shadcn/ui
├── layout/                      # Layout global
├── form/                        # Formulários globais
├── feedback/                    # Feedback global
└── data-display/                # Display global
```

### Ordem de Migração (Segura)

**Fase 1: Criar Estrutura Application**
1. Criar projeto OticaSaas.Application
2. Criar contratos base (IUseCase, ICommandHandler, IQueryHandler, IUnitOfWork, ICurrentTenant, ICurrentUser)
3. Criar Modules/_Shared com infraestrutura compartilhada
4. Configurar DI no Program.cs

**Fase 2: Migrar Módulo Pequeno (Validação de Padrão)**
1. Escolher módulo pequeno (Tags, Profissões, Origens, ou Grupos de clientes)
2. Migrar para Application Layer
3. Criar UseCases, Commands, Queries
4. Atualizar Controller para usar Application
5. Validar build, DI e funcionamento

**Fase 3: Migrar Módulos Médios**
1. Migrar Customers
2. Migrar Agreements
3. Migrar DiscountTables
4. Validar cada migração

**Fase 4: Migrar Módulos Críticos (só após Application estável)**
1. Migrar Sales/PDV
2. Migrar Fiscal
3. Migrar Billing
4. Validar extensivamente

**Fase 5: Criar Workers Layer**
1. Criar projeto OticaSaas.Workers
2. Migrar workers fiscais
3. Migrar workers de cobrança
4. Migrar workers CRM
5. Configurar host/scheduler

**Fase 6: Padronizar Frontend**
1. Reorganizar features/ como self-contained
2. Mover componentes específicos para features/
3. Manter components/ apenas para globais
4. Isolar/remover mocks de produção

**Fase 7: Governança de Database**
1. Criar backend/database/seeds
2. Criar backend/database/manual-sql
3. Criar backend/database/maintenance
4. Criar backend/database/docs
5. Mover scripts SQL para estrutura organizada

### Regra de Ouro

**Primeiro criar o padrão, depois aplicar nos módulos críticos.**

Isso evita quebrar PDV, fiscal, assinatura e RBAC simultaneamente.
