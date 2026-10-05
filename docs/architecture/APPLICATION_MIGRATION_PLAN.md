# Application Migration Plan
## Plano de Migração Arquitetural - OticaSaas

**Data:** 01/06/2026
**Architecture Compliance Score Atual:** 6.5-7.0/10
**Objetivo:** Aumentar para 9.0+/10

---

## Status Atual por Componente

| Componente | Status | Observações |
|------------|--------|-------------|
| Multi-tenant | ✅ | Implementado corretamente |
| JWT | ✅ | Implementado corretamente |
| RBAC | ✅ | Implementado corretamente |
| Soft Delete | ✅ | Implementado corretamente |
| Logging | ✅ | Implementado corretamente |
| CQRS Parcial | ✅ | Command/Query Dispatcher implementado |
| Domain Layer | ✅ | Isolado corretamente |
| Repository Pattern | ⚠️ Parcial | Alguns repositórios existem, mas não são usados consistentemente |
| Application Layer | ⚠️ Parcial | Services da API acessam DbContext diretamente |
| Controllers Finos | ❌ | Muitos controllers acessam DbContext diretamente |
| DbContext Isolado | ❌ | Controllers e Services da API acessam DbContext |

---

## Objetivo da Migração

Transformar a arquitetura para seguir o padrão:

```
Controller (Fino)
  ↓
Command/Query
  ↓
Handler/Application Service
  ↓
Repository
  ↓
DbContext (Isolado)
```

**Regras:**
- Nenhum Controller acessando DbContext
- Nenhum Service da API acessando DbContext
- Todo acesso a dados através de Repositories
- Controllers apenas recebem requests e despacham commands/queries

---

## Módulos para Migração

### Prioridade Alta (Críticos para o negócio)
1. **Convenções** - Já funcional, usar como piloto/template
2. **Seguros** (Insurance)
3. **Fornecedores** (Suppliers)
4. **Laboratórios** (Laboratories)

### Prioridade Média
5. **Profissões** (Professions)
6. **Origens** (Origins)
7. **Tags de Cliente** (CustomerTags)
8. **Grupos de Cliente** (CustomerGroups) - Já segue padrão correto

### Prioridade Baixa
9. Outros módulos menores

---

## Plano de Migração - Convenções (Piloto)

### Fase 1: Preparação
- [ ] Documentar estrutura atual de Conventions
- [ ] Criar ConventionRepository (já existe)
- [ ] Verificar se Repository está sendo usado nos Handlers
- [ ] Documentar padrão alvo baseado em CustomerGroups

### Fase 2: Refatoração Command/Query
- [ ] Mudar CreateConventionCommand para aceitar DTO aninhado (padrão CustomerGroups)
- [ ] Atualizar CreateConventionHandler para acessar DTO aninhado
- [ ] Atualizar CreateConventionValidator para validar DTO aninhado
- [ ] Repetir para UpdateConventionCommand/Handler/Validator

### Fase 3: Refatoração Controller
- [ ] Remover desserialização manual do ConventionsController
- [ ] Voltar para assinatura padrão: `Create(CreateConventionDto dto)`
- [ ] Testar extensivamente
- [ ] Se funcionar, remover workaround

### Fase 4: Validação
- [ ] Testar todos os endpoints (POST, PUT, DELETE, GET)
- [ ] Validar que model binding funciona corretamente
- [ ] Validar que FluentValidation funciona
- [ ] Validar que Repository está sendo usado

### Fase 5: Documentação
- [ ] Documentar padrão final de Conventions
- [ ] Criar template para replicação em outros módulos
- [ ] Atualizar Architecture Compliance Score

---

## Padrão Alvo (Template)

### 1. Controller
```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ModuleController : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher;

    public ModuleController(
        ICommandDispatcher commandDispatcher,
        IQueryDispatcher queryDispatcher)
    {
        _commandDispatcher = commandDispatcher;
        _queryDispatcher = queryDispatcher;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateModuleDto dto)
    {
        var command = new CreateModuleCommand(dto);
        var result = await _commandDispatcher.DispatchAsync<CreateModuleCommand, Result<Guid>>(command);
        // ...
    }
}
```

