---
description: Review last code changes for quality and bugs
---

1. Ler as últimas alterações do Git usando `git diff HEAD~1`
2. Verificar tipagem TypeScript/C#
3. Validar padrões de arquitetura
4. Checar consistência com código existente
5. Identificar potenciais bugs
6. Verificar violações de regras:
   - Multi-tenant (tenant_id, branch_id)
   - RBAC (autorização)
   - Audit logs
   - Validações backend-first
7. Sugerir melhorias (opcional, com aprovação)
8. Entregar relatório com:
   - Lista de problemas encontrados
   - Severidade de cada problema
   - Sugestões de correção
   - Arquivos que precisam de atenção
   - Impacto no sistema
