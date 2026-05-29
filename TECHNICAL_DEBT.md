# Technical Debt - Ótica SaaS

Análise realizada em 18/05/2026 seguindo checklist de auditoria de arquitetura ERP.

## ✅ Pontos Fortes

O projeto tem uma base sólida em várias áreas críticas:

- **Soft Delete**: Implementado em todas as tabelas principais (DeletedAt)
- **Tenant Isolation**: TenantId em todas as queries, sem vazamento entre empresas
- **Transações Financeiras**: Operações compostas usam transações explícitas com rollback
- **Idempotência**: Implementada em vendas (SaleIdempotency) para evitar double-click
- **Lock de Estoque**: FOR UPDATE para evitar race conditions
- **Refresh Token**: Rotação e revogação implementadas corretamente
- **Audit Log**: Implementado com AuditSanitizer para dados sensíveis
- **Timezone**: DateTimeOffset.UtcNow usado consistentemente
- **DTOs**: Separação correta entre entidades e DTOs
- **FKs**: ON DELETE RESTRICT em dados financeiros (evita CASCADE)

---

## 🚨 Problemas Críticos (Corrigir antes de qualquer deploy)

### 1. CPF em Audit Logs
**Arquivo**: `OticaSaas.Api/Controllers/CustomersController.cs` (linha 202)

**Problema**: CPF é logado no audit log sem sanitização:
```csharp
after: new { entity.Id, entity.Name, entity.Cpf, entity.Phone, entity.Email, entity.CustomerType }
```

**Risco**: Dados sensíveis (CPF) expostos em logs podem violar LGPD e comprometer privacidade.

**Correção**: Usar AuditSanitizer que já existe no projeto para remover CPF dos logs:
```csharp
after: AuditSanitizer.Sanitize(new { entity.Id, entity.Name, entity.Cpf, entity.Phone, entity.Email, entity.CustomerType })
```

**Prioridade**: ALTA

---

## ⚠️ Problemas Importantes (Corrigir no próximo ciclo)

### 2. Magic Strings para Status
**Arquivos**: `SaleService.cs`, `CampaignService.cs`, `DemoDataService.cs`, `AdminDataMigrationsController.cs`

**Problema**: Status hardcoded como strings ("draft", "completed", "cancelled", "open", etc):
```csharp
Status = "draft"
string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase)
```

**Risco**: Erros de digitação, difícil refatorar, sem type-safety.

**Correção**: Criar enums ou constantes:
```csharp
public static class SaleStatus
{
    public const string Draft = "draft";
    public const string Completed = "completed";
    public const string Cancelled = "cancelled";
}

// Uso
Status = SaleStatus.Draft
string.Equals(sale.Status, SaleStatus.Completed, StringComparison.OrdinalIgnoreCase)
```

**Prioridade**: MÉDIA

---

### 3. Valores Hardcoded para Expiração de Tokens
**Arquivo**: `OticaSaas.Api/Controllers/AuthController.cs` (linhas 389, 517, 673, 771)

**Problema**: Expiração de refresh token hardcoded:
```csharp
var refreshExpSeconds = 60 * 60 * 24 * 14; // 14 dias
var refreshExpSeconds = request.RememberMe ? 60 * 60 * 24 * 14 : 60 * 60 * 24;
```

**Risco**: Difícil alterar configurações sem recompilar, não flexível para diferentes ambientes.

**Correção**: Mover para appsettings.json:
```json
{
  "Jwt": {
    "RefreshTokenExpirationDays": 14,
    "RefreshTokenExpirationDaysShort": 1
  }
}
```

```csharp
var refreshDays = request.RememberMe 
    ? _configuration["Jwt:RefreshTokenExpirationDays"] 
    : _configuration["Jwt:RefreshTokenExpirationDaysShort"];
var refreshExpSeconds = 60 * 60 * 24 * int.Parse(refreshDays);
```

**Prioridade**: MÉDIA

---

### 4. Código Duplicado - IsUniqueViolation
**Arquivos**: 6 arquivos (SaleService.cs, CustomersController.cs, CustomerAgreementsController.cs, CustomerAgreementLinksController.cs, DiscountTablesController.cs, FiscalSeriesController.cs)

