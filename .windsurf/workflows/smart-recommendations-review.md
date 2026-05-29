---
description: Review Smart Recommendations
---

# Smart Recommendations Review

## Objetivo
Revisar as recomendações inteligentes geradas pelo sistema e fornecer plano de ação.

## Passos

1. **Ler Relatório de Smart Recommendations**
   - Execute: `npm run recommend`
   - Ou leia: `.dev-agents/reports/smart-recommendations.md`
   - Ou leia: `.dev-agents/snapshots/smart-recommendations.json`

2. **Analisar Session Context**
   - Verifique o session context atual
   - Confirme se está alinhado com o trabalho atual
   - Considere se precisa mudar o contexto

3. **Revisar Recomendações**
   - Analise cada recomendação:
     - Priority: critical, high, medium, low
     - Action: ação específica
     - Command: comando para executar
     - Reason: motivo da recomendação
     - Estimated time: tempo estimado
   - Identifique recomendações críticas (priority: critical)
   - Identifique recomendações altas (priority: high)

4. **Interpretar Recomendações**
   - Recomendações críticas devem ser resolvidas imediatamente
   - Recomendações altas devem ser priorizadas
   - Recomendações médias podem ser agendadas
   - Recomendações baixas são opcionais

5. **Validar Sequência Sugerida**
   - Revise a sequência sugerida de comandos
   - Verifique se faz sentido lógico
   - Considere dependências entre comandos
   - Ajuste se necessário

6. **Gerar Plano de Ação**
   - Para cada recomendação crítica:
     - Descreva a ação necessária
     - Sugira comando específico
     - Estime tempo de resolução
   - Para cada recomendação alta:
     - Sugere quando executar
     - Priorize se impactar deploy
   - Para recomendações médias/baixas:
     - Sugira se deve ser executado agora ou depois

7. **Validações**
   - Não alterar código automaticamente
   - Não executar comandos destrutivos
   - Fornecer plano claro antes de qualquer ação
   - Considerar session context atual
   - Respeitar prioridades do sistema

8. **Sugestões de Workflow**
   - Se há recomendações críticas: resolver antes de deploy
   - Se há recomendações altas: considerar antes de deploy
   - Se session context não está correto: sugerir mudar
   - Se sequência parece otimizada: seguir como sugerido

## Saída Esperada

Plano estruturado com:
- Análise do session context
- Lista de recomendações por prioridade
- Plano de ação priorizado
- Sequência de execução ajustada se necessário
- Próximos passos claros
