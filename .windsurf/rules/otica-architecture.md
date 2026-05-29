# Otica SaaS Architecture Rules

## Visão do Projeto

Sistema ERP SaaS multi-tenant para óticas com arquitetura em camadas separadas.

## Stack

- **Frontend**: Next.js App Router, TypeScript, TailwindCSS, shadcn/ui
- **Backend**: ASP.NET Core Web API, EF Core, PostgreSQL/Npgsql
- **Banco**: PostgreSQL multi-tenant com tenant_id e branch_id
- **Autenticação**: JWT com cookies
- **Autorização**: RBAC baseado em perfis e permissões
- **Audit**: Logs obrigatórios para ações críticas

## Padrões Obrigatórios

### Multi-Tenant

- Todo endpoint backend DEVE filtrar por `tenant_id`
- Todo endpoint backend DEVE filtrar por `branch_id` quando aplicável
- Usar `TenantUserResolver` para obter tenant/branch do usuário atual
- NUNCA retornar dados de outro tenant
- NUNCA permitir acesso cross-tenant

### Branch/Filial

- Filiais são isoladas dentro do tenant
- Dados operacionais (vendas, caixa, estoque) são por branch
- Dados mestres (clientes, produtos, fornecedores) podem ser compartilhados ou por branch
- Validar branch_id em operações críticas

### RBAC

- Todo endpoint DEVE ter autorização
- Usar atributos `[Authorize]` com perfis ou permissões
- Validar permissões no backend (não apenas no frontend)
- Perfis: Admin, Gerente, Operador, etc.
- Permissões granulares: approve_discount, manage_fiscal, etc.

### Audit Logs

- Ações críticas DEVEM ser auditadas
- Registrar: usuário, tenant, branch, ação, dados anteriores, dados posteriores
- Tabela: audit_logs
- Ações auditadas: login, venda, cancelamento, alteração de preço, aprovação, etc.

### Camadas

**Frontend**:
- UI components (React/Next.js)
- API calls (fetch/axios)
- State management (context/hooks)
- NÃO deve ter lógica de negócio crítica
- NÃO deve tomar decisões fiscais/financeiras

**Backend**:
- Controllers: receber requests, chamar services
- Services: lógica de negócio
- Repositories: acesso a dados
- DTOs: transferência de dados
- Entities: domínio

## Módulos Críticos

### PDV (Ponto de Venda)
- Validação de caixa aberto
- Validação de estoque
- Validação de cliente bloqueado
- Validação de convênio ativo
- Aprovação de desconto
- Cálculo de comissão
- Emissão fiscal

### Fiscal
- NFC-e e NF-e
- Integração SEFAZ/Focus
- CSC (Código de Segurança do Contribuinte)
- Série e número
- NCM e CFOP
- Pagamentos válidos
- Cancelamento autorizado

### Financeiro
- Assinaturas e mensalidades
- Trial e grace period
- Bloqueio por inadimplência
- Webhook Asaas
- Cobranças duplicadas
- Competência

### Migração
- Staging tables
- Deduplicação
- Mapeamentos
- Idempotência
- Rollback

## Regras de Não Usar Mock

- NUNCA criar mock se existir endpoint real
- NUNCA transformar erro real em mock para "fazer compilar"
- NUNCA remover validação para "fazer funcionar"
- SEMPRE usar endpoint real ou criar endpoint adequado

## Regra de Não Mover Lógica Crítica para Frontend

- Lógica fiscal fica no backend
- Lógica financeira fica no backend
- Validações de negócio ficam no backend
- Frontend apenas exibe e coleta dados
- Backend valida tudo

## Validações Backend-First

- Backend valida tudo
- Frontend pode validar para UX, mas backend é a fonte da verdade
- Nunca confiar apenas em validação frontend
- Nunca confiar em dados enviados pelo frontend
