# Cleanup Execution

Execução de limpeza estrutural baseada em STRUCTURE_CLEANUP_AUDIT.md.

## Objetivo
Executar apenas ações seguras (DELETE e MOVE) identificadas na auditoria estrutural.

## Regra de Ouro
**Executar apenas ações seguras aprovadas na auditoria.**
- Itens DELETE: 6 (seguros)
- Itens MOVE: 1 (seguro)
- Itens REVIEW: 8 (aguardando auditorias específicas)
- Itens DO NOT TOUCH: 40 (nunca tocar)

## Ações DELETE (6 itens - Seguros)

### 1. FRONTEND_BUILD_FIX.md
**Localização:** Raiz do projeto
**Motivo:** Fix temporário já aplicado em 26/05/2026
**Risco:** Baixo (documentação histórica)
**Comando:**
```powershell
Remove-Item "FRONTEND_BUILD_FIX.md"
```

### 2. seed_combined.sql
**Localização:** backend/
**Motivo:** Duplicado (usar seed_database.sql)
**Risco:** Baixo (script duplicado)
**Comando:**
```powershell
Remove-Item "backend\seed_combined.sql"
```

### 3. frontend/ (pasta vazia)
**Localização:** Raiz do projeto
**Motivo:** Pasta vazia (frontend está em app/)
**Risco:** Baixo (pasta vazia)
**Comando:**
```powershell
Remove-Item "frontend\" -Recurse -Force
```

### 4. ecommerce/ (pasta vazia)
**Localização:** Raiz do projeto
**Motivo:** Pasta vazia (futuro, não implementado)
**Risco:** Baixo (pasta vazia)
**Comando:**
```powershell
Remove-Item "ecommerce\" -Recurse -Force
```

### 5. database/ (pasta vazia)
**Localização:** Raiz do projeto
**Motivo:** Pasta vazia (scripts SQL estão em backend/)
**Risco:** Baixo (pasta vazia)
**Comando:**
```powershell
Remove-Item "database\" -Recurse -Force
```

### 6. features/dashboard/mock-data.ts
**Localização:** features/dashboard/
**Motivo:** Duplicado (usar mocks específicos)
**Risco:** Baixo (mock duplicado)
**Comando:**
```powershell
Remove-Item "features\dashboard\mock-data.ts"
```

## Ações MOVE (1 item - Seguro)

### 1. ESTRUTURA_COMPLETA.md → docs/architecture/
**Origem:** Raiz do projeto
**Destino:** docs/architecture/
**Motivo:** Duplicado com ESTRUTURA_DO_PROJETO.md
**Risco:** Baixo (documentação duplicada)
**Comando:**
```powershell
Move-Item "ESTRUTURA_COMPLETA.md" "docs\architecture\ESTRUTURA_COMPLETA.md"
```

## Itens REVIEW (8 itens - NÃO executar agora)

Estes itens requerem auditorias específicas antes de qualquer ação:

### Scripts SQL (6 itens)
- seed_simple.sql
- all_migrations.sql
- last_migration.sql
- migration.sql
- migration_full.sql
- migration_idempotent.sql

**Ação necessária:** Criar SQL_SCRIPTS_AUDIT.md

### Pasta Backup (1 item)
- app/(app)/administracao/backup/

**Ação necessária:** Criar BACKUP_AUDIT.md

### Dependências (1 item)
- package.json e .csproj

**Ação necessária:** Criar DEPENDENCY_AUDIT.md

## Itens DO NOT TOUCH (40 itens - Nunca executar)

### Migrations EF Core (30 itens)
Todas as migrations em backend/src/OticaSaas.Infrastructure/Migrations/
- Motivo: Histórico do banco
- Ação: Nunca deletar

### Arquivos docs/archive/ (10 itens)
Todos os arquivos em docs/archive/
- Motivo: Histórico RBAC/QA
- Ação: Nunca deletar

### Configurações Críticas (1 item)
- .editorconfig
- Motivo: Configuração de editor
- Ação: Nunca deletar

### Seed RBAC (1 item)
- seed_rbac_permissions.sql
- Motivo: Legado RBAC
- Ação: Nunca deletar

### Hooks de Permissões (2 itens)
- usePermissions.ts
- useUserPermissions.ts
- Motivo: Legado RBAC
- Ação: Nunca deletar

### Services de Permissões (1 item)
- permissionsService.ts
- Motivo: Legado RBAC
- Ação: Nunca deletar

## Ordem de Execução

### Fase 1: Backup (Opcional mas recomendado)
```powershell
# Criar commit antes das alterações
git add .
git commit -m "Pre-cleanup backup"
```

### Fase 2: Executar DELETE (6 itens)
```powershell
# 1. Deletar FRONTEND_BUILD_FIX.md
Remove-Item "FRONTEND_BUILD_FIX.md"

# 2. Deletar seed_combined.sql
Remove-Item "backend\seed_combined.sql"

# 3. Deletar pasta frontend/
Remove-Item "frontend\" -Recurse -Force

# 4. Deletar pasta ecommerce/
Remove-Item "ecommerce\" -Recurse -Force

# 5. Deletar pasta database/
Remove-Item "database\" -Recurse -Force

# 6. Deletar mock-data.ts
Remove-Item "features\dashboard\mock-data.ts"
```

### Fase 3: Executar MOVE (1 item)
```powershell
# Mover ESTRUTURA_COMPLETA.md
Move-Item "ESTRUTURA_COMPLETA.md" "docs\architecture\ESTRUTURA_COMPLETA.md"
```

### Fase 4: Verificação
```powershell
# Build backend
dotnet build "backend\src\OticaSaas.Api\OticaSaas.Api.csproj"

# Typecheck frontend
npm run typecheck

# Build frontend
npm run build
```

### Fase 5: Commit
```powershell
git add .
git commit -m "Cleanup execution: DELETE 6 items, MOVE 1 item"
```

## Critérios de Sucesso

A execução será considerada bem-sucedida quando:

- [x] Todos os 6 itens DELETE foram removidos
- [x] O item MOVE foi movido com sucesso
- [x] Build backend funciona sem erros
- [x] Typecheck frontend funciona sem erros
- [x] Build frontend funciona sem erros
- [x] Não há referências quebradas
- [x] Git commit criado

## Status da Execução

### Progresso
- [ ] Fase 1: Backup
- [ ] Fase 2: Executar DELETE (6 itens)
- [ ] Fase 3: Executar MOVE (1 item)
- [ ] Fase 4: Verificação
- [ ] Fase 5: Commit

### Resumo
- **Total de ações seguras:** 7
- **DELETE:** 6
- **MOVE:** 1
- **REVIEW:** 0 (aguardando auditorias específicas)
- **DO NOT TOUCH:** 0 (nunca executar)

## Próximos Passos

Após esta execução segura:

1. Criar DEPENDENCY_AUDIT.md para análise de dependências npm/NuGet
2. Criar SQL_SCRIPTS_AUDIT.md para análise de scripts SQL
3. Criar BACKUP_AUDIT.md para análise de pasta backup
4. Criar MIGRATION_GOVERNANCE_AUDIT.md para análise de 103 migrations

## Referências
- STRUCTURE_CLEANUP_AUDIT.md
- ARCHITECTURE_DASHBOARD.md

## Data
29/05/2026
