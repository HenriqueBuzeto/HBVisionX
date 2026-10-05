# Ótica SaaS — ERP Multi-Tenant para Óticas

> **Status Oficial**: `v0.0.1 — Internal UAT (Homologação)`  
> **Classificação**: Repositório Privado Corporativo

Sistema integrado de gestão para óticas construído em arquitetura moderna e desacoplada, combinando frontend em **Next.js (App Router)** e backend em **ASP.NET Core (.NET 10 / C#)** com banco de dados relacional **PostgreSQL**.

---

## 1. Stack Tecnológica

- **Frontend**: Next.js 14, React 18, TypeScript, Tailwind CSS, TanStack Query, Radix UI, ActiveReportsJS 6.2.0.
- **Backend**: ASP.NET Core (.NET 10), C#, Entity Framework Core (PostgreSQL Provider), Bogus, FluentValidation, BCrypt.
- **Banco de Dados**: PostgreSQL 16+.
- **Qualidade & Testes**: Vitest (Frontend), xUnit + FluentAssertions + Testcontainers (Backend).
- **CI/CD**: GitHub Actions Quality Gate.

---

## 2. Estrutura do Repositório

```text
/
├── app/                  # Rotas da aplicação Next.js (App Router)
├── components/           # Componentes visuais desacoplados e design system
├── features/             # Módulos verticais por domínio (PDV, Cadastros, Comercial)
├── hooks/                # Hooks customizados e integração
├── lib/                  # Utilitários e helpers de infraestrutura frontend
├── backend/              # Clean Architecture em C#
│   ├── src/
│   │   ├── OticaSaas.Domain/         # Entidades, Enums e Regras de Negócio Puras
│   │   ├── OticaSaas.Application/    # Use Cases, Handlers, Commands e Queries
│   │   ├── OticaSaas.Infrastructure/ # EF Core DbContext, Mappings e Migrations
│   │   └── OticaSaas.Api/            # Controllers, Middlewares, DI e Program.cs
│   └── tests/
│       └── OticaSaas.Api.Tests/      # Suíte de testes de integração e domínio
├── docs/                 # Documentação canônica do sistema
│   ├── architecture/     # Decisões arquiteturais, roadmaps e certificações
│   ├── modules/          # Especificações detalhadas de cada módulo
│   ├── reporting/        # Matriz canônica de relatórios e cobertura analítica
│   ├── database/         # Dumps de diagnóstico e modelagens
│   ├── governance/       # Catálogo de permissões e governança RBAC
│   ├── release/          # Relatórios de auditoria e auditoria de release
│   └── archive/          # Artefatos históricos e descartáveis isolados
├── scripts/              # Scripts operacionais ativos
│   ├── database/         # Bootstrap de usuários e seeds
│   ├── maintenance/      # Verificações de integridade e rotinas
│   ├── testing/          # Suítes de homologação ponta a ponta
│   └── security/         # Varredura de credenciais e segredos
└── .github/              # Workflows de CI (GitHub Actions)
```

---

## 3. Pré-requisitos & Setup Local

### Pré-requisitos
- Node.js >= 20.x
- .NET SDK >= 10.0.100
- PostgreSQL 16+ ou Docker (para instâncias locais)

### Configuração de Ambiente
1. Copie o template seguro de variáveis de ambiente:
   ```bash
   cp .env.example .env.local
   ```
2. Assegure que as variáveis de backend e banco estejam devidamente apontadas no seu arquivo local ou variáveis de ambiente do sistema. **Nunca commite arquivos `.env*` reais.**

---

## 4. Banco de Dados & Migrations

- **Regra Permanente**: Migrations aplicadas são imutáveis. Toda evolução estrutural requer uma nova migration incremental via EF Core.
- **Executar Migrations**:
  ```bash
  dotnet ef database update \
    --project backend/src/OticaSaas.Infrastructure \
    --startup-project backend/src/OticaSaas.Api
  ```
- **Criar Nova Migration**:
  ```bash
  dotnet ef migrations add NomeDaMigration \
    --project backend/src/OticaSaas.Infrastructure \
    --startup-project backend/src/OticaSaas.Api
  ```

---

## 5. Execução do Sistema

### Backend
```bash
dotnet run --project backend/src/OticaSaas.Api --urls "http://localhost:7000"
```
Consulte [`docs/architecture/DEV_COMMANDS.md`](docs/architecture/DEV_COMMANDS.md) para todos os comandos avançados.

### Frontend
```bash
npm run dev
```
Acesse a aplicação no navegador em `http://localhost:3000`.

---

## 6. Comandos Oficiais de Teste & Validação

### Frontend
- **Typecheck**: `npm run typecheck` (`tsc --noEmit`)
- **Testes Unitários**: `npx vitest run`
- **Build de Produção**: `npm run build`

### Backend
- **Compilação**: `dotnet build backend/OticaSaas.sln`
- **Testes Completos**: `dotnet test backend/OticaSaas.sln`

---

## 7. Diretrizes de Segurança da Release

- **Segredos**: Credenciais reais nunca são versionadas no repositório. Toda configuração sensível deve ser injetada via variáveis de ambiente (`ENV`).
- **Seed Policy**:
  - `Production`: Demo Seed possui **Hard Deny** absoluto; mesmo com flag habilitada acidentalmente, o processo é abortado em startup.
  - `Staging`: Demo Seed opera exclusivamente com **Opt-In** consciente.
- **Fail-Fast**: Startups em ambientes Staging/Produção abortam imediatamente caso chaves críticas como `Jwt:SigningKey` estejam ausentes ou utilizando o valor de desenvolvimento.
- **CORS**: Habilitado dinamicamente para origens oficiais via `Cors:AllowedOrigins`.

---

## 8. Documentação & Release Notes

- Matriz canônica de relatórios: [`docs/reporting/REPORTING_FRONTEND_COVERAGE_MATRIX.md`](docs/reporting/REPORTING_FRONTEND_COVERAGE_MATRIX.md)
- Catálogo de Permissões: [`docs/governance/PERMISSION_CATALOG.md`](docs/governance/PERMISSION_CATALOG.md)
- Relatório de Auditoria e Hardening: [`docs/release/RELEASE_REPOSITORY_AUDIT.md`](docs/release/RELEASE_REPOSITORY_AUDIT.md)
- Histórico de versões: [`CHANGELOG.md`](CHANGELOG.md)
