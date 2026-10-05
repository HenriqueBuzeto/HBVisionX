# Known Schema Mismatches

Este documento registra inconsistências históricas entre código e banco de dados que foram descobertas durante validações E2E.

**Propósito:** Documentar descobertas para evitar regressões em auditorias futuras.

---

## Entry 1: SalesStatus Enum Case Mismatch

**Discovered:** Sprint 8.1 (2026-06-02)  
**Status:** ✅ Fixed

### Code
**File:** `src/OticaSaas.Api/Enums/SaleStatus.cs`

```csharp
// Before (PascalCase - INCORRECT)
public enum SaleStatus
{
    Draft,
    Completed,
    Cancelled
}

// After (lowercase - CORRECT)
public enum SaleStatus
{
    draft,
    completed,
    cancelled
}
```

### Database
**Table:** `sales`  
**Constraint:** `ck_sales_sales_status`

```sql
CONSTRAINT ck_sales_status_valid CHECK (status IN ('draft','completed','cancelled'))
```

### Problem
- **Type:** Case mismatch
- **Impact:** `SaveChangesAsync` fails with PostgreSQL error 23514 when completing a sale
- **Root Cause:** Enum values in PascalCase ("Completed") vs database constraint expecting lowercase ('completed')
- **When Discovered:** E2E validation of complete sale flow

### Error Details
```
Npgsql.PostgresException (0x80004005): 23514: a nova linha da relação "sales" viola a restrição de verificação "ck_sales_sales_status"
```

### Fix Applied
Changed enum values from PascalCase to lowercase to match database CHECK constraint.

### Files Updated
1. `SaleStatus.cs` - Changed enum values to lowercase
2. `SaleDraftService.cs` - Updated enum usages
3. `SaleCancellationService.cs` - Updated enum usages
4. `SaleCompletionService.cs` - Updated enum usages
5. `SaleCancellationServiceTests.cs` - Updated test enum usages

### Validation
- ✅ Build successful
- ✅ Complete sale returns 200 OK
- ✅ Stock deduction validated
- ✅ Idempotency validated

### Lessons Learned
- Schema mismatches between code and database only appear during full E2E validation
- Always validate enum values match database CHECK constraints
- Case sensitivity matters in PostgreSQL string comparisons

---

## Entry 2: Product Enterprise Evolution Schema Drift & Self-Healing Anti-Pattern

**Discovered:** Post-Gate 8 Homologation (2026-09-30)  
**Status:** ✅ Fixed (Architectural Remediation & Canonically Applied)

### Code / Context
- **Migration File:** `backend/src/OticaSaas.Infrastructure/Migrations/20260924173323_ProductEnterpriseEvolution.cs`
- **Controller Impacted:** `backend/src/OticaSaas.Api/Controllers/CatalogController.cs`
- **Startup:** `backend/src/OticaSaas.Api/Program.cs`

### Database
- **History Table:** `__ef_migrations_history`
- **Tables Affected:** `frames` (`shape_id`, `gender_id`, `mount_type_id`, `primary_color_id`), `lenses` (`manufacturer_id`, `line_id`, `design_id`, `material_id`, `refractive_index_id`), `sale_items` (snapshot columns).

### Problem & Symptoms
1. **Symptom:** Runtime error `42703 (coluna shape_id não existe)` ao consultar produto ótico via `GET /api/catalog/products/{id}`.
2. **Anti-pattern Introduced Initially:** Bloco `catch (Npgsql.PostgresException ex) when (ex.SqlState == "42703")` no `CatalogController` executando `ALTER TABLE frames ADD COLUMN IF NOT EXISTS shape_id ...` em runtime.
3. **The Silent Desync:** `20260924173323_ProductEnterpriseEvolution` já constava registrada em `__ef_migrations_history`, mas colunas e constraints correspondentes não existiam no PostgreSQL. O EF Core assumia que a migration já estava 100% aplicada e nunca tentava re-executá-la no boot.

### Root Cause Analysis (RCA)
O EF Core armazena apenas identificadores em `__ef_migrations_history` (sem checksum/hash do arquivo C# correspondente). O descompasso decorreu de uma das seguintes causas em ambiente de desenvolvimento:
- Edição do arquivo da migration C# após execução parcial em banco compartilhado/local;
- Manipulação/inserção avulsa do registro na `__ef_migrations_history`;
- Interrupção de transação DDL intermediária em conjunto com migrations adjacentes (`20260924164000` e `20260924173323`).

### Fix Applied
1. **Remoção de Anti-Pattern:** Eliminado todo e qualquer runtime DDL, `ExecuteSqlRawAsync` e captura de `42703` de controllers HTTP.
2. **Purga e Alinhamento:** Remoção do estado parcial inconsistente e reexecução limpa da migration canônica oficial via `dotnet ef database update`.
3. **Startup Fail-Fast:** `Program.cs` agora audita e registra detalhadamente migrations aplicadas e pendentes, falhando imediatamente a subida do serviço se `MigrateAsync()` falhar, prevenindo tráfego sobre schema inconsistente.

### Regras Permanentes de Engenharia (Imutabilidade de Migrations)
1. **Migrations EF aplicadas são IMUTÁVEIS:** Nunca alterar o código C# de uma migration após ela ter sido executada em qualquer banco compartilhado ou de homologação.
2. **Evoluções Incrementais:** Se uma entidade ou tabela precisar de nova coluna, constraint ou índice, criar uma nova migration incremental, mesmo com nomes semelhantes.
3. **Zero DDL em Runtime:** Nenhuma requisição HTTP ou Controller tem permissão de executar comandos DDL (`ALTER TABLE`, `CREATE TABLE`).
4. **Tríade de Defesa:** Startup fail-fast + Migrations imutáveis + Schema checks em pipeline.

---

## Template for Future Entries

```markdown
## Entry [N]: [Title]

**Discovered:** Sprint [X.Y] (YYYY-MM-DD)  
**Status:** [Fixed/Pending]

### Code
**File:** [path]

```csharp
// Code snippet
```

### Database
**Table:** [table_name]  
**Constraint/Column:** [name]

```sql
-- SQL snippet
```

### Problem
- **Type:** [case mismatch / type mismatch / missing column / etc]
- **Impact:** [description]
- **Root Cause:** [description]
- **When Discovered:** [context]

### Error Details
```
Error message
```

### Fix Applied
[description]

### Files Updated
[list of files]

### Validation
[list of validations]

### Lessons Learned
[key takeaways]
```
