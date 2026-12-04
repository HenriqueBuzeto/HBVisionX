# EVIDÊNCIA DO GATE 03 — MODO CONFIANÇA: CONCORRÊNCIA E TRANSAÇÃO POSTGRESQL

**Data/Hora da Auditoria:** 22/10/2026 15:28  
**Status do Gate:** **CONFIRMED_DEFECT (P1 Concorrência — Verificação por AnyAsync sem Lock Pessimista ou Transação com Isolamento Serializável)**  
**Arquivo Afetado:** `backend/src/OticaSaas.Application/Services/Admin/AdminTrustReleaseService.cs:97-135`

---

## 1. COMPROVAÇÃO TÉCNICA DO DEFEITO DE CONCORRÊNCIA

A análise do método `GrantTrustReleaseAsync` revelou:
1. Linha 97-111:
   ```csharp
   var hasActive = await _dbContext.TrustReleases.AnyAsync(r => r.TenantId == tenantId && r.Status == "active", cancellationToken);
   var alreadyGrantedRecently = await _dbContext.TrustReleases.AnyAsync(r => r.TenantId == tenantId && (r.CreatedAt >= startOfMonth || r.CreatedAt >= thirtyDaysAgo), cancellationToken);
   ```
2. **Causa Raiz:** A consulta é executada em nível de isolamento padrão (Read Committed) do PostgreSQL **sem bloqueio de linha pessimista (`FOR UPDATE`) e sem uma transação explícita que serializa o tenant**.
3. **Janela de Condição de Corrida (Race Condition):** Se dois administradores (ou duas requisições concorrentes disparadas por duplo clique na UI) chamarem `GrantTrustReleaseAsync` exatamente no mesmo milissegundo:
   - Ambas as conexões executam o `AnyAsync` ao mesmo tempo e ambas recebem `false`.
   - Ambas prosseguem, criam duas instâncias de `TrustRelease` com status `active` e chamam `SaveChangesAsync`.
   - Como não há uma restrição única parcial no banco (`CREATE UNIQUE INDEX ... WHERE status = 'active'`), **duas liberações em confiança são persistidas simultaneamente para o mesmo tenant**, violando a regra de negócio de concessão única.

---

## 2. ESTRATÉGIA DE CORREÇÃO PROPOSTA (AWAITING_DIRECTOR_APPROVAL)

**Estratégia Recomendada:**
1. Adicionar uma transação explícita com `SELECT ... FOR UPDATE` no registro da tabela `Tenants` no início do método `GrantTrustReleaseAsync`, garantindo que apenas uma requisição por vez possa avaliar e modificar o estado de confiança daquele tenant.
2. Adicionar uma Migration do EF Core com índice parcial único no PostgreSQL:
   ```sql
   CREATE UNIQUE INDEX "IX_TrustReleases_TenantId_Active" ON "TrustReleases" ("TenantId") WHERE "Status" = 'active';
   ```
   Isso garante proteção física tanto em nível de aplicação quanto no banco de dados.

**Status:** `AWAITING_DIRECTOR_APPROVAL`.