**Problema**: Método IsUniqueViolation duplicado em múltiplos controllers/services:
```csharp
private static bool IsUniqueViolation(DbUpdateException exception, string constraintName)
{
    return exception.InnerException is PostgresException pg &&
           pg.SqlState == PostgresErrorCodes.UniqueViolation &&
           string.Equals(pg.ConstraintName, constraintName, StringComparison.Ordinal);
}
```

**Risco**: Manutenção difícil, inconsistências se precisar alterar lógica.

**Correção**: Criar helper estático em classe compartilhada:
```csharp
// OticaSaas.Api/Common/DbExceptionHelper.cs
public static class DbExceptionHelper
{
    public static bool IsUniqueViolation(DbUpdateException exception, string constraintName)
    {
        return exception.InnerException is PostgresException pg &&
               pg.SqlState == PostgresErrorCodes.UniqueViolation &&
               string.Equals(pg.ConstraintName, constraintName, StringComparison.Ordinal);
    }
}
```

**Prioridade**: MÉDIA

---

### 5. Não usa ProblemDetails (RFC 7807) - MIGRAÇÃO EM PROGRESSO
**Status**: Infraestrutura criada, controllers críticos migrados, restante documentado abaixo

**Implementação Concluída**:
- Middleware global `GlobalExceptionHandlerMiddleware.cs` capturando todas as exceções
- Exceções customizadas: `ValidationException`, `NotFoundException`, `ConflictException`
- traceId usando `Activity.Current?.Id` para correlação com logs
- Controllers críticos migrados:
  - ✅ AuthController (segurança - autenticação/registro)
  - ✅ SalesController (financeiro - vendas)
  - ✅ AdminUsersController (segurança - usuários/permissões)
  - ✅ StockController (operacional - estoque)
  - ✅ FinanceCashSessionsController (financeiro - caixa)
  - ✅ FiscalDocumentCancelController (fiscal - cancelamento NFC-e)
  - ✅ CustomersController (parcialmente - validações)

**Controllers Restantes - Migração Pendente**:
- WebhookController.cs (linha 29, 36)
- SettingsEffectiveController.cs (linha 28, 38)
- FiscalSettingsController.cs (linha 51-59, 63)
- FiscalSeriesController.cs (linha 57-59)
- FiscalProviderSettingsController.cs (linha 49)
- FiscalNfceController.cs (linha 40)
- FiscalJobsController.cs (linha 82)
- FiscalCertificatesController.cs (linha 55-57)
- DoctorsController.cs (linha 66, 112)
- DiscountTablesController.cs (linha 98, 159)
- DiscountApprovalController.cs (linha 51, 56, 61, 163, 168, 173)
- CustomerCreditLimitsController.cs (linha 86)
- CustomerAgreementsController.cs (linha 98, 159)
- CustomerBlocksController.cs (linha 95)
- CustomerAgreementLinksController.cs (linha 67, 141)
- CrmController.cs (linha 123, 702, 718, 951)
- CompanyProfileController.cs (linha 83, 87, 97, 102, 112, 190, 212, 226, 231, 240, 256, 351)
- CommissionsController.cs (linha 74, 96, 109, 127, 134, 142, 159, 183, 255, 288, 319)
- AdminGroupsController.cs (linha 364, 365)
- AdminSecurityPoliciesController.cs (linha 137, 163)
- AdminPermissionsController.cs (linha 154)
- AdminSessionsController.cs (linha 150)
- AdminDataMigrationsController.cs (linhas 513, 753, 857, 985, 1150, 1196, 1587, 1814, 2015, 2153)

**Padrão de Migração**:
```csharp
// Antes
return BadRequest(new { message = "Nome é obrigatório." });
return NotFound(new { message = "Recurso não encontrado." });
return Conflict(new { message = "CPF já cadastrado." });

// Depois
throw new ValidationException("Nome é obrigatório.");
throw new NotFoundException("Recurso não encontrado.");
throw new ConflictException("CPF já cadastrado.");
```

