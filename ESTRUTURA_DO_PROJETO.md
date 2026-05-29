# Estrutura do Projeto

## Visão Geral

O Otica SaaS é um sistema ERP multi-tenant para óticas, construído com:
- **Frontend**: Next.js 14 (React) com TypeScript
- **Backend**: ASP.NET Core 8 (C#)
- **Banco de Dados**: PostgreSQL
- **IA/Engenharia**: Sistema de engenharia assistida por IA (`.dev-agents/`)

O sistema segue arquitetura de domínio limpo (Clean Architecture) com separação clara entre API, Domain e Infrastructure.

## Estrutura de Pastas

```
otica system/
├── app/                                    # Frontend Next.js App Router
│   ├── (app)/                            # Rotas de aplicação
│   │   ├── administracao/                # Módulo de administração
│   │   ├── cadastros/                   # Módulo de cadastros
│   │   ├── clientes/                    # Módulo de clientes
│   │   ├── layout.tsx                   # Layout do app
│   │   └── page.tsx                     # Página inicial
│   ├── (auth)/                          # Rotas de autenticação
│   │   ├── access/                      # Acesso
│   │   ├── forgot-password/             # Recuperação de senha
│   │   ├── login/                       # Login
│   │   └── layout.tsx                   # Layout de auth
│   ├── (pdv)/                           # Rotas do PDV
│   │   └── pdv/                         # Ponto de Venda
│   ├── api/                             # API Routes Next.js
│   │   ├── _access/                     # Endpoints de acesso
│   │   ├── _finance/                    # Endpoints financeiros
│   │   ├── _proxy/                      # Endpoints proxy
│   │   └── [outros módulos]
│   ├── globals.css                      # Estilos globais
│   ├── layout.tsx                       # Layout raiz
│   ├── page.tsx                         # Página raiz
│   ├── middleware.ts                    # Middleware Next.js
│   └── next-env.d.ts                    # Tipos Next.js
│
├── backend/                              # Backend ASP.NET Core
│   ├── src/                             # Código fonte
│   │   ├── OticaSaas.Api/               # Camada de API
│   │   │   ├── AI/                      # Serviços de IA
│   │   │   ├── Attributes/              # Atributos personalizados
│   │   │   ├── Billing/                 # Módulo de cobrança
│   │   │   ├── Common/                  # Classes comuns
│   │   │   ├── Constants/               # Constantes do sistema
│   │   │   ├── Contracts/               # Contratos/DTOs
│   │   │   ├── Controllers/             # Controladores API
│   │   │   ├── Enums/                   # Enumerações
│   │   │   ├── Exceptions/              # Exceções customizadas
│   │   │   ├── Extensions/              # Extensions C#
│   │   │   ├── Fiscal/                  # Módulo fiscal
│   │   │   ├── Mappers/                 # Mappers (AutoMapper)
│   │   │   ├── Middleware/              # Middleware ASP.NET
│   │   │   ├── Options/                 # Options pattern
│   │   │   ├── Program.cs               # Entry point
│   │   │   ├── Properties/              # Propriedades do projeto
│   │   │   ├── Security/                # Módulo de segurança
│   │   │   ├── Services/                # Serviços de aplicação
│   │   │   ├── WhatsApp/                # Integração WhatsApp
│   │   │   ├── appsettings.json         # Configurações
│   │   │   ├── appsettings.Development.json
│   │   │   ├── all_migrations.sql       # Todas as migrations
│   │   │   ├── migration.sql            # Migration atual
│   │   │   ├── migration_full.sql       # Migration completa
│   │   │   └── OticaSaas.Api.csproj     # Projeto API
│   │   │
│   │   ├── OticaSaas.Domain/            # Camada de Domínio
│   │   │   ├── Entities/                # Entidades de domínio
│   │   │   ├── CrmEvents.cs             # Eventos de CRM
│   │   │   └── OticaSaas.Domain.csproj  # Projeto Domain
│   │   │
│   │   └── OticaSaas.Infrastructure/    # Camada de Infraestrutura
│   │       ├── Migrations/              # Migrations EF Core
│   │       ├── Persistence/              # Persistência (DbContext)
│   │       └── OticaSaas.Infrastructure.csproj
│   │
│   ├── tests/                           # Testes do backend
│   │   └── OticaSaas.Api.Tests/         # Testes da API
│   │
│   ├── OticaSaas.sln                     # Solution Visual Studio
│   ├── OticaSaas.slnx                    # Solution VS 2022
│   ├── SEED_README.md                   # Documentação de seed
│   ├── apply_seller_profile_fields.sql   # Script de seller profiles
│   ├── apply_seller_profile_to_sale.sql  # Script de seller na venda
│   ├── global.json                       # SDK global
│   ├── mark_migration_applied.sql        # Marcar migration aplicada
│   ├── run_seed.bat                      # Batch para rodar seed
│   ├── seed_combined.sql                 # Seed combinado
│   ├── seed_database.sql                # Seed do banco
│   ├── seed_part1.sql                   # Seed parte 1
│   ├── seed_part2.sql                   # Seed parte 2
│   ├── seed_part3.sql                   # Seed parte 3
│   ├── seed_part4.sql                   # Seed parte 4
│   ├── seed_rbac_permissions.sql        # Seed RBAC
│   ├── seed_simple.sql                  # Seed simples
│   ├── verify_seed.bat                   # Batch para verificar seed
│   └── verify_seed.sql                   # SQL para verificar seed
│
├── components/                           # Componentes React compartilhados
│   ├── PermissionAccordion.tsx          # Accordion de permissões
│   ├── PermissionCheckbox.tsx           # Checkbox de permissão
│   ├── RoleSelectionTab.tsx             # Tab de seleção de roles
│   ├── UserPermissionsTab.tsx           # Tab de permissões de usuário
│   ├── withPermission.tsx               # HOC de permissão
│   ├── auth/                            # Componentes de autenticação
│   ├── background/                      # Componentes de background
│   ├── billing/                         # Componentes de cobrança
│   ├── data-display/                    # Componentes de display de dados
│   ├── feedback/                        # Componentes de feedback
│   ├── form/                            # Componentes de formulário
│   ├── layout/                          # Componentes de layout
│   ├── onboarding/                      # Componentes de onboarding
│   ├── optical/                         # Componentes específicos ópticos
│   ├── pdv/                             # Componentes do PDV
│   ├── providers/                       # Providers React
│   ├── registry/                        # Componentes de registro
│   ├── search/                          # Componentes de busca
│   ├── second-screen/                   # Componentes de segunda tela
│   ├── settings/                        # Componentes de configurações
│   ├── status/                          # Componentes de status
│   └── ui/                              # Componentes UI base (shadcn/ui)
│
├── features/                             # Features organizadas por módulo
│   ├── admin/                           # Módulo de administração
│   ├── conditional/                     # Módulo condicional
│   ├── crm/                             # Módulo CRM
│   ├── customers/                       # Módulo de clientes
│   ├── dashboard/                       # Módulo de dashboard
│   ├── pdv/                             # Módulo PDV
│   ├── plans/                           # Módulo de planos
│   └── registry/                        # Módulo de registro
│
├── lib/                                 # Bibliotecas compartilhadas
│   ├── apiFetch.ts                      # Cliente API fetch
│   ├── auth/                            # Bibliotecas de autenticação
│   ├── cadastros/                       # Bibliotecas de cadastros
│   ├── debugRedirect.ts                 # Debug de redirecionamento
│   ├── domain/                          # Bibliotecas de domínio
│   ├── finance/                         # Bibliotecas financeiras
│   ├── page-context.ts                  # Contexto de página
│   ├── storage.ts                       # Biblioteca de storage
│   ├── storageKeys.ts                   # Chaves de storage
│   └── utils.ts                         # Utilitários
│
├── hooks/                               # Hooks React personalizados
│   ├── use-mobile.ts                    # Hook de mobile
│   ├── usePermissions.ts                # Hook de permissões
│   └── useUserPermissions.ts            # Hook de permissões de usuário
│
├── services/                            # Serviços frontend
│   ├── authService.ts                   # Serviço de autenticação
│   └── permissionsService.ts            # Serviço de permissões
│
├── types/                               # Tipos TypeScript compartilhados
│   └── permissions.ts                   # Tipos de permissões
│
├── utils/                               # Utilitários
│   └── cn.ts                            # Class names utility
│
├── .dev-agents/                         # Sistema de Engenharia Assistida por IA
│   ├── README.md                        # Documentação do sistema
│   ├── agents/                          # Agentes de IA
│   ├── analytics/                       # Analytics de engenharia
│   ├── command/                         # Comandos do sistema
│   ├── config/                          # Configurações
│   ├── core/                            # Camada core do sistema
│   ├── dashboard/                       # Dashboard legado
│   ├── dashboard-next/                  # Dashboard Next.js
│   ├── docs/                            # Documentação interna
│   ├── git-intelligence/                # Inteligência Git
│   ├── intelligence/                    # Camada de inteligência
│   ├── mcp/                             # MCP (Model Context Protocol)
│   ├── pre-deploy/                      # Pré-deploy
│   ├── prompts/                         # Prompts de IA
│   ├── protection/                      # Camada de proteção
│   ├── quality-gates/                   # Quality Gates
│   ├── runtime/                         # Inteligência Runtime
│   ├── scripts/                         # Scripts de automação
│   ├── server/                          # Servidor local
│   ├── shared/                          # Tipos compartilhados
│   ├── snapshots/                       # Snapshots do estado
│   ├── storage/                         # Storage do sistema
│   └── timeline/                        # Timeline de engenharia
│
├── ai-service/                          # Serviço de IA (Python/FastAPI)
│   ├── app/                             # Aplicação FastAPI
│   ├── .env.example                     # Exemplo de .env
│   ├── README.md                        # Documentação
│   └── requirements.txt                 # Dependências Python
│
├── analytics/                           # Analytics do sistema
│   └── [arquivos de analytics]
│
├── docs/                                # Documentação geral
│   └── archive/                         # Documentação arquivada
│
├── database/                            # Scripts de banco de dados
│
├── scripts/                             # Scripts de automação
│
├── infra/                              # Infraestrutura
│
├── frontend/                           # Frontend (vazio/legado)
│
├── ecommerce/                          # E-commerce (vazio/futuro)
│
├── .storage/                            # Storage local do sistema
│   ├── access/                          # Storage de acesso
│   ├── finance/                         # Storage financeiro
│   └── registry/                        # Storage de registro
│
├── .windsurf/                           # Configurações Windsurf
│   └── workflows/                       # Workflows Windsurf
│
├── .vscode/                             # Configurações VS Code
│   └── settings.json                    # Settings do workspace
│
├── .editorconfig                        # Configurações de editor
├── .env                                 # Variáveis de ambiente
├── .env.local                           # Variáveis locais
├── .eslintrc.json                       # Configurações ESLint
├── .gitignore                           # Arquivos ignorados pelo Git
├── components.json                      # Configuração shadcn/ui
├── docker-compose.yml                   # Compose Docker
├── DEV_COMMANDS.md                      # Comandos de desenvolvimento
├── FRONTEND_BUILD_FIX.md                # Fix de build frontend
├── FUTURE_RBAC_REBUILD_CHECKLIST.md     # Checklist RBAC
├── README.md                            # README do projeto
├── REMOVE_RBAC_PLANO.md                 # Documentação RBAC
├── TECHNICAL_DEBT.md                    # Dívida técnica
├── middleware.ts                        # Middleware Next.js
├── next.config.mjs                      # Configurações Next.js
├── package.json                         # Dependências NPM
├── package-lock.json                    # Lock de dependências
├── permissions.json                     # Permissões do sistema
├── postcss.config.js                    # Configurações PostCSS
├── profile-permissions.json             # Permissões de perfil
├── tailwind.config.js                   # Configurações Tailwind
├── tsconfig.json                        # Configurações TypeScript
└── tsconfig.tsbuildinfo                 # Cache TypeScript
```

## Frontend

O frontend é construído com **Next.js 14** usando App Router, TypeScript e Tailwind CSS.

### Estrutura Principal
- **app/**: Rotas do Next.js App Router
  - **(app)/**: Rotas de aplicação (dashboard, cadastros, clientes)
  - **(auth)/**: Rotas de autenticação (login, esqueci senha)
  - **(pdv)/**: Rotas do Ponto de Venda
  - **api/**: API Routes do Next.js

### Componentes
- **components/**: Componentes React compartilhados
  - **ui/**: Componentes base do shadcn/ui
  - **auth/**: Componentes de autenticação
  - **pdv/**: Componentes específicos do PDV
  - **optical/**: Componentes específicos de ótica

### Features
- **features/**: Features organizadas por módulo
  - **admin/**: Módulo de administração
  - **crm/**: Módulo CRM
  - **customers/**: Módulo de clientes
  - **pdv/**: Módulo PDV
  - **dashboard/**: Módulo de dashboard

### Bibliotecas Compartilhadas
- **lib/**: Bibliotecas utilitárias
  - **apiFetch.ts**: Cliente API
  - **auth/**: Bibliotecas de autenticação
  - **finance/**: Bibliotecas financeiras
  - **storage.ts**: Gerenciamento de storage

### Hooks
- **hooks/**: Hooks React personalizados
  - **usePermissions.ts**: Hook de permissões
  - **useUserPermissions.ts**: Hook de permissões de usuário

## Backend

O backend é construído com **ASP.NET Core 8** seguindo arquitetura de domínio limpo (Clean Architecture).

### Camadas
- **OticaSaas.Api**: Camada de API (Controllers, DTOs, Services)
- **OticaSaas.Domain**: Camada de Domínio (Entities, Value Objects)
- **OticaSaas.Infrastructure**: Camada de Infraestrutura (DbContext, Migrations)

### Módulos Principais
- **Billing/**: Módulo de cobrança
- **Fiscal/**: Módulo fiscal
- **Security/**: Módulo de segurança
- **WhatsApp/**: Integração WhatsApp
- **AI/**: Serviços de IA

### Migrations
- **Migrations/**: Migrations do Entity Framework Core
- Scripts SQL na raiz do backend para seed e migrations manuais

## Banco de Dados / Migrations

### Backend Migrations
- **backend/src/OticaSaas.Infrastructure/Migrations/**: Migrations EF Core
- **backend/*.sql**: Scripts SQL para seed e migrations manuais

### Scripts de Seed
- **seed_database.sql**: Seed do banco de dados
- **seed_part1.sql** a **seed_part4.sql**: Seed dividido em partes
- **seed_rbac_permissions.sql**: Seed de permissões RBAC
- **run_seed.bat**: Batch para executar seed

## Configurações

### Frontend
- **.env**: Variáveis de ambiente
- **.env.local**: Variáveis locais
- **next.config.mjs**: Configurações Next.js
- **tailwind.config.js**: Configurações Tailwind
- **tsconfig.json**: Configurações TypeScript

### Backend
- **backend/src/OticaSaas.Api/appsettings.json**: Configurações da API
- **backend/src/OticaSaas.Api/appsettings.Development.json**: Configurações de desenvolvimento
- **backend/global.json**: SDK global

### Outros
- **.editorconfig**: Configurações de editor
- **.eslintrc.json**: Configurações ESLint
- **components.json**: Configuração shadcn/ui
- **docker-compose.yml**: Compose Docker

## Scripts e Automações

### Backend
- **backend/run_seed.bat**: Executar seed do banco
- **backend/verify_seed.bat**: Verificar seed

### Dev-Agents
- **.dev-agents/scripts/**: Scripts de automação do sistema de IA
- **.dev-agents/package.json**: Scripts NPM do sistema de IA

## Documentações Existentes

### Raiz
- **README.md**: README do projeto
- **DEV_COMMANDS.md**: Comandos de desenvolvimento
- **FRONTEND_BUILD_FIX.md**: Fix de build frontend
- **FUTURE_RBAC_REBUILD_CHECKLIST.md**: Checklist RBAC
- **REMOVE_RBAC_PLANO.md**: Documentação RBAC
- **TECHNICAL_DEBT.md**: Dívida técnica

### Backend
- **backend/SEED_README.md**: Documentação de seed

### Dev-Agents
- **.dev-agents/README.md**: Documentação do sistema de IA

### AI Service
- **ai-service/README.md**: Documentação do serviço de IA

### Docs
- **docs/archive/**: Documentação arquivada

## Observações Importantes

### Multi-Tenant
O sistema é multi-tenant com isolamento por `tenant_id` e `branch_id`.

### RBAC
O sistema possui um sistema RBAC completo com permissões granulares.

### Dev-Agents
O `.dev-agents/` contém um sistema de engenharia assistida por IA que:
- Monitora logs
- Detecta problemas
- Classifica eventos por módulo
- Correlaciona incidentes
- Calcula riscos
- Recomenda workflows automaticamente
- Gera prompts técnicos

O sistema NÃO altera código automaticamente - todas as alterações requerem aprovação humana.

### Ignorar
As seguintes pastas são ignoradas desta documentação por serem geradas automaticamente ou muito pesadas:
- **node_modules/**: Dependências NPM
- **.next/**: Build do Next.js
- **.git/**: Controle de versão
- **bin/**: Binários compilados
- **obj/**: Objetos compilados
- **dist/**: Distribuição
- **build/**: Build
- **coverage/**: Cobertura de testes

## Como manter este documento atualizado

Sempre que novas pastas, módulos ou arquivos importantes forem criados no projeto, esta documentação deve ser atualizada para refletir a estrutura real do sistema.

**Recomendações:**
1. Atualizar ao adicionar novos módulos principais
2. Atualizar ao reorganizar a estrutura de pastas
3. Atualizar ao adicionar novas configurações globais
4. Revisar periodicamente para garantir precisão
5. Manter a consistência no formato e nomenclatura

**Processo de atualização:**
1. Faça uma varredura nas pastas principais
2. Identifique mudanças significativas
3. Atualize a seção correspondente
4. Adicione comentários explicativos para novas pastas/arquivos
5. Revise a formatação e consistência
