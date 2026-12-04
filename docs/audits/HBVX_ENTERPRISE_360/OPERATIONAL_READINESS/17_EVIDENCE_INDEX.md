# 17 — ÍNDICE DE EVIDÊNCIAS E RASTREABILIDADE TÉCNICA

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026

---

## 1. ÍNDICE DE EVIDÊNCIAS DE CÓDIGO E TESTES

Este índice fornece a rastreabilidade direta entre as afirmações do relatório de auditoria e os arquivos reais do repositório:

### 1.1. Idempotência e Concorrência na Finalização de Vendas
- **Código C#:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs:44-75`
  - Uso de transação explícita: `Database.BeginTransactionAsync()`.
  - Checagem de chave: `_dbContext.SaleIdempotencies.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == key)`.
  - Bloqueio pessimista de linha: `SELECT * FROM sales WHERE tenant_id = {tenantId} AND id = {saleId} AND deleted_at IS NULL FOR UPDATE`.
- **Tabela e Restrição Física:** `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/SaleIdempotencyConfiguration.cs:19-21`
  - Unique Index: `ux_sale_idempotency_tenant_key` sobre `(tenant_id, idempotency_key)`.
- **BFF de Finalização:** `app/api/sales/[id]/complete/route.ts:1-23`
  - Rota de repasse ao backend C#.

### 1.2. Estoque Enterprise V3 e Kardex Auditável
- **Configuração de Concorrência:** `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/StockBalanceConfiguration.cs`
  - Unique Constraint sobre `(tenant_id, branch_id, product_id)`.
- **Dedução Atômica de Saldo:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs:367-372`
  - Bloqueio de linha: `SELECT * FROM stock_balances WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {productId} FOR UPDATE`.
- **Histórico e Testes:** `backend/tests/OticaSaas.Api.Tests/Stock/`
  - 142 testes automatizados cobrindo movimentações, transferências com divergência e custo médio.

### 1.3. Ordem de Serviço Óptica e Snapshots de Lentes
- **Configuração da Entidade:** `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/OS/OpticalServiceOrderConfiguration.cs:24-58`
  - Snapshots de prescrição: esférico, cilíndrico, eixo, adição, prisma, DNP e altura.
  - OCC Token: `builder.Property(x => x.Version).IsConcurrencyToken()`.

### 1.4. Execução das Suítes de Testes
- **Backend .NET 10 (815 testes):**
  - Registro de saída do comando `dotnet test`: 814 aprovados, 1 falha em `CleanDatabaseHomologationE2ETests.cs:171`.
- **Frontend Vitest (82 testes):**
  - Registro de saída do comando `npm test -- --run`: 82 testes aprovados em 17 suítes.

---

## 2. REPOSITÓRIO GIT E INTEGRIDADE DO SNAPSHOT

- **Commit de Preservação:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Branch:** `audit/snapshot-commit-2026-10-22`
- **Status:** Snapshot limpo e preservado no repositório local. Nenhuma modificação destrutiva ou refatoração silenciosa foi executada durante o processo de auditoria.
