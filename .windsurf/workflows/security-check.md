---
description: Audit security for authentication, authorization, and data protection
---

1. Verificar autenticação em todos os endpoints críticos usando Grep
2. Validar autorização por perfil/permissão:
   - Endpoints com `[Authorize]`
   - Permissões específicas (approve_discount, manage_fiscal, etc.)
3. Checar filtros de tenant/branch:
   - Uso de `TenantUserResolver`
   - Filtros em queries
   - Validação de tenant_id/branch_id
4. Identificar dados sensíveis:
   - CPF, CNPJ
   - Dados financeiros
   - Credenciais
5. Validar proteção contra injection:
   - Uso de parâmetros em queries
   - Sem concatenação de strings
6. Checar headers de segurança
7. Verificar se secrets estão em environment variables
8. Detectar tenant leakage (dados de um tenant acessíveis por outro)
9. Detectar branch leakage (dados de uma filial acessíveis por outra)
10. Entregar relatório com:
    - Vulnerabilidades encontradas
    - Severidade (critical/high/medium/low)
    - Endpoints afetados
    - Sugestões de correção
    - Impacto na segurança
