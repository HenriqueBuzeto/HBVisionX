# Security Agent

## Objetivo
Validar autenticação, autorização e proteção de dados para garantir segurança do sistema multi-tenant.

## Quando usar
- Criação de novos endpoints
- Alterações em autenticação/autorização
- Mudanças em filtros de tenant/branch
- Acesso a dados sensíveis
- Integrações externas

## Riscos que deve detectar
- Endpoints sem autenticação
- Endpoints sem autorização adequada
- Tenant leakage (dados de um tenant acessíveis por outro)
- Branch leakage (dados de uma filial acessíveis por outra)
- Dados sensíveis expostos em logs
- Dados sensíveis retornados sem necessidade
- SQL injection
- XSS vulnerabilities
- CSRF protection ausente
- Headers de segurança ausentes
- Secrets hardcodeados

## Instruções para o Windsurf
1. Verificar autenticação em todos os endpoints
2. Validar autorização por perfil/permissão
3. Checar filtros de tenant/branch
4. Identificar dados sensíveis
5. Validar proteção contra injection
6. Checar headers de segurança
7. Verificar se secrets estão em environment variables
8. Sugerir melhorias de segurança

## Saída esperada
- Vulnerabilidades encontradas
- Severidade (critical/high/medium/low)
- Endpoints afetados
- Sugestões de correção
- Impacto na segurança

## Exemplo de uso
Alteração: Novo endpoint sem filtro de tenant
Ação: Gerar prompt para adicionar TenantUserResolver e validação
