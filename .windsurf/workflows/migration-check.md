---
description: Audit migration and import processes for data integrity
---

1. Verificar deduplicação:
   - Lógica de deduplicação presente
   - Chaves únicas respeitadas
2. Validar staging tables:
   - Staging tables configuradas
   - Dados validados antes de importar
3. Checar vínculos de integridade:
   - Orphan records detectados
   - Foreign keys respeitadas
4. Testar idempotência:
   - Importação pode ser rodada múltiplas vezes
   - Sem duplicação
5. Validar mapeamentos:
   - Mapeamentos corretos
   - Campos obrigatórios mapeados
6. Verificar rollback:
   - Rollback configurado
   - Transações usadas
7. Checar validações de entrada:
   - Validações antes de importar
   - Erros tratados
8. Garantir tenant/branch atribuídos:
   - Todo registro tem tenant_id
   - Registros operacionais têm branch_id
9. Validar integridade de dados:
   - Dados corrompidos detectados
   - Valores nulos onde não deveriam
10. Entregar relatório com:
    - Problemas de integridade encontrados
    - Riscos de perda de dados
    - Validações que precisam ser adicionadas
    - Mapeamentos que precisam correção
    - Recomendações de segurança