### 2. Command
```csharp
public record CreateModuleCommand(CreateModuleDto Module) : ICommand<Result<Guid>>;
```

### 3. Handler
```csharp
public class CreateModuleHandler : ICommandHandler<CreateModuleCommand, Result<Guid>>
{
    private readonly IModuleRepository _repository;
    // ...

    public async Task<Result<Guid>> Handle(CreateModuleCommand request, CancellationToken cancellationToken)
    {
        var name = request.Module.Name;
        // Lógica de negócio usando Repository
    }
}
```

### 4. Repository
```csharp
public interface IModuleRepository
{
    Task<bool> ExistsByNameAsync(Guid tenantId, string name, CancellationToken cancellationToken);
    Task<Guid> CreateAsync(Module entity, CancellationToken cancellationToken);
    // ...
}
```

### 5. Validator
```csharp
public class CreateModuleValidator : AbstractValidator<CreateModuleCommand>
{
    public CreateModuleValidator()
    {
        RuleFor(x => x.Module.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório");
    }
}
```

---

## Critérios de Sucesso

### Por Módulo
- [ ] Controller não acessa DbContext
- [ ] Controller usa apenas Command/Query Dispatcher
- [ ] Handler usa Repository para acesso a dados
- [ ] Validator valida DTO aninhado
- [ ] Todos os endpoints funcionam
- [ ] Testes passam

### Global
- [ ] Architecture Compliance Score ≥ 9.0/10
- [ ] Nenhum Controller acessa DbContext
- [ ] Nenhum Service da API acessa DbContext
- [ ] Todos os repositórios implementados e usados
- [ ] Padrão consistente em todos os módulos

---

## Riscos e Mitigações

### Risco 1: Quebra de Funcionalidade Existente
- **Mitigação:** Migração incremental, módulo por módulo
- **Mitigação:** Testes extensivos antes de substituir código antigo
- **Mitigação:** Manter código antigo até validação completa

### Risco 2: Regressão em Módulos Intercorrentes
- **Mitigação:** Testes de integração entre módulos
- **Mitigação:** Testes de regressão automatizados

### Risco 3: Curva de Aprendizado da Equipe
- **Mitigação:** Documentação detalhada do padrão
- **Mitigação:** Code reviews rigorosos
- **Mitigação:** Pair programming durante migração inicial

---

## Cronograma Estimado

### Sprint 1 (2 semanas)
- Planejamento detalhado
- Migração completa de Convenções (piloto)
- Documentação do template

### Sprint 2 (2 semanas)
- Migração de Seguros
- Migração de Fornecedores
- Validação de padrão

### Sprint 3 (2 semanas)
- Migração de Laboratórios
- Migração de Profissões
- Migração de Origens

### Sprint 4 (2 semanas)
- Migração de módulos restantes
- Testes de integração
- Validação final

**Total Estimado:** 8 semanas

---

## Status do Bug de Model Binder

**Status:** Encerrado temporariamente
**Solução Atual:** Desserialização manual em ConventionsController
**Justificativa:** Sistema está funcional. Investigação não encontrou customizações de model binding, filters, ou behaviors que expliquem o comportamento anormal. Prioridade é aumentar aderência arquitetural do sistema.

**Foco:** 80% arquitetura, 20% investigação contínua do binder

---

## Próximos Passos

1. Aprovar este plano de migração
2. Iniciar Sprint 1 com migração de Convenções
3. Documentar aprendizados durante o processo
4. Ajustar plano conforme necessário
5. Replicar padrão para módulos restantes

---

## Referências

- Architecture Compliance Score: 6.5-7.0/10
- Objetivo: 9.0+/10
- Padrão de referência: CustomerGroupsController
- Template a seguir: Conventions (após migração)