**Prioridade**: MÉDIA (controllers críticos concluídos, restante pode ser migrado incrementalmente)

---

### 6. God Service - SaleService
**Arquivo**: `OticaSaas.Api/Services/SaleService.cs` (628 linhas)

**Problema**: Service com muitas responsabilidades (criação, itens, pagamentos, finalização, cancelamento, comissões, CRM).

**Risco**: Difícil manutenção, teste complexo, viola SRP.

**Correção**: Dividir em serviços menores:
- `SaleCreationService` - criar rascunho
- `SaleItemService` - gerenciar itens
- `SalePaymentService` - gerenciar pagamentos
- `SaleCompletionService` - finalizar venda (com estoque, caixa, CRM)
- `SaleCancellationService` - cancelar venda

**Prioridade**: BAIXA (refatoração complexa, pode ser feita incremental)

---

## 💡 Melhorias Recomendadas (Backlog Técnico)

### 7. Testes Unitários Limitados
**Arquivo**: `tests/OticaSaas.Api.Tests/`

**Problema**: Apenas 1 teste (DiscountResolverServiceTests) para um sistema ERP complexo.

**Risco**: Regressões não detectadas, refatoração perigosa.

**Correção**: Adicionar testes unitários para:
- SaleService (criação, finalização, cancelamento)
- CommissionService
- CrmService
- Validações de CPF
- Lógica de branch scope

**Prioridade**: MÉDIA

---

### 8. NormalizePaymentMethod Repetido
**Arquivo**: `OticaSaas.Api/Services/SaleService.cs` (linha 610)

**Problema**: Método privado que normaliza métodos de pagamento poderia ser extraído para helper.

**Risco**: Duplicação se outros services precisarem da mesma lógica.

**Correção**: Mover para classe estática helper:
```csharp
// OticaSaas.Api/Common/PaymentMethodHelper.cs
public static class PaymentMethodHelper
{
    public static string Normalize(string? raw)
    {
        // lógica atual
    }
}
```

**Prioridade**: BAIXA

---

### 9. Magic Numbers em Validações
**Arquivos**: Múltiplos

**Problema**: Valores hardcoded em validações:
```csharp
if (pageSize > 200) pageSize = 200;
if (request.Quantity <= 0) throw new InvalidOperationException("Quantidade inválida.");
```

**Risco**: Difícil alterar regras de negócio sem recompilar.

**Correção**: Mover para configuração ou constantes:
```csharp
public static class PaginationConstants
{
    public const int MaxPageSize = 200;
}

public static class ValidationConstants
{
    public const int MinQuantity = 1;
}
```

**Prioridade**: BAIXA

---

## 📊 Resumo

| Categoria | Críticos | Importantes | Recomendados |
|-----------|----------|-------------|--------------|
| Segurança | 1 | - | - |
| Manutenibilidade | - | 4 | 3 |
| Qualidade | - | 1 | 1 |
| **Total** | **1** | **5** | **4** |

---

## 🎯 Plano de Ação Sugerido

### Imediato (Esta semana)
1. Corrigir CPF em audit logs (segurança LGPD)

### Curto Prazo (Próximo ciclo)
2. Criar enums/constants para status
3. Mover expiração de tokens para configuração
4. Criar DbExceptionHelper para eliminar duplicação
5. Implementar ProblemDetails (RFC 7807)

### Médio Prazo (Próximos 2-3 ciclos)
6. Adicionar testes unitários críticos (SaleService)
7. Refatorar SaleService (dividir em serviços menores)
8. Mover NormalizePaymentMethod para helper
9. Criar constantes para validações

---

## 📝 Notas

- O projeto tem uma base muito sólida em áreas críticas (soft delete, transações, idempotência, tenant isolation)
- Os problemas encontrados são principalmente de manutenibilidade e não de arquitetura fundamental
- A maioria das correções pode ser feita incrementalmente sem quebrar funcionalidades existentes
- Recomenda-se priorizar segurança (CPF em logs) e depois melhorias de manutenibilidade
