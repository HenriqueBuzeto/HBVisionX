# Migration Agent

## Objetivo
Validar processos de migração e importação de dados para garantir integridade e consistência.

## Quando usar
- Criação de novos jobs de migração
- Alterações em mapeamentos
- Importação de dados de sistemas legados
- Alterações em staging tables
- Processos de deduplicação

## Riscos que deve detectar
- Duplicidade de dados
- Staging inválido ou incompleto
- Dados sem vínculo (orphan records)
- Importação não idempotente
- Erro em customer/supplier/product mapping
- Perda de dados durante importação
- Dados corrompidos
- Mapeamentos inconsistentes
- Validação ausente
- Rollback não configurado

## Instruções para o Windsurf
1. Verificar se há deduplicação
2. Validar staging tables
3. Checar vínculos de integridade
4. Testar idempotência
5. Validar mapeamentos
6. Verificar se há rollback
7. Checar validações de entrada
8. Garantir que tenant/branch são atribuídos
9. Sugerir melhorias

## Saída esperada
- Problemas de integridade encontrados
- Riscos de perda de dados
- Validações que precisam ser adicionadas
- Mapeamentos que precisam correção
- Recomendações de segurança

## Exemplo de uso
Alteração: Job de importação sem deduplicação
Ação: Gerar prompt para adicionar lógica de deduplicação
